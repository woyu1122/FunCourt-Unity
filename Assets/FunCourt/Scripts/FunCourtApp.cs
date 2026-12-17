using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace FunCourt {
    [Serializable] public class PlaceList { public Place[] places; }
    public partial class FunCourtApp:MonoBehaviour {
        public static FunCourtApp Instance;
        public Place[] Places {get;private set;}
        public Filters Filter=new Filters{latitude=24.13722,longitude=120.60694,radiusKm=10};
        public ProfileStore Store {get;private set;}
        public LocationController Location {get;private set;}
        Canvas canvas;RectTransform safe,page,modal;Text toast;float toastUntil;
        string tab="探索",area="嶺東科技大學周邊",profile="我的清單",storeError;bool drawing,usingGPS;Place verdict;
        public static string[] Categories={"全部","美食","聚會","體驗","戶外","文藝"};
        public List<Place> Candidates(){return Store==null?new List<Place>():Recommendation.Filter(Places,Filter,Store.Banned);}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(FindFirstObjectByType<FunCourtApp>()==null)new GameObject("Fun Court App").AddComponent<FunCourtApp>();}
        void Awake(){
            Instance=this;Application.targetFrameRate=60;Application.runInBackground=true;Screen.orientation=ScreenOrientation.Portrait;
            UI.Font=Resources.Load<Font>("NotoSansTC");UI.BoldFont=Resources.Load<Font>("NotoSansTCBold");Places=JsonUtility.FromJson<PlaceList>(Resources.Load<TextAsset>("places").text).places;
            Location=gameObject.AddComponent<LocationController>();SetupSocial();profile=PlayerPrefs.GetString("activeProfile","我的清單");LoadProfile();
            var go=new GameObject("FunCourt Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=0;
            var background=UI.Panel(canvas.transform,"Background",UI.Bg,0);UI.Fill(background.rectTransform);
            safe=UI.Rect("Safe Area",canvas.transform);ApplySafeArea();
            if(FindFirstObjectByType<EventSystem>()==null)new GameObject("Event System",typeof(EventSystem),typeof(InputSystemUIInputModule));
            Render();StartCoroutine(AppBrand.Intro(canvas));if(Store!=null&&!string.IsNullOrEmpty(Store.RecoveryWarning))Toast(Store.RecoveryWarning);
        }
        void LoadProfile(){try{Store=new ProfileStore(Path.Combine(Application.persistentDataPath,"profiles"),profile);storeError=null;}catch(Exception e){Store=null;storeError=e.Message;}}
        void ApplySafeArea(){var a=Screen.safeArea;safe.anchorMin=new Vector2(a.x/Screen.width,a.y/Screen.height);safe.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;}
        void Update(){if(toast!=null&&Time.unscaledTime>toastUntil)Destroy(toast.transform.parent.gameObject);if(UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame){if(modal!=null)CloseModal();else if(tab!="探索")Go("探索");}}
        public void Toast(string s){if(toast!=null)Destroy(toast.transform.parent.gameObject);var p=UI.Panel(safe,"Notice",UI.Line,20);p.rectTransform.anchorMin=new Vector2(.04f,0);p.rectTransform.anchorMax=new Vector2(.96f,0);p.rectTransform.pivot=new Vector2(.5f,0);p.rectTransform.anchoredPosition=new Vector2(0,190);p.rectTransform.sizeDelta=new Vector2(0,130);toast=UI.Label(p.transform,s,28,UI.White,TextAnchor.MiddleCenter);UI.Fill(toast.rectTransform,20,8,20,8);toastUntil=Time.unscaledTime+5;}
        void Mutate(Action action,Action after=null){try{action();verdict=null;after?.Invoke();}catch(Exception e){Toast("清單未能儲存，變更未套用。"+e.Message);}}
        public void Go(string name){if(drawing)return;tab=name;CloseModal();Render();}
        void Render(){
            if(page!=null){page.gameObject.SetActive(false);Destroy(page.gameObject);}page=UI.Rect("Page "+tab,safe);UI.Fill(page);
            AppBrand.Logo(page,25,-9,460);
            var sub=UI.Label(page,"FUN COURT  /  FIND YOUR NEXT",20,UI.Muted);UI.At(sub.rectTransform,520,48,510,40);
            var loc=UI.Button(page,(usingGPS?"GPS · ":"區域 · ")+area,UI.Surface,UI.Cyan,AreaModal,27);UI.At((RectTransform)loc.transform,36,148,650,76);
            var setting=UI.Button(page,"篩選",UI.Surface,UI.White,FilterModal,28);UI.At((RectTransform)setting.transform,706,148,338,76);UI.Icon(setting.transform,"filter",UI.Cyan,30,20,34);
            var content=UI.Scroll(page,242,158);
            if(Store==null){Heading(content,"清單需要修復","為保護不喜歡清單，已暫停列出候選。");Paragraph(content,storeError,160);ActionItem(content,"重試讀取",()=>{LoadProfile();Render();},UI.Lime);ActionItem(content,"切換本機使用者",ProfileModal,UI.Card);}
            else if(tab=="探索")Explore(content);
            else if(tab=="附近")Nearby(content);
            else if(tab=="裁決")Verdict(content);
            else if(tab=="收藏"){Heading(content,"我的口袋名單","喜歡的地方，留給下一次出發。");var items=Places.Where(p=>Store.Favourites.Contains(p.id)&&!Store.Banned.Contains(p.id)).ToList();if(items.Count==0)Empty(content,"先收藏一個心動地點","在地點卡片按愛心，隨時找回想去的地方。");foreach(var p in items)PlaceCard(content,p);}
            else Profile(content);
            Nav();var group=page.gameObject.AddComponent<CanvasGroup>();StartCoroutine(Fade(group));
        }
        IEnumerator Fade(CanvasGroup g){for(float t=0;t<.22f;t+=Time.unscaledDeltaTime){if(g==null)yield break;g.alpha=Mathf.Clamp01(t/.22f);yield return null;}if(g!=null)g.alpha=1;}
        void Heading(Transform p,string title,string subtitle){var r=UI.Item(p,142);UI.At(UI.Label(r,title,48,UI.White,TextAnchor.UpperLeft,true).rectTransform,0,0,1008,68);UI.At(UI.Label(r,subtitle,27,UI.Muted).rectTransform,0,83,1008,52);}
        void Paragraph(Transform p,string text,float height=100){var r=UI.Item(p,height);UI.Fill(UI.Label(r,text,29,UI.Muted).rectTransform);}
        void ActionItem(Transform p,string label,Action a,Color color){var r=UI.Item(p,88);var b=UI.Button(r,label,color,color==UI.Lime?UI.Bg:UI.White,a);UI.Fill((RectTransform)b.transform);}
        void Explore(RectTransform content){
            var hero=UI.Panel(content,"City Hero",UI.Surface,32);UI.Height(hero.transform,420);
            var tex=Resources.Load<Texture2D>("CityHero");if(tex!=null){var img=UI.Rect("City Illustration",hero.transform).gameObject.AddComponent<RawImage>();img.texture=tex;img.uvRect=new Rect(0,.30f,1,.625f);UI.Fill(img.rectTransform);img.raycastTarget=false;}
            var veil=UI.Rect("Text Contrast",hero.transform).gameObject.AddComponent<HorizontalFade>();UI.At(veil.rectTransform,0,0,650,420);veil.color=new Color(.02f,.06f,.10f,.92f);veil.raycastTarget=false;
            UI.At(UI.Label(hero.transform,"下課後，",55,UI.White,TextAnchor.UpperLeft,true).rectTransform,34,35,650,80);
            UI.At(UI.Label(hero.transform,"找點樂子。",58,UI.Lime,TextAnchor.UpperLeft,true).rectTransform,34,112,850,86);
            UI.At(UI.Label(hero.transform,"不知道去哪，就抽一下。",27,UI.White).rectTransform,36,218,900,48);
            var call=UI.Button(hero.transform,"幫我選一個  →",UI.Lime,UI.Bg,()=>Go("裁決"),30);UI.At((RectTransform)call.transform,34,307,400,78);
            var stats=UI.Item(content,70);UI.At(UI.Label(stats,Candidates().Count+" 個符合條件",31,UI.White,TextAnchor.MiddleLeft,true).rectTransform,0,0,600,70);UI.At(UI.Label(stats,Filter.radiusKm+" km  ·  "+Budget(),24,UI.Muted,TextAnchor.MiddleRight).rectTransform,550,0,458,70);
            var search=UI.Item(content,86);var input=UI.Input(search,"搜尋地點、活動或標籤",s=>{Filter.search=s;verdict=null;Render();});UI.Fill((RectTransform)input.transform);input.SetTextWithoutNotify(Filter.search);
            CategoryRow(content);var results=Candidates();if(results.Count==0)Empty(content,"暫時沒有符合的樂子","試著放寬距離、類別或預算。不喜歡的地點仍會排除。");foreach(var p in results)PlaceCard(content,p);
            Paragraph(content,"臺中策展樣本 · "+Places.Length+" 個地點\n費用與營業時間請於出發前確認。",90);
        }
        string Budget(){return Filter.maxBudget<0?"預算不限":"NT$ "+Filter.maxBudget+" 以內";}
        void CategoryRow(Transform p){var row=UI.Item(p,74);for(int i=0;i<Categories.Length;i++){string cat=Categories[i];var b=UI.Button(row,cat,Filter.category==cat?UI.Lime:UI.Surface,Filter.category==cat?UI.Bg:UI.Muted,()=>{Filter.category=cat;verdict=null;Render();},27);UI.At((RectTransform)b.transform,i*171,0,153,70);}}
        public void PlaceCard(Transform parent,Place p,string order=""){
            var card=UI.Panel(parent,"Place "+p.id,UI.Surface,28);UI.Height(card.transform,242);var hit=card.gameObject.AddComponent<Button>();card.raycastTarget=true;hit.targetGraphic=card;hit.onClick.AddListener(()=>Details(p));
            var col=UI.CategoryColor(p.category);PlacePhoto.Create(card.transform,p,16,16,300,210);
            UI.At(UI.Label(card.transform,order+p.name,34,UI.White,TextAnchor.UpperLeft,true).rectTransform,340,25,550,88);
            UI.At(UI.Label(card.transform,Distance(p)+"  ·  "+Price(p),26,col).rectTransform,340,120,610,44);
            UI.At(UI.Label(card.transform,string.Join("  /  ",p.tags),23,UI.Muted).rectTransform,340,178,610,40);
            bool saved=Store.Favourites.Contains(p.id);var save=UI.Button(card.transform,"",UI.Card,UI.White,()=>Mutate(()=>Store.ToggleFavourite(p.id),Render));UI.At((RectTransform)save.transform,906,24,78,78);UI.Icon(save.transform,"heart",saved?UI.Pink:UI.Muted,20,20,38);
        }
        string Distance(Place p){double d=Geo.DistanceKm(Filter.latitude,Filter.longitude,p.latitude,p.longitude);return d<1?Math.Round(d*1000)+" m":d.ToString("0.0")+" km";}
        static string Price(Place p){return p.price<0?"費用待確認":p.price==0?"免費入場":"NT$ "+p.price+" 起";}
        void Empty(Transform p,string title,string hint){var r=UI.Panel(p,"Empty",UI.Surface,28);UI.Height(r.transform,290);UI.Icon(r.transform,"search",UI.Cyan,460,30,70);UI.At(UI.Label(r.transform,title,38,UI.White,TextAnchor.MiddleCenter,true).rectTransform,30,118,948,60);UI.At(UI.Label(r.transform,hint,27,UI.Muted,TextAnchor.MiddleCenter).rectTransform,30,195,948,78);}
        void Nearby(RectTransform content){
            Heading(content,"樂子就在附近","街區探索 · 點選照片，看看這裡的故事。");
            var list=Candidates();var map=UI.Panel(content,"Road Map",UI.Surface,28);UI.Height(map.transform,1050);
            map.gameObject.AddComponent<RoadMap>().Init(Filter.latitude,Filter.longitude,list,Details);
            Paragraph(content,"拖曳探索 · ＋／− 縮放 · 點選標記看地點\n搜尋中心仍為「"+area+"」，可從上方切換。",100);
            ActionItem(content,"在 Google Maps 開啟這個區域  ↗",()=>Application.OpenURL("https://www.google.com/maps/search/?api=1&query="+Filter.latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+Filter.longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)),UI.Lime);
            if(list.Count==0)Empty(content,"附近暫無結果","調整區域或篩選條件，再找找看。");
            for(int i=0;i<list.Count;i++)PlaceCard(content,list[i],(i+1).ToString("00")+"  ");
        }
        void Verdict(RectTransform content){
            Heading(content,"今天，去哪裡？","把選擇困難交給樂子裁決所。");var panel=UI.Panel(content,"Verdict Stage",UI.Surface,36);UI.Height(panel.transform,570);AppBrand.Logo(panel.transform,129,40,750);
            UI.At(UI.Label(panel.transform,"YOUR NEXT ADVENTURE",25,UI.Cyan,TextAnchor.MiddleCenter).rectTransform,70,328,868,45);
            UI.At(UI.Label(panel.transform,Candidates().Count+" 個選項，等你出發。",43,UI.White,TextAnchor.MiddleCenter,true).rectTransform,40,395,928,85);
            Paragraph(content,Filter.category+"  /  "+Budget()+"  /  "+Filter.radiusKm+" km\n先排除不喜歡的地點，再隨機抽選。",100);
            ActionItem(content,"隨機抽一個",()=>StartCoroutine(Draw(panel.transform)),UI.Lime);
            if(verdict!=null&&Candidates().Exists(p=>p.id==verdict.id)){Heading(content,"這次抽到","這次就從這裡開始。");PlaceCard(content,verdict);}else if(Candidates().Count==0)Empty(content,"沒有可抽選的地點","放寬篩選條件，或將部分地點恢復候選。");
        }
        IEnumerator Draw(Transform stage){if(drawing)yield break;var pool=Candidates();if(pool.Count==0){Toast("沒有符合條件的地點，不會自動恢復已排除的地點。");yield break;}drawing=true;var label=UI.Label(stage,"抽選中…",32,UI.Lime,TextAnchor.MiddleCenter);UI.At(label.rectTransform,50,490,908,55);var icon=stage.GetComponentInChildren<LineIcon>();for(float t=0;t<1.2f;t+=Time.unscaledDeltaTime){if(icon!=null)icon.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*20)*12);yield return null;}verdict=Recommendation.Random(Places,Filter,Store.Banned,new System.Random());drawing=false;Render();if(verdict!=null)Details(verdict);}
        void Profile(RectTransform c){
            Heading(c,"你的樂子，你決定。",profile+" · 儲存在這支手機");var stats=UI.Panel(c,"Personal Stats",UI.Surface);UI.Height(stats.transform,160);UI.At(UI.Label(stats.transform,Store.Favourites.Count+"  收藏",39,UI.Cyan,TextAnchor.MiddleCenter,true).rectTransform,25,35,460,80);UI.At(UI.Label(stats.transform,Store.Banned.Count+"  不喜歡",39,UI.Pink,TextAnchor.MiddleCenter,true).rectTransform,520,35,460,80);
            ActionItem(c,"管理不喜歡清單",BanModal,UI.Card);ActionItem(c,"嶺東 AR 拍攝與動態",()=>OpenAR(Places.First(x=>x.id=="ltu-chunan")),UI.Card);ActionItem(c,"我的拍攝草稿",DraftModal,UI.Card);ActionItem(c,"切換本機使用者",ProfileModal,UI.Card);ActionItem(c,"資料來源與版本",AboutModal,UI.Card);
            Paragraph(c,"不喜歡，就留在清單外。\n個人排除僅影響目前使用者，可隨時恢復。",130);
        }
        void Nav(){var bar=UI.Panel(page,"Navigation",UI.Surface,0);bar.rectTransform.anchorMin=Vector2.zero;bar.rectTransform.anchorMax=new Vector2(1,0);bar.rectTransform.pivot=new Vector2(.5f,0);bar.rectTransform.sizeDelta=new Vector2(0,146);string[] tabs={"探索","附近","裁決","收藏","我的"};string[] icons={"home","map","crown","heart","user"};for(int i=0;i<5;i++){string name=tabs[i];bool active=tab==name;var b=UI.Button(bar.transform,"",i==2?UI.Card:UI.Surface,UI.White,()=>Go(name));UI.At((RectTransform)b.transform,10+i*214,i==2?12:8,204,i==2?124:132);if(i==2)AppBrand.Logo(b.transform,17,10,170);else UI.Icon(b.transform,icons[i],active?UI.Lime:UI.Muted,78,14,48);UI.At(UI.Label(b.transform,name,26,i==2?UI.Lime:active?UI.Lime:UI.Muted,TextAnchor.MiddleCenter,active).rectTransform,10,78,184,40);}}
        public void CloseModal(){if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);modal=null;}}
        RectTransform Modal(string title){CloseModal();modal=UI.Rect("Modal "+title,safe);UI.Fill(modal);var bg=UI.Panel(modal,"Backdrop",UI.Bg,0);UI.Fill(bg.rectTransform);bg.raycastTarget=true;UI.At(UI.Label(modal,title,47,UI.White,TextAnchor.MiddleLeft,true).rectTransform,40,30,860,85);var x=UI.Button(modal,"",UI.Surface,UI.White,CloseModal);UI.At((RectTransform)x.transform,934,35,100,85);UI.Icon(x.transform,"close",UI.White,29,22,42);return UI.Scroll(modal,140,30);}
        public void Details(Place p){if(Store==null||Store.Banned.Contains(p.id))return;var c=Modal("樂子情報");var banner=UI.Panel(c,"Detail Category",Color.Lerp(UI.Surface,UI.CategoryColor(p.category),.12f),28);UI.Height(banner.transform,440);PlacePhoto.Create(banner.transform,p,0,0,1008,440,28);Heading(c,p.name,Price(p));ActionItem(c,"看看這裡的動態",()=>Feed(p),UI.Lime);ActionItem(c,"AR 拍攝 · 照片／短片",()=>OpenAR(p),UI.Card);Paragraph(c,p.description,150);Paragraph(c,"照片來源："+p.photoCredit,90);Paragraph(c,"地址  "+p.address,110);Paragraph(c,"費用  "+p.priceNote,160);Paragraph(c,"開放  "+p.hours,150);ActionItem(c,"開啟地圖導航  ↗",()=>Application.OpenURL("https://www.google.com/maps/dir/?api=1&destination="+p.latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+p.longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)),UI.Lime);ActionItem(c,Store.Favourites.Contains(p.id)?"取消收藏":"加入收藏",()=>Mutate(()=>Store.ToggleFavourite(p.id),()=>{Render();Details(p);}),UI.Card);ActionItem(c,"不喜歡這裡",()=>ConfirmBan(p),UI.Pink);ActionItem(c,"查看官方地點資料  ↗",()=>Application.OpenURL(p.source),UI.Card);Paragraph(c,"資料擷取："+p.checkedAt+"\n票價與營業狀態以官方最新公告為準。",110);}
        void ConfirmBan(Place p){var c=Modal("由你決定候選地點");Heading(c,"不再抽到這裡？",p.name);Paragraph(c,"標記不喜歡後，這裡會從你的探索、抽選、附近與收藏列表排除。可到「我的」恢復，不影響其他使用者。",210);ActionItem(c,"確認不喜歡",()=>Mutate(()=>Store.Ban(p.id),()=>{CloseModal();Render();Toast("已排除「"+p.name+"」，候選清單已更新。");}),UI.Pink);ActionItem(c,"再想一下",()=>Details(p),UI.Card);}
        void BanModal(){var c=Modal("不喜歡清單");Paragraph(c,"已排除 "+Store.Banned.Count+" 個地點\n恢復後，符合條件時才會再次成為候選。",120);if(Store.Banned.Count==0)Empty(c,"目前沒有排除地點","在地點情報頁按「不喜歡這裡」即可排除。");foreach(var p in Places.Where(p=>Store.Banned.Contains(p.id))){var r=UI.Panel(c,"Banned "+p.id,UI.Surface);UI.Height(r.transform,180);UI.At(UI.Label(r.transform,p.name,32,UI.White,TextAnchor.MiddleLeft,true).rectTransform,24,20,650,126);var b=UI.Button(r.transform,"恢復候選",UI.Pink,UI.White,()=>Mutate(()=>Store.Unban(p.id),()=>{Render();BanModal();}),27);UI.At((RectTransform)b.transform,726,50,250,80);}}
        void AreaModal(){var c=Modal("從哪裡找樂子");Paragraph(c,"選擇 GPS 定位，或直接探索指定區域。",85);ActionItem(c,Location.Busy?"定位中…":"使用目前 GPS 位置",()=>{if(Location.Busy)return;Toast("正在取得定位…");Location.Locate(message=>{if(Location.HasFix){Filter.latitude=Location.Latitude;Filter.longitude=Location.Longitude;usingGPS=true;area="目前位置";verdict=null;CloseModal();Render();}Toast(message);});},UI.Lime);string[] areas={"嶺東科技大學周邊","逢甲周邊","草悟道周邊","中央公園周邊"};double[] lats={24.13722,24.17951,24.14841,24.1800626},lons={120.60694,120.64632,120.66478,120.6560134};for(int i=0;i<areas.Length;i++){int j=i;ActionItem(c,areas[i],()=>{area=areas[j];Filter.latitude=lats[j];Filter.longitude=lons[j];usingGPS=false;verdict=null;CloseModal();Render();},UI.Card);}Paragraph(c,"指定區域只改變搜尋中心，不代表實際到訪。",100);}
        void FilterModal(){var c=Modal("依你的方式找樂子");Paragraph(c,"興趣",50);foreach(var s in Categories){string v=s;ActionItem(c,(Filter.category==v?"✓  ":"")+v,()=>{Filter.category=v;verdict=null;Render();FilterModal();},Filter.category==v?UI.Lime:UI.Card);}Paragraph(c,"每人費用上限（已知入場費用）",60);foreach(int cost in new[]{-1,0,100,200,500}){int n=cost;ActionItem(c,(Filter.maxBudget==n?"✓  ":"")+(n<0?"不限":n==0?"免費入場":"NT$ "+n+" 以內"),()=>{Filter.maxBudget=n;verdict=null;Render();FilterModal();},Filter.maxBudget==n?UI.Lime:UI.Card);}ActionItem(c,(Filter.includeUnknownPrice?"✓  ":"")+"包含費用待確認的地點",()=>{Filter.includeUnknownPrice=!Filter.includeUnknownPrice;verdict=null;Render();FilterModal();},Filter.includeUnknownPrice?UI.Lime:UI.Card);Paragraph(c,"搜尋半徑",60);foreach(int km in new[]{1,3,5,10,30}){int n=km;ActionItem(c,(Filter.radiusKm==n?"✓  ":"")+n+" km",()=>{Filter.radiusKm=n;verdict=null;Render();FilterModal();},Filter.radiusKm==n?UI.Lime:UI.Card);}ActionItem(c,"完成 · 查看 "+Candidates().Count+" 個結果",()=>{CloseModal();Render();},UI.Lime);}
        void ProfileModal(){var c=Modal("本機使用者");Paragraph(c,"每位使用者的不喜歡清單與收藏獨立保存。\n這是同一支手機的清單切換，並非線上帳號。",140);foreach(string name in new[]{"我的清單","朋友清單"}){string n=name;ActionItem(c,(profile==n?"✓  ":"")+n,()=>{profile=n;PlayerPrefs.SetString("activeProfile",n);PlayerPrefs.Save();LoadProfile();verdict=null;CloseModal();Render();},profile==n?UI.Lime:UI.Card);}}
        void AboutModal(){var c=Modal("關於樂子裁決所");AppBrand.Logo(UI.Item(c,270),84,0,840);Heading(c,"找樂子，不踩雷。","Android MVP  /  0.2.1");Paragraph(c,"臺中策展樣本 "+Places.Length+" 筆，來源為臺中市觀光旅遊局開放資料；非完整商家資料庫。定位用於本機距離計算；道路地圖會向 OpenStreetMap 請求可見區域圖磚，服務端可得知所瀏覽區域及 IP。",210);Paragraph(c,"發布動態會將你選擇的照片／影片與文字上傳至專題 Google Drive，所有 App 使用者皆可查看。未按發布前，媒體只保留為本機草稿。",190);ActionItem(c,"查看資料來源",()=>Application.OpenURL("https://data.gov.tw/dataset/85008"),UI.Card);Paragraph(c,"地點更新日期：2026-10-29\n字體：Noto Sans TC · SIL OFL\n主視覺為概念插畫，並非實際街景。\n道路地圖：© OpenStreetMap contributors。\n地圖導航與官方連結會開啟外部應用程式。",230);}
    }
}

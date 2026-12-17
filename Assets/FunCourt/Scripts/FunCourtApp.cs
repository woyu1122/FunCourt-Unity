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
        
        void Awake(){
            Instance=this;Application.targetFrameRate=60;Application.runInBackground=true;Screen.orientation=ScreenOrientation.Portrait;
            UI.Font=Resources.Load<Font>("NotoSansTC");UI.BoldFont=Resources.Load<Font>("NotoSansTCBold");Places=JsonUtility.FromJson<PlaceList>(Resources.Load<TextAsset>("places").text).places;
            Location=gameObject.AddComponent<LocationController>();SetupSocial();profile=PlayerPrefs.GetString("activeProfile","我的清單");LoadProfile();
            if(mainCanvas==null || home==null)throw new InvalidOperationException("請開啟 Assets/FunCourt/Scenes/Main.unity");
            Render();StartCoroutine(AppBrand.Intro(canvas));if(Store!=null&&!string.IsNullOrEmpty(Store.RecoveryWarning))Toast(Store.RecoveryWarning);
        }
#if UNITY_EDITOR
        readonly string qaId=Guid.NewGuid().ToString("N");
#endif
        void LoadProfile(){
            string root=Path.Combine(Application.persistentDataPath,"profiles");
#if UNITY_EDITOR
            if(System.Environment.GetCommandLineArgs().Any(x=>x=="PreviewRun.Start"))root=Path.Combine(Application.temporaryCachePath,"FunCourtQA",qaId);
#endif
            try{Store=new ProfileStore(root,profile);storeError=null;}catch(Exception e){Store=null;storeError=e.Message;}}
        void ApplySafeArea(){
            var a=lastSafe=Screen.safeArea;lastScreen=new Vector2(Screen.width,Screen.height);
            if(Screen.width<=0||Screen.height<=0)return;
            if(a.width<1||a.height<1)a=new Rect(0,0,Screen.width,Screen.height);
            safe.anchorMin=new Vector2(a.x/Screen.width,a.y/Screen.height);safe.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;
            var scale=canvas.GetComponent<CanvasScaler>();
            scale.referenceResolution=new Vector2(1080f*Screen.width/Mathf.Max(1,a.width),1920f);
        }
        void Update(){
            if(Screen.safeArea!=lastSafe||lastScreen.x!=Screen.width||lastScreen.y!=Screen.height)ApplySafeArea();
            if(toast!=null&&Time.unscaledTime>toastUntil)Destroy(toast.transform.parent.gameObject);
            if(IsARActive())return;
            if(editingSearch&&Time.unscaledTime>searchUntil)CommitSearch(pending);
            if(UnityEngine.InputSystem.Keyboard.current!=null&&UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame){
                if(modal!=null)CloseModal();else if(tab!="探索")Go("探索");
            }
        }
        public void Toast(string s){if(toast!=null)Destroy(toast.transform.parent.gameObject);var p=UI.Panel(safe,"Notice",UI.Line,20);p.rectTransform.anchorMin=new Vector2(.04f,0);p.rectTransform.anchorMax=new Vector2(.96f,0);p.rectTransform.pivot=new Vector2(.5f,0);p.rectTransform.anchoredPosition=new Vector2(0,190);p.rectTransform.sizeDelta=new Vector2(0,130);toast=UI.Label(p.transform,s,28,UI.White,TextAnchor.MiddleCenter);UI.Fill(toast.rectTransform,20,8,20,8);toastUntil=Time.unscaledTime+1.6f;}
        void Mutate(Action action,Action after=null){
            try{action();}catch(Exception e){Toast("清單未能儲存。"+e.Message);return;}
            if(verdict!=null&&Store.Banned.Contains(verdict.id))verdict=null;
            after?.Invoke();
        }
        public void Go(string name){if(drawing)return;if(tab!=name)visible=PageSize;tab=name;CloseModal();Render();}
        IEnumerator Fade(CanvasGroup g){for(float t=0;t<.22f;t+=Time.unscaledDeltaTime){if(g==null)yield break;g.alpha=Mathf.Clamp01(t/.22f);yield return null;}if(g!=null)g.alpha=1;}
        void Heading(Transform p,string title,string subtitle){var r=UI.Item(p,142);var lead=UI.Label(r,title,48,UI.White,TextAnchor.MiddleLeft,true);lead.resizeTextForBestFit=true;lead.resizeTextMinSize=32;lead.resizeTextMaxSize=48;UI.At(lead.rectTransform,0,0,1008,78);UI.At(UI.Label(r,subtitle,27,UI.Muted).rectTransform,0,83,1008,52);}
        void Paragraph(Transform p,string text,float height=100){var r=UI.Item(p,height);var copy=UI.Label(r,text,29,UI.Muted);UI.Fill(copy.rectTransform);copy.resizeTextForBestFit=true;copy.resizeTextMinSize=22;copy.resizeTextMaxSize=29;}
        void ActionItem(Transform p,string label,Action a,Color color){var r=UI.Item(p,100);var b=UI.Button(r,label,color,color==UI.Lime||color==UI.Attention?UI.Bg:UI.White,a);UI.Fill((RectTransform)b.transform);}
        string Budget(){return Filter.maxBudget<0?"預算不限":"NT$ "+Filter.maxBudget+" 以內";}
        public void PlaceCard(Transform parent,Place p,string order=""){
            var card=UI.Panel(parent,"Place "+p.id,UI.Surface,28);UI.Height(card.transform,242);var hit=card.gameObject.AddComponent<Button>();card.raycastTarget=true;hit.targetGraphic=card;hit.onClick.AddListener(()=>Details(p));
            PlacePhoto.Create(card.transform,p,16,16,300,210);
            var title=UI.Label(card.transform,order+p.name,35,UI.White,TextAnchor.MiddleLeft,true);
            title.resizeTextForBestFit=true;title.resizeTextMinSize=26;title.resizeTextMaxSize=35;
            UI.At(title.rectTransform,340,9,552,94);
            var distance=Distance(p);
            var metric=UI.Label(card.transform,distance=="0 m"?"搜尋中心":distance,30,UI.DistanceText,TextAnchor.MiddleLeft,true);
            UI.At(metric.rectTransform,340,103,228,51);
            var ruleX=340+Mathf.Min(220,Mathf.Ceil(metric.preferredWidth))+24;
            UI.At(UI.Panel(card.transform,"Divider",UI.Muted,2).rectTransform,ruleX,116,3,28);
            var fee=UI.Label(card.transform,Price(p),30,UI.FeeText,TextAnchor.MiddleLeft,true);
            UI.At(fee.rectTransform,ruleX+25,103,944-ruleX,51);
            UI.At(UI.Label(card.transform,string.Join("   /   ",p.tags),27,UI.Muted,TextAnchor.MiddleLeft).rectTransform,340,164,638,52);
            bool saved=Store.Favourites.Contains(p.id);var save=UI.Button(card.transform,"",UI.Card,UI.White,()=>Mutate(()=>Store.ToggleFavourite(p.id),Render));UI.At((RectTransform)save.transform,906,24,78,78);UI.Icon(save.transform,"bookmark",saved?UI.Lime:UI.Muted,20,20,38);
        }
        string Distance(Place p){double d=Geo.DistanceKm(Filter.latitude,Filter.longitude,p.latitude,p.longitude);return d<1?Math.Round(d*1000)+" m":d.ToString("0.0")+" km";}
        static string Price(Place p){return p.price<0?"費用待確認":p.price==0?"免費入場":"NT$ "+p.price+" 起";}
        void Empty(Transform p,string title,string hint){var r=UI.Panel(p,"Empty",UI.Surface,28);UI.Height(r.transform,290);UI.Icon(r.transform,"search",UI.Cyan,460,30,70);UI.At(UI.Label(r.transform,title,38,UI.White,TextAnchor.MiddleCenter,true).rectTransform,30,118,948,60);UI.At(UI.Label(r.transform,hint,27,UI.Muted,TextAnchor.MiddleCenter).rectTransform,30,195,948,78);}
        void Verdict(RectTransform c){
            var pool=Candidates();
            bool ready=verdict!=null&&pool.Exists(p=>p.id==verdict.id);
            if(pool.Count==0){
                Heading(c,"今天去哪？","沒有符合的地點");Empty(c,"試試其他條件","放寬距離或預算，保留不喜歡清單。");
                ActionItem(c,"調整篩選",FilterModal,UI.Lime);ActionItem(c,"清除篩選",ResetFilters,UI.Card);return;
            }
            var meta=UI.Item(c,92);
            UI.At(UI.Label(meta,ready?"這次，去這裡！":"今天去哪？",53,UI.White,TextAnchor.MiddleLeft,true).rectTransform,0,0,650,92);
            UI.At(UI.Label(meta,pool.Count+" 個候選",29,UI.Lime,TextAnchor.MiddleRight,true).rectTransform,630,0,370,92);
            var stage=UI.Panel(c,"Draw stage",UI.Surface,42);UI.Height(stage.transform,Mathf.Clamp((float)Screen.height/Screen.width*1080-950,746,1100));
            var frame=UI.Panel(stage.transform,"Scene",UI.Surface,42);UI.Fill(frame.rectTransform);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            var photo=UI.Rect("Feature",frame.transform).gameObject.AddComponent<RawImage>();UI.Fill(photo.rectTransform);photo.raycastTarget=false;
            if(ready)PlacePhoto.Load(photo,verdict,1008,stage.GetComponent<LayoutElement>().preferredHeight);
            else{photo.texture=Resources.Load<Texture2D>("CityHero");photo.uvRect=new Rect(.31f,.08f,.69f,.84f);}
            var shade=UI.Rect("Shade",frame.transform).gameObject.AddComponent<HorizontalFade>();shade.color=new Color(.005f,.015f,.05f,.74f);UI.Fill(shade.rectTransform);shade.raycastTarget=false;
            var tag=UI.Panel(frame.transform,"Draw State",UI.Lime,34);UI.At(tag.rectTransform,44,44,248,68);
            UI.Fill(UI.Label(tag.transform,ready?verdict.category+"   /   "+Distance(verdict):"隨 機 裁 決",26,UI.Bg,TextAnchor.MiddleCenter,true).rectTransform,7,0,7,0);
            var strip=UI.Panel(frame.transform,"Caption",UI.Surface,28);UI.At(strip.rectTransform,32,stage.GetComponent<LayoutElement>().preferredHeight-214,944,180);
            var title=UI.Label(strip.transform,ready?verdict.name:"下一站，交給運氣。",49,UI.White,TextAnchor.MiddleLeft,true);
            title.resizeTextForBestFit=true;title.resizeTextMinSize=32;title.resizeTextMaxSize=49;
            UI.At(title.rectTransform,32,14,870,80);
            var sub=UI.Label(strip.transform,ready?string.Join("  ·  ",verdict.tags):Filter.category+"   /   "+Budget()+"   /   "+Filter.radiusKm+" km",29,UI.Muted,TextAnchor.MiddleLeft);
            UI.At(sub.rectTransform,34,95,868,60);
            if(ready){
                var info=stage.gameObject.AddComponent<Button>();stage.raycastTarget=true;info.targetGraphic=stage;info.onClick.AddListener(()=>Details(verdict));
                ActionItem(c,"查看地點",()=>Details(verdict),UI.Lime);
                var actions=UI.Item(c,102);
                Duo(actions,"開啟 Google Maps",()=>Navigate(verdict),"不喜歡這裡",()=>ConfirmBan(verdict));
            }
            var draw=UI.Item(c,113);
            var go=UI.Button(draw,ready?"再抽一次":"隨機抽一個",ready?UI.Card:UI.Lime,ready?UI.White:UI.Bg,()=>StartCoroutine(DrawRoll(photo,title,sub,pool)),36);
            UI.Fill((RectTransform)go.transform);go.GetComponent<RoundedPanel>().radius=57;
            UI.Icon(go.transform,"spark",ready?UI.Lime:UI.Bg,325,33,47);
            if(!ready)ActionItem(c,"調整篩選",FilterModal,UI.Card);
        }
        readonly System.Random rng=new System.Random();
        IEnumerator DrawRoll(RawImage img,Text title,Text sub,List<Place> pool){
            if(drawing||pool.Count==0)yield break;
            drawing=true;
            var shield=UI.Panel(safe,"Drawing",Color.clear,0);UI.Fill(shield.rectTransform);shield.raycastTarget=true;
            var pick=pool[rng.Next(pool.Count)];
            try{
                for(int i=0;i<9;i++){
                    var p=pool[(i*3+i/2)%Math.Min(pool.Count,8)];
                    PlacePhoto.Load(img,p,1008,Mathf.Max(1,img.rectTransform.rect.height));title.text=p.name;sub.text="抽選中"+new string('·',1+i%3);
                    float duration=.07f+i*i*.0027f;
                    for(float t=0;t<duration;t+=Time.unscaledDeltaTime){
                        if(img==null)yield break;
                        img.transform.localScale=Vector3.one*(1.1f-.1f*t/duration);
                        yield return null;
                    }
                }
                verdict=pick;
            }finally{drawing=false;if(shield!=null)Destroy(shield.gameObject);}
            Render();
        }
        void Duo(Transform row,string left,Action a,string right,Action b){
            var x=UI.Button(row,left,UI.Card,UI.White,a,29);UI.At((RectTransform)x.transform,0,0,492,100);
            var y=UI.Button(row,right,UI.Card,UI.White,b,29);UI.At((RectTransform)y.transform,516,0,492,100);
        }
        static void Navigate(Place p){
            var fmt=System.Globalization.CultureInfo.InvariantCulture;
            Application.OpenURL("https://www.google.com/maps/dir/?api=1&destination="+p.latitude.ToString(fmt)+","+p.longitude.ToString(fmt));
        }
        public void Details(Place p){
            if(p==null||Store==null||Store.Banned.Contains(p.id))return;
            var c=Modal("地點情報");
            var banner=UI.Item(c,480);PlacePhoto.Create(banner,p,0,0,1008,480,32);
            Heading(c,p.name,(Distance(p)=="0 m"?"搜尋中心":Distance(p))+"    /    "+p.category+"    /    "+Price(p));
            ActionItem(c,"開啟 Google Maps  ↗",()=>Navigate(p),UI.Lime);
            Duo(UI.Item(c,100),Store.Favourites.Contains(p.id)?"取消收藏":"加入收藏",()=>Mutate(()=>Store.ToggleFavourite(p.id),()=>{Render();Details(p);}),"不喜歡這裡",()=>ConfirmBan(p));
            Duo(UI.Item(c,100),"AR 拍攝",()=>OpenAR(p),"地點動態",()=>Feed(p));
            Paragraph(c,p.description,Mathf.Ceil(p.description.Length/32f)*48+12);Paragraph(c,p.address,54);
            Paragraph(c,"費用　"+p.priceNote,Mathf.Ceil((p.priceNote.Length+3)/31f)*48+12);Paragraph(c,"開放　"+p.hours,Mathf.Ceil((p.hours.Length+3)/31f)*48+12);
            ActionItem(c,"官方地點資料  ↗",()=>Application.OpenURL(p.source),UI.Card);
            Paragraph(c,"照片　"+p.photoCredit+"\n更新　"+p.checkedAt+"   ·   費用及開放時間以現場為準",150);
        }
        void BanModal(){
            var c=Modal("不喜歡清單");
            var items=Places.Where(p=>Store.Banned.Contains(p.id)).ToList();
            var info=UI.Item(c,104);UI.Icon(info,"ban",UI.Attention,2,15,72);
            UI.At(UI.Label(info,"已排除 "+items.Count+" 個地點",38,UI.White,TextAnchor.MiddleLeft,true).rectTransform,102,0,870,100);
            if(items.Count==0)Empty(c,"這裡還沒有地點","在地點頁按「不喜歡這裡」即可排除。");
            foreach(var p in items){
                var item=UI.Panel(c,"Banned "+p.id,UI.Surface,30);UI.Height(item.transform,198);
                PlacePhoto.Create(item.transform,p,15,15,206,168,22);
                var title=UI.Label(item.transform,p.name,30,UI.White,TextAnchor.MiddleLeft,true);
                UI.At(title.rectTransform,246,16,490,96);
                UI.At(UI.Label(item.transform,p.category+"   /   "+Distance(p),25,UI.Muted,TextAnchor.MiddleLeft).rectTransform,246,118,484,53);
                var b=UI.Button(item.transform,"恢復候選",UI.Attention,UI.Bg,()=>Mutate(()=>Store.Unban(p.id),()=>{Render();BanModal();}),27);
                UI.At((RectTransform)b.transform,748,55,232,88);b.GetComponent<RoundedPanel>().radius=45;
            }
        }
        void FilterModal(){
            var c=Modal("篩選");
            var draft=new Filters{latitude=Filter.latitude,longitude=Filter.longitude,category=Filter.category,search=Filter.search,maxBudget=Filter.maxBudget,radiusKm=Filter.radiusKm,includeUnknownPrice=Filter.includeUnknownPrice};
            var refreshers=new List<Action>();
            void Refresh(){foreach(var fn in refreshers)fn();}
            void Option(Transform row,int col,int cols,string label,Func<bool> selected,Action update){
                float slot=1024f/cols;
                var b=UI.Button(row,label,UI.Card,UI.White,()=>{update();Refresh();},28);
                UI.At((RectTransform)b.transform,slot*col,0,slot-16,94);b.GetComponent<RoundedPanel>().radius=36;
                refreshers.Add(()=>{bool on=selected();b.GetComponent<RoundedPanel>().color=on?UI.Lime:UI.Card;b.GetComponentInChildren<Text>().color=on?UI.Bg:UI.White;});
            }
            void Section(string name){
                var r=UI.Item(c,72);UI.Fill(UI.Label(r,name,33,UI.White,TextAnchor.MiddleLeft,true).rectTransform);
            }
            Section("興趣");
            var cats=UI.Item(c,94);
            for(int i=0;i<Categories.Length;i++){string cat=Categories[i];Option(cats,i,6,cat,()=>draft.category==cat,()=>draft.category=cat);}
            Section("搜尋半徑");
            var range=UI.Item(c,94);int k=0;
            foreach(int km in new[]{1,3,5,10,30})Option(range,k++,5,km+" km",()=>draft.radiusKm==km,()=>draft.radiusKm=km);
            Section("每人預算上限");
            var cost=UI.Item(c,94);k=0;
            foreach(int n in new[]{-1,0,100,200,500})Option(cost,k++,5,n<0?"不限":n==0?"免費":"$ "+n,()=>draft.maxBudget==n,()=>draft.maxBudget=n);
            var unknown=UI.Button(UI.Item(c,94),"包含費用待確認的地點",UI.Card,UI.White,()=>{draft.includeUnknownPrice=!draft.includeUnknownPrice;Refresh();},29);
            UI.Fill((RectTransform)unknown.transform);var mark=UI.Icon(unknown.transform,"ring",UI.Muted,35,25,44);
            var dot=UI.Panel(unknown.transform,"Checked",UI.Lime,13);UI.At(dot.rectTransform,45,35,24,24);
            refreshers.Add(()=>{dot.gameObject.SetActive(draft.includeUnknownPrice);mark.color=draft.includeUnknownPrice?UI.Lime:UI.Muted;});
            var apply=UI.Button(UI.Item(c,110),"套用",UI.Lime,UI.Bg,()=>{Filter=draft;CloseModal();Changed();},33);
            UI.Fill((RectTransform)apply.transform);apply.GetComponent<RoundedPanel>().radius=55;
            refreshers.Add(()=>apply.GetComponentInChildren<Text>().text="查看 "+Recommendation.Filter(Places,draft,Store.Banned).Count+" 個地點");
            ActionItem(c,"重設全部篩選",ResetFilters,UI.Surface);Refresh();
        }


        void Profile(RectTransform c){
            var head=UI.Panel(c,"Profile",UI.Card,32);UI.Height(head.transform,342);
            head.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            var image=UI.Rect("Night",head.transform).gameObject.AddComponent<RawImage>();image.texture=Resources.Load<Texture2D>("CityHero");image.raycastTarget=false;UI.Fill(image.rectTransform);image.uvRect=new Rect(.03f,.29f,.96f,.5f);
            var shade=UI.Panel(head.transform,"Profile contrast",UI.Bg,0);UI.At(shade.rectTransform,0,0,342,342);
            var fade=UI.Rect("Cover",head.transform).gameObject.AddComponent<HorizontalFade>();UI.At(fade.rectTransform,342,0,520,342);fade.color=UI.Bg;fade.raycastTarget=false;
            UI.At(UI.Label(head.transform,profile,54,UI.White,TextAnchor.MiddleLeft,true).rectTransform,42,82,660,88);
            UI.At(UI.Label(head.transform,"儲存在這部手機",29,UI.Muted).rectTransform,44,188,670,58);
            var counts=UI.Item(c,162);
            void Stat(int x,string kind,string label,Color color,Action click){
                var btn=UI.Button(counts,"",UI.Surface,UI.White,click);UI.At((RectTransform)btn.transform,x,0,492,162);
                UI.Icon(btn.transform,kind,color,48,51,58);
                UI.At(UI.Label(btn.transform,label,37,UI.White,TextAnchor.MiddleLeft,true).rectTransform,140,0,335,162);
            }
            Stat(0,"bookmark",Store.Favourites.Count(id=>!Store.Banned.Contains(id))+"  收藏",UI.Lime,()=>Go("收藏"));
            Stat(516,"ban",Store.Banned.Count+"  不喜歡",UI.Attention,BanModal);
            void Link(string kind,string title,Action action){
                var btn=UI.Button(UI.Item(c,119),"",UI.Surface,UI.White,action);
                UI.Fill((RectTransform)btn.transform);
                UI.Icon(btn.transform,kind,UI.Cyan,35,35,49);
                UI.At(UI.Label(btn.transform,title,32,UI.White,TextAnchor.MiddleLeft,true).rectTransform,118,0,760,119);
                UI.Icon(btn.transform,"arrow",UI.Muted,917,39,42);
            }
            Link("ban","管理不喜歡清單",BanModal);
            Link("camera","附近 AR 到訪與拍攝",Campus);
            Link("art","我的拍攝草稿",DraftModal);
            Link("user","切換本機使用者",ProfileModal);
            Link("spark","資料來源與版本",AboutModal);
        }
        public void CloseModal(){if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);modal=null;}}
        RectTransform Modal(string title){CloseModal();modal=UI.Rect("Modal "+title,safe);UI.Fill(modal);var bg=UI.Panel(modal,"Backdrop",UI.Bg,0);UI.Fill(bg.rectTransform);bg.raycastTarget=true;UI.At(UI.Label(modal,title,47,UI.White,TextAnchor.MiddleLeft,true).rectTransform,40,30,860,85);var x=UI.Button(modal,"",UI.Surface,UI.White,CloseModal);UI.At((RectTransform)x.transform,934,35,100,85);UI.Icon(x.transform,"close",UI.White,29,22,42);return UI.Scroll(modal,140,30);}
        void ConfirmBan(Place p){var c=Modal("不喜歡這裡");var frame=UI.Item(c,406);PlacePhoto.Create(frame,p,0,0,1008,406,32);Heading(c,"不再抽到這裡？",p.name);Paragraph(c,"只對你隱藏。隨時可到「我的」恢復候選。",106);ActionItem(c,"確認不喜歡",()=>Mutate(()=>Store.Ban(p.id),()=>{CloseModal();Render();Toast("已排除「"+p.name+"」，候選清單已更新。");}),UI.Attention);ActionItem(c,"再想一下",()=>Details(p),UI.Card);}
        void AreaModal(){var c=Modal("從哪裡找樂子");Paragraph(c,"選擇 GPS 定位，或直接探索指定區域。",85);ActionItem(c,Location.Busy?"定位中…":"使用目前 GPS 位置",()=>{if(Location.Busy){Toast("正在定位…");return;}Toast("正在定位…");Location.Locate(message=>{if(c==null || !c.gameObject.activeInHierarchy)return;if(Location.HasFix){Filter.latitude=Location.Latitude;Filter.longitude=Location.Longitude;usingGPS=true;area="目前位置";verdict=null;CloseModal();Render();}Toast(message);});},UI.Lime);string[] areas={"嶺東科技大學周邊","逢甲周邊","草悟道周邊","中央公園周邊"};double[] lats={24.13722,24.17951,24.14841,24.1800626},lons={120.60694,120.64632,120.66478,120.6560134};for(int i=0;i<areas.Length;i++){int j=i;ActionItem(c,areas[i],()=>{area=areas[j];Filter.latitude=lats[j];Filter.longitude=lons[j];usingGPS=false;verdict=null;CloseModal();Render();},UI.Card);}Paragraph(c,"指定區域只改變搜尋中心，不代表實際到訪。",100);}
        void ProfileModal(){var c=Modal("本機使用者");Paragraph(c,"每位使用者的不喜歡清單與收藏獨立保存。\n這是同一支手機的清單切換，並非線上帳號。",140);foreach(string name in new[]{"我的清單","朋友清單"}){string n=name;ActionItem(c,(profile==n?"✓  ":"")+n,()=>{profile=n;PlayerPrefs.SetString("activeProfile",n);PlayerPrefs.Save();LoadProfile();verdict=null;CloseModal();Render();},profile==n?UI.Lime:UI.Card);}}
        void AboutModal(){var c=Modal("關於樂子裁決所");AppBrand.Logo(UI.Item(c,270),84,0,840);Heading(c,"找樂子，不踩雷。","Android MVP  /  0.3.2");Paragraph(c,"臺中策展樣本 "+Places.Length+" 筆，來源為臺中市觀光旅遊局開放資料；非完整商家資料庫。定位用於本機距離計算；道路地圖會向 OpenStreetMap 請求可見區域圖磚，服務端可得知所瀏覽區域及 IP。",210);Paragraph(c,"發布動態會將你選擇的照片／影片與文字上傳至專題 Google Drive，所有 App 使用者皆可查看。未按發布前，媒體只保留為本機草稿。",190);ActionItem(c,"查看資料來源",()=>Application.OpenURL("https://data.gov.tw/dataset/85008"),UI.Card);Paragraph(c,"地點更新日期：2026-10-29\n字體：Noto Sans TC · SIL OFL\n主視覺為概念插畫，並非實際街景。\n道路地圖：© OpenStreetMap contributors。\n地圖導航與官方連結會開啟外部應用程式。",230);}
    }
}

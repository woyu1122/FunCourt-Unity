using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static FunCourt.UI;

namespace FunCourt
{
    public partial class FunCourtApp
    {
        [Header("Unity layout")]
        public Canvas mainCanvas;
        public RectTransform home;
        public RectTransform navigation;
        public RectTransform topBar;
        public RectTransform cardPrefab;
        public RectTransform discoveryBar;
        public RectTransform exploreList;
        public InputField searchBox;

        readonly List<RectTransform> gridRows=new List<RectTransform>();
        const int PageSize=8;
        int visible=PageSize;
        string lastTab;
        Rect lastSafe;
        Vector2 lastScreen;
        bool bound, editingSearch;
        float searchUntil;
        string pending="";
        static readonly string[] Sections={"探索","附近","裁決","收藏","我的"};
        static readonly Color Ink=Hex("0C1B2E");

        static T Part<T>(Transform root,string path) where T:Component =>root.Find(path).GetComponent<T>();
        static void Hook(Transform root,string path,Action press)
        {
            var button=Part<Button>(root,path);
            button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>press());
        }
        static void SetTitle(Transform root,string path,string value)
        {
            var t=Part<Text>(root,path);if(t.text!=value)t.text=value;
        }
        void BindShell()
        {
            canvas=mainCanvas; safe=(RectTransform)home.parent;
            ApplySafeArea();
            Hook(topBar,"Location",AreaModal);
            Hook(topBar,"Profile",()=>Go("我的"));
            Hook(topBar,"Camera",Campus);
            Hook(discoveryBar,"Filters",FilterModal);
            Hook(discoveryBar,"Clear",()=>{searchBox.SetTextWithoutNotify("");CommitSearch("");});
            searchBox.onValueChanged.AddListener(q=>{
                editingSearch=true;pending=q;searchUntil=Time.unscaledTime+.24f;
                discoveryBar.Find("Clear").gameObject.SetActive(q.Length>0);
            });
            searchBox.onEndEdit.AddListener(CommitSearch);
            for(int i=0;i<Categories.Length;i++){
                string cat=Categories[i]; Hook(discoveryBar,"Categories/"+cat,()=>{
                    if(Filter.category==cat)return;
                    Filter.category=cat;Changed();
                });
            }
            for(int i=0;i<Sections.Length;i++){
                string name=Sections[i];Hook(navigation,name,()=>Go(name));
            }
            if (exploreList.Find("AR Visit") != null) Hook(exploreList,"AR Visit",Campus);
            Hook(exploreList,"Map Banner",()=>Go("附近"));
            Hook(exploreList,"Result Heading/Mode",()=>Go("裁決"));
            Hook(exploreList,"Load More",()=>{visible+=PageSize;RefreshGrid(false);});
            Hook(exploreList,"No Results/Reset",ResetFilters);
            foreach(Transform child in exploreList)
                if(child.name.StartsWith("Row ",StringComparison.Ordinal))gridRows.Add((RectTransform)child);
            bound=true;
        }
        void Campus(){
            if(Store==null){Toast("請先恢復本機清單。");return;}
            var sample=Places.FirstOrDefault(p=>p.id=="ltu-chunan"&&!Store.Banned.Contains(p.id))
                ?? Places.FirstOrDefault(p=>!Store.Banned.Contains(p.id)&&Geo.Valid(p.latitude,p.longitude));
            if(sample==null){Toast("目前沒有可探索的地點。");return;}
            OpenAR(sample,true);
        }
        void CommitSearch(string value){
            editingSearch=false;
            string clean=(value??"").Trim();
            if(Filter.search==clean)return;
            Filter.search=clean;Changed();
        }
        void Changed()
        {
            verdict=null;visible=PageSize;Render();
        }
        void ResetFilters()
        {
            Filter.category="全部";Filter.search="";Filter.radiusKm=10;Filter.maxBudget=-1;
            Filter.includeUnknownPrice=true;editingSearch=false;CloseModal();Changed();
        }
        void RefreshHeader()
        {
            SetTitle(topBar,"Location/Area",usingGPS?"目前位置":area.Replace("嶺東科技大學周邊","嶺東周邊"));
            var filters=Filter.radiusKm!=10||Filter.maxBudget>=0||!Filter.includeUnknownPrice;
            discoveryBar.Find("Filters/Active").gameObject.SetActive(filters);
            if(!searchBox.isFocused) searchBox.SetTextWithoutNotify(Filter.search);
            discoveryBar.Find("Clear").gameObject.SetActive(!string.IsNullOrEmpty(searchBox.text));
            foreach(var cat in Categories){
                Transform btn=discoveryBar.Find("Categories/"+cat);
                bool active=Filter.category==cat;
                btn.GetComponent<RoundedPanel>().color=active?Lime:Line;
                Part<RoundedPanel>(btn,"Inside").color=active?Lime:Surface;
                Part<Text>(btn,"Caption").color=active?Bg:White;
                Part<LineIcon>(btn,"Symbol").color=active?Bg:White;
            }
            foreach(string name in Sections){
                var item=navigation.Find(name);bool active=tab==name;
                Part<Text>(item,"Caption").color=active?Lime:White;
                Part<LineIcon>(item,"Symbol").color=active||name=="裁決"?Lime:Muted;
                item.Find("Selected").gameObject.SetActive(active);
            }
        }
        void Render()
        {
            if(!bound)BindShell();
            if(page!=null){page.gameObject.SetActive(false);Destroy(page.gameObject);page=null;}
            bool explore=tab=="探索"&&Store!=null;
            bool discovery=Store!=null&&(explore||tab=="附近");
            home.gameObject.SetActive(explore);discoveryBar.gameObject.SetActive(discovery);
            RefreshHeader();
            if(explore)RefreshGrid(true);
            else{
                page=Rect("Page "+tab,safe);Fill(page);page.SetSiblingIndex(navigation.GetSiblingIndex());
                if(Store!=null && tab=="附近")MapView(page);
                else{
                    var c=Scroll(page,150,166);
                    if(Store==null){
                        Heading(c,"清單需要修復","為保護已排除的地點，暫停列出候選。");
                        Paragraph(c,storeError,180);ActionItem(c,"重試讀取",()=>{LoadProfile();Render();},Lime);
                        ActionItem(c,"切換本機使用者",ProfileModal,Card);
                    }else if(tab=="裁決")Verdict(c);
                    else if(tab=="收藏"){
                        var items=Places.Where(p=>Store.Favourites.Contains(p.id)&&!Store.Banned.Contains(p.id)).ToList();
                        Heading(c,"我的收藏",items.Count+" 個地點　·　"+profile);
                        if(items.Count==0){Empty(c,"想去的地方，先收起來","在探索頁按下書籤，這裡就會出現地點。");ActionItem(c,"回探索找樂子",()=>Go("探索"),Lime);}
                        foreach(var p in items)PlaceCard(c,p);
                    }else Profile(c);
                }
                if(lastTab!=tab)StartCoroutine(Fade(page.gameObject.AddComponent<CanvasGroup>()));
            }
            lastTab=tab;
        }
        void RefreshGrid(bool reset)
        {
            var visit=exploreList.Find("AR Visit");
            if(visit!=null)visit.gameObject.SetActive(string.IsNullOrEmpty(Filter.search));
            var items=Candidates(); int count=Math.Min(visible,items.Count);
            SetTitle(exploreList,"Map Banner/Summary",(usingGPS?"目前位置":area.Replace("嶺東科技大學周邊","嶺東周邊"))+"  ·  "+Filter.radiusKm+" km\n"+items.Count+" 個地點符合條件");
            SetTitle(exploreList,"Result Heading/Count",items.Count.ToString("00"));
            exploreList.Find("No Results").gameObject.SetActive(count==0);
            var more=exploreList.Find("Load More");
            more.gameObject.SetActive(items.Count>count);
            SetTitle(more,"Caption","再看 "+Math.Min(PageSize,items.Count-count)+" 個地點");
            if(reset)home.GetComponent<ScrollRect>().StopMovement();
            int needed=(count+1)/2;
            while(gridRows.Count<needed){
                var row=Item(exploreList,404);row.name="Row "+gridRows.Count;
                row.SetSiblingIndex(more.GetSiblingIndex());
                for(int j=0;j<2;j++){
                    var card=Instantiate(cardPrefab,row,false);
                    At(card,j*516,0,492,404);
                }
                gridRows.Add(row);
            }
            for(int i=0;i<gridRows.Count;i++){
                var row=gridRows[i];row.gameObject.SetActive(i<needed);
                if(i>=needed)continue;
                for(int j=0;j<2;j++){
                    int k=2*i+j;Transform tile=row.GetChild(j);tile.gameObject.SetActive(k<count);
                    if(k<count && (reset||k>=count-PageSize-1 || tile.name!="Place "+items[k].id))BindCard(tile,items[k]);
                }
            }
            if(reset)exploreList.anchoredPosition=Vector2.zero;
        }
        void BindCard(Transform tile,Place p)
        {
            SetCardContent(tile,p,Distance(p),Price(p));
            Hook(tile,"Bookmark",()=>Mutate(()=>Store.ToggleFavourite(p.id),()=>StyleBookmark(tile,p)));
            var button=tile.GetComponent<Button>();button.onClick.RemoveAllListeners();button.onClick.AddListener(()=>Details(p));
            StyleBookmark(tile,p);
        }
        void StyleBookmark(Transform tile,Place p)
        {
            bool saved=Store.Favourites.Contains(p.id);
            Part<LineIcon>(tile,"Bookmark/Symbol").color=saved?Bg:Ink;
            Part<RoundedPanel>(tile,"Bookmark").color=saved?Lime:Color.clear;
        }
        public static void SetCardContent(Transform tile,Place p,string distance,string price)
        {
            tile.name="Place "+p.id;
            var img=Part<RawImage>(tile,"Frame/Picture");
            PlacePhoto.Load(img,p,492,208);
            SetTitle(tile,"Title",p.name);
            SetTitle(tile,"Frame/Distance/Value",distance=="0 m"?"搜尋中心":distance);
            SetTitle(tile,"Category/Value",p.category);
            Part<RoundedPanel>(tile,"Category").color=Color.Lerp(CategoryColor(p.category),Color.white,.74f);
            var tags=p.tags.Where(t=>t!=p.category && t.Length<=6).Take(2);
            SetTitle(tile,"Tags",string.Join("  ·  ",tags));
            SetTitle(tile,"Price",price);
        }
        void MapView(RectTransform parent)
        {
            var list=Candidates();
            var c=Scroll(parent,358,166);
            var v=c.GetComponent<VerticalLayoutGroup>();v.padding.top=6;
            var map=Panel(c,"Road Map",Hex("E8EBEA"),0);Height(map.transform,1050);
            map.gameObject.AddComponent<RoadMap>().Init(Filter.latitude,Filter.longitude,list,Details);
            var info=Item(c,84);
            At(Label(info,"附近有 "+list.Count+" 個地點",33,White,TextAnchor.MiddleLeft,true).rectTransform,0,0,535,84);
            var external=Button(info,"Google Maps  ↗",Card,Lime,()=>Application.OpenURL("https://www.google.com/maps/search/?api=1&query="+Filter.latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+Filter.longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)),28);
            At((RectTransform)external.transform,580,0,428,84);
            if(list.Count==0){Empty(c,"附近暫無結果","可調整距離、預算或區域。");ActionItem(c,"清除篩選",ResetFilters,Lime);}
            else{
                int limit=8; Action more=null;
                more=()=>{
                    for(int k=limit-8;k<Math.Min(limit,list.Count);k++) PlaceCard(c,list[k],(k+1).ToString("00")+"  ");
                    if(list.Count<=limit)return;
                    var b=Button(c,"載入更多地點",Card,Lime,()=>{});
                    Height(b.transform,94);b.onClick.AddListener(()=>{b.gameObject.SetActive(false);Destroy(b.gameObject);limit+=8;more();});
                };
                more();
            }
        }
    }
}

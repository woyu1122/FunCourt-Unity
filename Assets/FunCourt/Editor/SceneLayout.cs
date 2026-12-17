using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static FunCourt.UI;
using Object=UnityEngine.Object;

namespace FunCourt.Editor
{
    public static class SceneLayout
    {
        const string Path="Assets/FunCourt/Scenes/Main.unity";
        const string DirectoryName="Assets/FunCourt/Prefabs";
        static readonly Color ink=TitleInk,slate=OnPaper;
        static RectTransform Box(Transform p,string name,Color color,float radius,float x,float y,float w,float h){
            var r=Panel(p,name,color,radius).rectTransform;At(r,x,y,w,h);return r;
        }
        static RectTransform Tap(Transform p,string name,Color color,float radius,float x,float y,float w,float h){
            var r=Box(p,name,color,radius,x,y,w,h);var g=r.GetComponent<RoundedPanel>();g.raycastTarget=true;
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=g;
            b.navigation=new Navigation{mode=Navigation.Mode.None};return r;
        }
        static Text Copy(Transform p,string key,string value,int font,Color color,float x,float y,float w,float h,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft){
            var t=Label(p,value,font,color,align,bold);t.name=key;At(t.rectTransform,x,y,w,h);return t;
        }
        static Text Center(Transform p,string key,string value,int size,Color color,float x,float y,float w,float h,bool bold=false)=>Copy(p,key,value,size,color,x,y,w,h,bold,TextAnchor.MiddleCenter);
        static void Symbol(Transform parent,string kind,Color color,float x,float y,float size){
            var g=Icon(parent,kind,color,x,y,size);g.name="Symbol";
        }
        static RectTransform StorePrefab(RectTransform root,string name){
            var go=PrefabUtility.SaveAsPrefabAsset(root.gameObject,DirectoryName+"/"+name+".prefab");
            Object.DestroyImmediate(root.gameObject);
            return go.GetComponent<RectTransform>();
        }
        static RectTransform CardTemplate(){
            var r=Tap(null,"Place Card",Paper,29,0,0,492,404);
            var frame=Box(r,"Frame",Card,29,0,0,492,208);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            var photo=Rect("Picture",frame).gameObject.AddComponent<RawImage>();Fill(photo.rectTransform);photo.raycastTarget=false;
            Box(frame,"Join",Paper,0,0,208,492,1);
            var d=Box(frame,"Distance",Surface,27,14,140,183,56);
            Symbol(d,"pin",DistanceText,13,12,31);Center(d,"Value","491 m",26,DistanceText,38,0,137,55,true);
            var title=Copy(r,"Title","地點",33,ink,21,213,454,66,true);
            title.resizeTextForBestFit=true;title.resizeTextMinSize=23;title.resizeTextMaxSize=33;title.horizontalOverflow=HorizontalWrapMode.Wrap;
            var cat=Box(r,"Category",Hex("FFE4EE"),14,20,282,95,46);
            Center(cat,"Value","文藝",23,ink,1,0,93,46,true);
            var tags=Copy(r,"Tags","臺中",25,slate,131,282,340,46);
            tags.resizeTextForBestFit=true;tags.resizeTextMinSize=21;tags.resizeTextMaxSize=25;
            Copy(r,"Price","費用待確認",26,slate,22,333,345,54,true);
            var save=Tap(r,"Bookmark",Color.clear,29,400,317,82,80);Symbol(save,"bookmark",ink,21,20,40);
            return StorePrefab(r,"PlaceCard");
        }
        static RectTransform Hero(){
            var root=Tap(null,"Map Banner",Line,33,0,0,1008,424);Height(root,424);
            var mask=Box(root,"Panorama",Bg,32,2,2,1004,420);mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            var grid=Rect("Street illustration",mask).gameObject.AddComponent<CityGrid>();Fill(grid.rectTransform);grid.raycastTarget=false;
            var fade=Rect("Shade",mask).gameObject.AddComponent<HorizontalFade>();At(fade.rectTransform,0,0,710,420);fade.raycastTarget=false;fade.color=Hex("041122");
            for(int i=0;i<3;i++){
                float x=new[]{569,875,726}[i],y=new[]{250,84,246}[i];
                Color col=new[]{Pink,Lime,Cyan}[i];
                var beacon=Rect("Beacon "+i,mask);
                At(beacon,x-50,y-50,100,100);
                for(int j=0;j<4;j++){
                    float m=j*6;
                    Box(beacon,"Glow",new Color(col.r,col.g,col.b,.055f+j*.05f),70,-11+m,-11+m,122-2*m,122-2*m);
                }
                var tip=Box(beacon,"Pointer",col,6,50,76,26,26);
                tip.localRotation=Quaternion.Euler(0,0,-45);
                Box(beacon,"Marker",col,45,10,10,80,80);
                Symbol(beacon,new[]{"camera","leaf","game"}[i],Bg,26,26,48);
            }
            Box(mask,"Area",new Color(0,.75f,1,.15f),100,650,75,154,154);
            Box(mask,"Accuracy",new Color(0,.75f,1,.26f),80,682,107,90,90);
            Box(mask,"Centre",White,26,702,127,50,50);
            Box(mask,"Here",Hex("2377FA"),21,707,132,40,40);
            Copy(root,"Eyebrow","用地圖",61,White,41,16,430,86,true);
            var title=Copy(root,"Title","找<color=#DEFF32>你的</color>樂子",65,White,40,88,510,96,true);
            Copy(root,"Summary","嶺東周邊  ·  10 km\n65 個地點符合條件",29,White,44,190,520,100);
            var go=Box(root,"Go",Lime,44,42,308,346,83);
            Center(go,"Label","打開地圖探索",29,Bg,12,0,265,83,true);Symbol(go,"arrow",Bg,271,22,39);
            return StorePrefab(root,"MapBanner");
        }
        static RectTransform Nav(){
            var r=Box(null,"Navigation",Hex("071728"),0,0,0,1080,157);
            r.anchorMin=Vector2.zero;r.anchorMax=new Vector2(1,0);r.pivot=new Vector2(.5f,0);r.sizeDelta=new Vector2(0,157);r.anchoredPosition=Vector2.zero;
            Box(r,"Hairline",Line,0,0,0,1080,2);
            string[] labels={"探索","附近","裁決","收藏","我的"};
            for(int i=0;i<5;i++){
                bool main=i==2;
                var tab=Tap(r,labels[i],Color.clear,0,i*216,0,216,157);
                if(main){
                    for(int j=0;j<4;j++)Box(tab,"Pulse",new Color(1,.08f,.47f,.06f+j*.024f),100,23+j*5,-54+j*5,170-j*10,170-j*10);
                    Box(tab,"Rim",Pink,69,42,-35,132,132);Box(tab,"Face",Bg,66,48,-29,120,120);
                }
                Symbol(tab,new[]{"home","map","spark","bookmark","user"}[i],main||i==0?Lime:Muted,main?77:82,main?0:21,main?62:52);
                Center(tab,"Caption",i==1?"地圖":labels[i],28,i==0?Lime:White,0,main?89:74,216,50,true);
                Box(tab,"Selected",Lime,6,101,135,14,11).gameObject.SetActive(i==0);
            }
            return StorePrefab(r,"TabBar");
        }
        static RectTransform Spawn(RectTransform prefab,Transform parent){
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject,parent);
            return (RectTransform)go.transform;
        }
        static void Header(FunCourtApp a,RectTransform safe){
            var top=a.topBar=Rect("Top Bar",safe);At(top,0,0,1080,149);
            AppBrand.Logo(top,9,2,436);
            var loc=Tap(top,"Location",Hex("39516B"),28,469,31,319,88);
            Box(loc,"Inside",Surface,26,2,2,315,84);Symbol(loc,"pin",White,19,25,38);
            Center(loc,"Area","嶺東周邊",29,White,51,0,207,87,true);Icon(loc,"down",White,259,28,32);
            var camera=Tap(top,"Camera",Card,26,810,29,120,90);
            Center(camera,"Label","AR",37,Cyan,0,0,120,90,true);
            var profile=Tap(top,"Profile",Hex("455977"),48,955,29,90,90);
            Box(profile,"Circle",Card,45,3,3,84,84);Symbol(profile,"user",Lime,20,20,50);
            var search=a.discoveryBar=Rect("Search and Categories",safe);At(search,0,149,1080,205);
            var box=a.searchBox=Input(search,"搜尋地點、活動、標籤",_=>{});
            box.name="Search";At((RectTransform)box.transform,36,4,890,89);
            var panel=box.GetComponent<RoundedPanel>();panel.radius=35;panel.color=SearchPaper;
            box.textComponent.color=ink;box.placeholder.color=slate;((Text)box.placeholder).fontSize=32;box.caretColor=ink;box.characterLimit=42;
            box.textComponent.supportRichText=false;box.textComponent.rectTransform.offsetMax=new Vector2(-90,0);
            box.GetComponentInChildren<LineIcon>().color=ink;
            var clear=Tap(search,"Clear",Color.clear,36,838,4,86,89);Symbol(clear,"close",slate,21,22,44);clear.gameObject.SetActive(false);
            var filter=Tap(search,"Filters",Hex("39516B"),29,948,4,96,89);
            Box(filter,"Inside",Surface,27,2,2,92,85);Symbol(filter,"filter",White,25,21,46);Box(filter,"Active",Pink,12,73,2,22,22).gameObject.SetActive(false);
            var cats=Rect("Categories",search);At(cats,36,116,1008,78);int i=0;
            foreach(string name in FunCourtApp.Categories){
                var chip=Tap(cats,name,i==0?Lime:Hex("37516A"),39,170*i,0,158,75);
                Box(chip,"Inside",i==0?Lime:Surface,36,2,2,154,71);
                Symbol(chip,i==0?"grid":CategoryIcon(name),i==0?Bg:White,21,20,35);
                Center(chip,"Caption",name,27,i==0?Bg:White,62,0,77,75,true);i++;
            }
        }
        [MenuItem("Fun Court/Design/Rebuild editable layout")]
        public static void Rebuild(){
            if(!Application.isBatchMode && !EditorUtility.DisplayDialog("重建版面","這會重新建立 Main 的版面與三個 Prefab。請先備份手動調整。","重建","取消"))return;
            var sc=EditorSceneManager.OpenScene(Path);
            var a=Object.FindFirstObjectByType<FunCourtApp>();
            foreach(var obj in sc.GetRootGameObjects())if(obj.name=="FunCourt Canvas" || obj.name=="Event System")Object.DestroyImmediate(obj);
            if(!Directory.Exists(DirectoryName))AssetDatabase.CreateFolder("Assets/FunCourt","Prefabs");
            UI.Font=Resources.Load<Font>("NotoSansTC");UI.BoldFont=Resources.Load<Font>("NotoSansTCBold");
            var data=JsonUtility.FromJson<PlaceList>(Resources.Load<TextAsset>("places").text).places;
            var list=Recommendation.Filter(data,a.Filter,new System.Collections.Generic.HashSet<string>());
            a.cardPrefab=CardTemplate();
            var banner=Hero();var nav=Nav();
            var g=new GameObject("FunCourt Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=a.mainCanvas=g.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=g.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=0;
            Fill(Panel(g.transform,"Night",Bg,0).rectTransform);
            var safe=Rect("Safe Area",g.transform);Fill(safe);
            Header(a,safe);
            var stack=a.exploreList=Scroll(safe,356,166);stack.name="Results";
            a.home=(RectTransform)stack.parent;a.home.name="Page 探索";
            var layout=stack.GetComponent<VerticalLayoutGroup>();layout.padding.top=15;layout.spacing=21;
            var visit=Tap(stack,"AR Visit",Hex("246470"),32,0,0,1008,173);Height(visit,173);
            Box(visit,"Plate",Surface,30,3,3,1002,167);
            var lens=Box(visit,"Lens",Hex("103743"),28,28,27,119,119);
            Symbol(lens,"camera",Cyan,26,26,67);
            Copy(visit,"Title","AR 到訪",46,Cyan,176,14,494,73,true);
            Copy(visit,"Caption","GPS 150 公尺內  ·  徽章自動出現",29,White,177,88,518,58);
            var open=Box(visit,"Action",Cyan,44,727,41,250,91);
            Center(open,"Caption","開啟 AR",31,Bg,16,0,164,91,true);
            Symbol(open,"arrow",Bg,176,24,43);
            var hero=Spawn(banner,stack);hero.name="Map Banner";
            var row=Item(stack,77);row.name="Result Heading";
            Symbol(row,"spark",Lime,0,10,56);
            Copy(row,"Label","附近的樂子",40,White,73,0,350,76,true);
            Copy(row,"Count",list.Count.ToString("00"),28,Lime,302,6,135,70,true);
            var draw=Tap(row,"Mode",Color.clear,22,732,0,276,77);
            Copy(draw,"Caption","幫我抽一個",28,Lime,60,0,165,76,true);Symbol(draw,"arrow",Lime,235,19,38);
            for(int i=0;i<4;i++){
                var item=Item(stack,404);item.name="Row "+i;
                for(int j=0;j<2;j++){
                    var tile=Spawn(a.cardPrefab,item);At(tile,j*516,0,492,404);
                    var place=list[2*i+j];double d=Geo.DistanceKm(a.Filter.latitude,a.Filter.longitude,place.latitude,place.longitude);
                    FunCourtApp.SetCardContent(tile,place,d<1?Math.Round(d*1000)+" m":d.ToString("0.0")+" km",place.price<0?"費用待確認":place.price==0?"免費入場":"NT$ "+place.price+" 起");
                    foreach(var component in tile.GetComponentsInChildren<Component>(true))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tile.gameObject);
                }
            }
            var more=Tap(stack,"Load More",Card,29,0,0,1008,98);Height(more,98);Center(more,"Caption","再看 8 個地點",31,White,0,0,1008,98,true);
            var none=Item(stack,280);none.name="No Results";
            Center(none,"Caption","找不到符合的地點",36,White,0,20,1008,80,true);
            var reset=Tap(none,"Reset",Lime,45,278,128,452,90);Center(reset,"Text","清除篩選",30,Bg,0,0,452,90,true);none.gameObject.SetActive(false);
            a.navigation=Spawn(nav,safe);
            new GameObject("Event System",typeof(EventSystem),typeof(InputSystemUIInputModule));
            Camera.main.backgroundColor=Bg;
            EditorUtility.SetDirty(a);EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc,Path);AssetDatabase.SaveAssets();
            Debug.Log("LAYOUT_SAVED places="+list.Count);
        }
    }
}

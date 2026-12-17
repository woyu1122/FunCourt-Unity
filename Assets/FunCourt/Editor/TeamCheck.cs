using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.ARSubsystems;

namespace FunCourt.Editor
{
    public static class TeamCheck
    {
        static void Require(bool valid, string message)
        {
            if (!valid) throw new Exception("Fun Court: " + message);
        }

        static double Luminance(Color value)
        {
            double Channel(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c+0.055)/1.055,2.4);
            return .2126*Channel(value.r)+.7152*Channel(value.g)+.0722*Channel(value.b);
        }
        static double Ratio(Color text,Color background)
        {
            double a=Luminance(text),b=Luminance(background);
            return (Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);
        }
        [MenuItem("Fun Court/Validate text contrast")]
        public static void Contrast()
        {
            int cases=0;double lowest=21;
            void Pair(string role,Color text,Color background)
            {
                double ratio=Ratio(text,background);
                Require(ratio>=4.5,role+" 對比度低於 4.5");
                cases++;lowest=Math.Min(lowest,ratio);
                Debug.Log($"CONTRAST {role} #{ColorUtility.ToHtmlStringRGB(text)} #{ColorUtility.ToHtmlStringRGB(background)} {ratio:F2}");
            }
            Pair("distance",UI.DistanceText,UI.Surface);Pair("fee",UI.FeeText,UI.Surface);
            Pair("tags",UI.Muted,UI.Surface);Pair("record",UI.Bg,UI.Attention);
            Pair("delete",UI.FeeText,UI.Card);Pair("camera_unavailable",UI.White,UI.OnPaper);
            Pair("search_hint",UI.OnPaper,UI.SearchPaper);Pair("card_fee",UI.OnPaper,UI.Paper);
            Pair("card_title",UI.TitleInk,UI.Paper);Pair("caption",UI.Muted,UI.Card);
            Pair("primary",UI.Bg,UI.Lime);Pair("secondary",UI.White,UI.Card);
            Pair("main_text",UI.White,UI.Bg);Pair("map_label",UI.White,UI.Surface);
            Pair("map_link",UI.Lime,UI.Card);Pair("notice",UI.White,UI.Line);
            Pair("ar_button",UI.Bg,UI.Cyan);Pair("ar_title",UI.Cyan,UI.Surface);
            Pair("details",UI.Muted,UI.Bg);Pair("search",UI.TitleInk,UI.SearchPaper);
            Pair("attribution",UI.Bg,UI.SearchPaper);Pair("location",UI.White,UI.Hex("071728"));
            foreach(var category in FunCourtApp.Categories)
                Pair("chip_"+category,UI.TitleInk,Color.Lerp(UI.CategoryColor(category),Color.white,.74f));
            Debug.Log($"CONTRAST_PASS pairs={cases} minimum={lowest:F2}");
        }
        public static void RebuildAndExport(){
            SceneLayout.Rebuild();
            ValidateAndExport();
        }
        [MenuItem("Fun Court/Validate assembled project")]
        public static void Validate()
        {
            const string path = "Assets/FunCourt/Scenes/Main.unity";
            Contrast();
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Require(roots.SelectMany(g => g.GetComponentsInChildren<FunCourtApp>(true)).Count()==1,"主程式元件數異常");
                Require(roots.Any(g=>g.GetComponentInChildren<Camera>(true)!=null),"主場景相機遺失");
                foreach (var g in roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g.gameObject)==0,"場景有遺失程式");
                var app=roots.SelectMany(g=>g.GetComponentsInChildren<FunCourtApp>(true)).Single();
                Require(app.mainCanvas && app.home && app.exploreList && app.cardPrefab && app.navigation && app.discoveryBar && app.topBar && app.searchBox,"首頁引用不完整");
                Require(app.exploreList.Find("AR Visit")?.GetComponent<UnityEngine.UI.Button>() != null, "首頁缺少 AR 到訪入口");
                Require(app.navigation.Find("裁決")!=null && app.exploreList.Find("Map Banner")!=null,"首頁 Prefab 遺失");
                Require(app.searchBox.placeholder.color==UI.OnPaper && app.searchBox.targetGraphic.color==UI.SearchPaper,"搜尋顏色不同步");
                var price=app.cardPrefab.Find("Price").GetComponent<UnityEngine.UI.Text>();
                Require(price.color==UI.OnPaper && price.fontSize>=26,"費用樣式不同步");
                var badge=app.cardPrefab.Find("Frame/Distance");
                Require(badge.GetComponent<RoundedPanel>().color==UI.Surface && badge.Find("Value").GetComponent<UnityEngine.UI.Text>().color==UI.DistanceText,"距離樣式不同步");
                var list = JsonUtility.FromJson<PlaceList>(Resources.Load<TextAsset>("places").text).places;
                Require(list.Length==67 && list.Select(p=>p.id).Distinct().Count()==67,"67 筆地點或 ID 不完整");
                foreach(var p in list)
                    Require(Resources.Load<Texture2D>(p.photoResource)!=null,"缺地點照片 " + p.id);
                foreach(string key in new[]{"BrandLogo","AppIcon","CityHero","VisitTarget"})
                    Require(Resources.Load<Texture2D>(key)!=null,"缺圖檔 "+key);
                Require(Resources.Load<Font>("NotoSansTC") && Resources.Load<Font>("NotoSansTCBold"),"字型遺失");
                var lib=Resources.Load<XRReferenceImageLibrary>("VisitLibrary");
                Require(lib!=null && lib.count==1 && lib[0].name=="FunCourtVisit","圖卡庫異常");
                Require(Resources.Load<Material>("BadgeMaterial")!=null,"徽章材質遺失");
                Require(AssetImporter.GetAtPath("Assets/Plugins/Android/funcourt-media.aar")!=null,"Android 拍攝外掛遺失");
                var f=new Filters {latitude=24.13722,longitude=120.60694,radiusKm=1};
                var blocked=new HashSet<string>();
                Require(Recommendation.Filter(list,f,blocked).Count==3,"嶺東 1 km 應有 3 筆");
                f.radiusKm=3;
                Require(Recommendation.Filter(list,f,blocked).Count==7,"嶺東 3 km 應有 7 筆");
                f.category="文藝";
                Require(Recommendation.Filter(list,f,blocked).Count==4,"文藝應有 4 筆");
                blocked.Add("taichung-574");
                var pool=Recommendation.Filter(list,f,blocked);
                Require(pool.Count==3 && !pool.Any(x=>x.name=="彩虹村"),"排除彩虹村後應剩 3 筆");
                f.includeUnknownPrice=false;
                Require(Recommendation.Random(list,f,blocked,new System.Random(1))==null,"費用全未知時不得抽出地點");
                Require(NearbyVisit.ValidFix(24,120,5,0) && !NearbyVisit.ValidFix(24,120,51,0) &&
                        !NearbyVisit.ValidFix(24,120,10,31) && !NearbyVisit.ValidFix(double.NaN,120,10,0),"GPS 精度與有效期");
                Require(NearbyVisit.InRange(150) && !NearbyVisit.InRange(150.001) && !NearbyVisit.InRange(double.NaN),"GPS 範圍邊界");
                foreach(var spot in list)
                {
                    var none=new System.Collections.Generic.HashSet<string>();
                    var match=NearbyVisit.Nearest(list,none,spot.latitude,spot.longitude,spot.id,out double exact);
                    Require(match==spot && exact==0,"GPS 座標對應 "+spot.id);
                    none.Add(spot.id);
                    Require(NearbyVisit.Nearest(list,none,spot.latitude,spot.longitude,null,out _)!=spot,"GPS 已排除地點");
                    Require(NearbyVisit.Nearest(list,none,spot.latitude,spot.longitude,spot.id,out _)==null,"已排除的指定地點");
                }
                Debug.Log("FUNCOURT_GPS_PASS places=67 radius=150 blocked=67 stale=31 accuracy=51");
                Debug.Log("FUNCOURT_VALIDATE_PASS Main=1 missingScripts=0 places=67 photos=67 markers=1 radius1=3 radius3=7 art=4 afterExclude=3 knownPrices=0");
            }
            finally {if(opened) EditorSceneManager.CloseScene(scene,true);}
        }

        public static void ValidateAndExport()
        {
            Validate();
            TeamExport.ExportAll();
        }
    }
}

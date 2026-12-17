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

        [MenuItem("Fun Court/Validate assembled project")]
        public static void Validate()
        {
            const string path = "Assets/FunCourt/Scenes/Main.unity";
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
                Require(app.navigation.Find("裁決")!=null && app.exploreList.Find("Map Banner")!=null,"首頁 Prefab 遺失");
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

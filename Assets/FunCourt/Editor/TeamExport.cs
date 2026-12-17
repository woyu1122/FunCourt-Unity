using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FunCourt.Editor
{
    // Explicit module boundaries keep code and shared dependencies from being duplicated.
    public static class TeamExport
    {
        const string Root = "Assets/FunCourt/";
        static readonly string[] Titles = { "Core", "BrandUI", "MapPlaces", "Media", "ARVisit", "Main" };
        static readonly string[][] Groups = {
            new[]{ "Scripts/Core.cs", "Resources/places.json" },
            new[]{ "Scripts/UiKit.cs", "Scripts/LineIcon.cs", "Scripts/RoundedPanel.cs", "Scripts/HorizontalFade.cs", "Scripts/CityGrid.cs", "Scripts/AppBrand.cs", "Resources/BrandLogo.png", "Resources/AppIcon.png",
                "Resources/CityHero.png", "Resources/NotoSansTC.ttf", "Resources/NotoSansTCBold.ttf",
                "Resources/FONT-LICENSE.txt", "Editor/BrandSetup.cs" },
            new[]{ "Scripts/LocationController.cs", "Scripts/RoadMap.cs", "Scripts/PlacePhoto.cs", "Resources/PlacePhotos/" },
            new[]{ "Scripts/CommunityClient.cs", "Scripts/MediaCapture.cs", "Scripts/MediaRules.cs", "Scripts/DraftStorage.cs",
                "Resources/CloudConfig.json", "Assets/Plugins/Android/funcourt-media.aar", "Editor/AndroidManifestPostprocessor.cs" },
            new[]{ "Scripts/ArNearby.cs", "Scripts/ArPreview.cs", "Scripts/VisitModel.cs", "Resources/VisitMetal.shader", "Scripts/ArVisitController.cs", "Resources/BadgeMaterial.mat", "Resources/VisitLibrary.asset",
                "Resources/VisitTarget.png", "Settings/XR.asset", "Assets/XR/" },
            new[]{ "Scenes/Main.unity", "Prefabs/", "Scripts/ExploreView.cs", "Editor/SceneLayout.cs", "Editor/PreviewRun.cs", "Scripts/FunCourtApp.cs", "Scripts/FunCourtSocial.cs", "Editor/BuildTools.cs",
                "Editor/TeamExport.cs", "Editor/TeamCheck.cs", "Editor/ProjectStart.cs", "Editor/PreviewTools.cs", "Editor/LaunchPreviewCapture.cs",
                "Assets/Settings/", "Assets/InputSystem_Actions.inputactions" }
        };

        static readonly string[] Labels = { "地點篩選與抽選", "品牌美術與介面", "GPS地圖與照片", "拍攝與地點動態", "AR圖卡與徽章", "主場景整合" };
        static string Stem(int i) => $"{i + 1:00}_樂子裁決所_{Labels[i]}";
        static string[] Paths(int i)
        {
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string name in Groups[i])
            {
                string path = name.StartsWith("Assets/") ? name : Root + name;
                if (path.EndsWith("/"))
                {
                    foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                        if (!file.EndsWith(".meta") && !Path.GetFileName(file).StartsWith("."))
                            paths.Add(file.Replace('\\', '/'));
                }
                else paths.Add(path);
            }
            foreach (var path in paths)
                if (!File.Exists(path) || string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)))
                    throw new InvalidOperationException("Unity 尚未匯入 " + path);
            return paths.ToArray();
        }

        static void ExportModule(int i, string path)
        {
            if (i == 3)
            {
                string json = File.ReadAllText(Root + "Resources/CloudConfig.json");
                if (json.Contains("https://") || json.Contains("http://"))
                    throw new InvalidOperationException("請先移除私人雲端連結再匯出。");
            }
            var files = Paths(i);
            AssetDatabase.ExportPackage(files, path, ExportPackageOptions.Default);
            Debug.Log($"FUNCOURT_EXPORT {Stem(i)} assets={files.Length}");
        }

        static void SaveOne(int i)
        {
            string path = EditorUtility.SaveFilePanel("匯出小組模組", "", Stem(i), "unitypackage");
            if (string.IsNullOrEmpty(path)) return;
            AssetDatabase.SaveAssets();
            ExportModule(i, path);
        }

        [MenuItem("Fun Court/Export/01 Core - 地點與抽選")] static void Module1() => SaveOne(0);
        [MenuItem("Fun Court/Export/02 Brand UI - 美術與介面")] static void Module2() => SaveOne(1);
        [MenuItem("Fun Court/Export/03 Map - 定位與照片")] static void Module3() => SaveOne(2);
        [MenuItem("Fun Court/Export/04 Media - 拍攝與動態")] static void Module4() => SaveOne(3);
        [MenuItem("Fun Court/Export/05 AR - 圖卡與徽章")] static void Module5() => SaveOne(4);
        [MenuItem("Fun Court/Export/06 Main - 主場景整合")] static void Module6() => SaveOne(5);

        public static void ExportAll()
        {
            string target = Environment.GetEnvironmentVariable("FUNCOURT_EXPORT_DIR");
            if (string.IsNullOrWhiteSpace(target)) target = Path.GetFullPath("Exports");
            Directory.CreateDirectory(target);
            AssetDatabase.SaveAssets();
            var used = new HashSet<string>(StringComparer.Ordinal);
            for (int i=0; i<Groups.Length; ++i)
            {
                foreach (var path in Paths(i))
                    if (!used.Add(path)) throw new Exception("重複素材 " + path);
                ExportModule(i, Path.Combine(target, Stem(i) + ".unitypackage"));
            }
            Debug.Log($"FUNCOURT_EXPORT_COMPLETE files={used.Count}");
        }
    }
}

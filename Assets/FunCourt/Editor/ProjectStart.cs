using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FunCourt.Editor
{
    // A clean clone opens in Unity's unsaved template scene. Only redirect
    // Play for that template. Unity restores the edit scene when Play ends.
    [InitializeOnLoad]
    static class ProjectStart
    {
        const string MainPath = "Assets/FunCourt/Scenes/Main.unity";
        const string Owned = "FunCourt.TemplatePlay";
        static double nextCheck;

        static ProjectStart()
        {
            if (Application.isBatchMode) return;
            EditorApplication.update += Refresh;
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.hierarchyChanged += Changed;
        }

        static bool IsTemplate()
        {
            var s = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || !s.IsValid() || !s.isLoaded ||
                s.path.Length != 0 || s.isDirty || s.rootCount > 3 ||
                PrefabStageUtility.GetCurrentPrefabStage() != null) return false;
            foreach (var obj in s.GetRootGameObjects())
            {
                if (obj.name != "Main Camera" && obj.name != "Directional Light" &&
                    obj.name != "Global Volume") return false;
            }
            return true;
        }

        static void Changed() { nextCheck = 0; }

        static void Refresh()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + .35;
            var scene = EditorSceneManager.playModeStartScene;
            if (SessionState.GetBool(Owned, false))
            {
                if (AssetDatabase.GetAssetPath(scene) == MainPath)
                {
                    if (IsTemplate()) return;
                    EditorSceneManager.playModeStartScene = null;
                }
                SessionState.EraseBool(Owned);
            }
            if (scene != null || !IsTemplate()) return;
            var main = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainPath);
            if (main == null) return;
            EditorSceneManager.playModeStartScene = main;
            SessionState.SetBool(Owned, true);
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode) { Changed(); return; }
            if (state != PlayModeStateChange.EnteredPlayMode ||
                SceneManager.GetActiveScene().path != MainPath) return;
            // Keep the selected phone in Device Simulator and any existing portrait size.
            var view = EditorWindow.focusedWindow;
            if (view != null && view.GetType().Name == "GameView" && Screen.width >= Screen.height)
                SetPortrait();
        }

        static void SetPortrait()
        {
            try { PreviewTools.Phone(); }
            catch (Exception) { Debug.LogWarning("請在 Game 視窗選擇直式比例，例如 9:16。"); }
        }

        [MenuItem("Fun Court/開啟主場景並播放", false, 1)]
        static void PlayMain()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != MainPath || SceneManager.sceneCount != 1)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(MainPath);
            }
            Changed();
            Refresh();
            SetPortrait();
            EditorApplication.EnterPlaymode();
        }
    }
}

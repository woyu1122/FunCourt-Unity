using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.ARFoundation;
namespace FunCourt.Editor {
    public static class BuildTools {
        
        public static void Prepare(){
            Directory.CreateDirectory("Assets/FunCourt/Settings");Directory.CreateDirectory("Assets/FunCourt/Scenes");Directory.CreateDirectory("Builds");
            PlayerSettings.companyName="FunCourtStudio";PlayerSettings.productName="樂子裁決所";PlayerSettings.bundleVersion="0.3.1";PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"tw.funcourt.explore");PlayerSettings.Android.bundleVersionCode=5;PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;PlayerSettings.allowedAutorotateToLandscapeLeft=false;PlayerSettings.allowedAutorotateToLandscapeRight=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;PlayerSettings.Android.startInFullscreen=false;PlayerSettings.Android.renderOutsideSafeArea=true;PlayerSettings.runInBackground=true;PlayerSettings.colorSpace=ColorSpace.Linear;PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android,ManagedStrippingLevel.Low);
            var ps=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);ps.FindProperty("activeInputHandler").intValue=1;ps.ApplyModifiedPropertiesWithoutUndo();
            var xr=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/FunCourt/Settings/XR.asset");if(xr==null){xr=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();AssetDatabase.CreateAsset(xr,"Assets/FunCourt/Settings/XR.asset");}EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,xr,true);if(!xr.HasSettingsForBuildTarget(BuildTargetGroup.Android))xr.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);if(!xr.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))xr.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);var general=xr.SettingsForBuildTarget(BuildTargetGroup.Android);general.InitManagerOnStart=false;general.Manager.automaticLoading=false;general.Manager.automaticRunning=false;XRPackageMetadataStore.AssignLoader(general.Manager,"UnityEngine.XR.ARCore.ARCoreLoader",BuildTargetGroup.Android);EditorUtility.SetDirty(xr);EditorUtility.SetDirty(general);EditorUtility.SetDirty(general.Manager);
            var ar=ARCoreSettings.GetOrCreateSettings();if(!AssetDatabase.Contains(ar))AssetDatabase.CreateAsset(ar,"Assets/FunCourt/Settings/ARCore.asset");ar.requirement=ARCoreSettings.Requirement.Optional;ar.depth=ARCoreSettings.Requirement.Optional;ARCoreSettings.currentSettings=ar;
            foreach(string guid in AssetDatabase.FindAssets("t:UniversalRendererData",new[]{"Assets"})){var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));if(!data.rendererFeatures.Exists(f=>f is ARBackgroundRendererFeature)){var feature=ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();feature.name="AR Camera Background";data.rendererFeatures.Add(feature);AssetDatabase.AddObjectToAsset(feature,data);EditorUtility.SetDirty(data);}}
            foreach(string path in new[]{"Assets/FunCourt/Resources/CityHero.png","Assets/FunCourt/Resources/VisitTarget.png"}){var t=AssetImporter.GetAtPath(path) as TextureImporter;if(t==null)continue;t.maxTextureSize=2048;t.mipmapEnabled=false;t.textureCompression=TextureImporterCompression.CompressedHQ;t.SaveAndReimport();}
            var lib=AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>("Assets/FunCourt/Resources/VisitLibrary.asset");if(lib==null){lib=ScriptableObject.CreateInstance<XRReferenceImageLibrary>();AssetDatabase.CreateAsset(lib,"Assets/FunCourt/Resources/VisitLibrary.asset");lib.Add();lib.SetName(0,"FunCourtVisit");lib.SetTexture(0,AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FunCourt/Resources/VisitTarget.png"),false);lib.SetSpecifySize(0,true);lib.SetSize(0,new Vector2(.18f,.225f));EditorUtility.SetDirty(lib);}
            if(!File.Exists("Assets/FunCourt/Resources/BadgeMaterial.mat")){var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(mat,"Assets/FunCourt/Resources/BadgeMaterial.mat");}
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var camera=new GameObject("App Camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=UI.Bg;camera.tag="MainCamera";new GameObject("Fun Court App").AddComponent<FunCourtApp>();EditorSceneManager.SaveScene(scene,"Assets/FunCourt/Scenes/Main.unity");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/FunCourt/Scenes/Main.unity",true)};AssetDatabase.SaveAssets();SceneLayout.Rebuild();Debug.Log("FUNCOURT_PREPARED");
        }
        public static void ExportPublic(){
            TeamCheck.ValidateAndExport();
        }
        [MenuItem("Fun Court/Build Android APK")]
        public static void BuildAndroid(){Directory.CreateDirectory("Builds");PlayerSettings.bundleVersion="0.3.1";PlayerSettings.Android.bundleVersionCode=5;AssetDatabase.SaveAssets();EditorUserBuildSettings.buildAppBundle=false;var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/FunCourt/Scenes/Main.unity"},locationPathName="Builds/FunCourt-0.3.1.apk",target=BuildTarget.Android,options=BuildOptions.None});File.WriteAllText("Builds/build-result.txt",r.summary.result+"\nBytes: "+r.summary.totalSize+"\nErrors: "+r.summary.totalErrors+"\nWarnings: "+r.summary.totalWarnings);if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Android build failed: "+r.summary.result);}
    }
}

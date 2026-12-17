using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif
namespace FunCourt {
    public class ArVisitController:MonoBehaviour {
        public bool IsActive=>active;
        Button photoButton,recordButton;ARCameraManager cameraManager;Place target;MediaCapture capture;Action<MediaDraft> captured;Canvas appCanvas;Action returned;GameObject root,overlay;Text status;ARTrackedImageManager images;Transform badge;bool active,demonstration;InputAction position,rotation;
        public void Begin(Canvas app,Action done,bool demo,Place place,MediaCapture media,Action<MediaDraft> onCaptured){if(active)return;target=place;capture=media;captured=onCaptured;capture.Ready+=OnCaptured;capture.Notice+=OnNotice;active=true;demonstration=demo;appCanvas=app;returned=done;StartCoroutine(StartAR());}
        void OnCaptured(MediaDraft d){var callback=captured;End();callback?.Invoke(d);}
        void OnNotice(string s){if(status!=null)status.text=s;}
        IEnumerator StartAR(){
            appCanvas.enabled=false;MakeOverlay();status.text="正在準備相機與 AR…";
#if UNITY_EDITOR
            status.text="請在支援 ARCore 的 Android 手機測試圖卡辨識。\nUnity 編輯器未啟用模擬辨識。";yield break;
#else
#if UNITY_ANDROID
            if(!Permission.HasUserAuthorizedPermission(Permission.Camera)){Permission.RequestUserPermission(Permission.Camera);float t=Time.realtimeSinceStartup;while(!Permission.HasUserAuthorizedPermission(Permission.Camera)&&Time.realtimeSinceStartup-t<20)yield return null;if(!Permission.HasUserAuthorizedPermission(Permission.Camera)){status.text="尚未允許相機權限。\n可返回探索，或至手機設定開啟權限後重試。";yield break;}}
#endif
            var manager=XRGeneralSettings.Instance?.Manager;if(manager==null){status.text="AR 設定未就緒，請返回探索。";yield break;}
            if(manager.activeLoader==null)yield return manager.InitializeLoader();
            if(manager.activeLoader==null){status.text="這支手機目前無法啟動 ARCore。\n一般探索、收藏與個人排除仍可使用。";yield break;}
            manager.StartSubsystems();yield return ARSession.CheckAvailability();
            if(ARSession.state==ARSessionState.NeedsInstall){status.text="請依畫面安裝 Google Play Services for AR。";yield return ARSession.Install();}
            if(ARSession.state!=ARSessionState.Ready&&ARSession.state!=ARSessionState.SessionTracking&&ARSession.state!=ARSessionState.SessionInitializing){status.text="裝置不支援 AR，或 AR 服務尚未就緒。\n請返回探索。";yield break;}
            root=new GameObject("AR Visit");root.SetActive(false);var session=new GameObject("AR Session");session.transform.SetParent(root.transform,false);session.AddComponent<ARSession>();
            var originObject=new GameObject("XR Origin");originObject.transform.SetParent(root.transform,false);var origin=originObject.AddComponent<XROrigin>();
            var offset=new GameObject("Camera Offset");offset.transform.SetParent(originObject.transform,false);origin.CameraFloorOffsetObject=offset;
            var cameraObject=new GameObject("AR Camera");cameraObject.transform.SetParent(offset.transform,false);cameraObject.tag="MainCamera";var cam=cameraObject.AddComponent<Camera>();cam.nearClipPlane=.01f;cam.farClipPlane=30;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=UI.Bg;cam.depth=10;origin.Camera=cam;
            cameraManager=cameraObject.AddComponent<ARCameraManager>();cameraManager.frameReceived+=OnCameraFrame;cameraObject.AddComponent<ARCameraBackground>();
            var pose=cameraObject.AddComponent<TrackedPoseDriver>();position=new InputAction("AR Position",binding:"<XRHMD>/centerEyePosition");rotation=new InputAction("AR Rotation",binding:"<XRHMD>/centerEyeRotation");pose.positionInput=new InputActionProperty(position);pose.rotationInput=new InputActionProperty(rotation);position.Enable();rotation.Enable();
            images=originObject.AddComponent<ARTrackedImageManager>();images.referenceLibrary=Resources.Load<XRReferenceImageLibrary>("VisitLibrary");images.requestedMaxNumberOfMovingImages=1;root.SetActive(true);
            status.text="緩慢移動手機，對準隨附的樂子裁決所海報。\n圖卡建議列印寬 18 公分，保持光線充足。";
#endif
        }
        void MakeOverlay(){overlay=new GameObject("AR Overlay",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var c=overlay.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=20;var s=overlay.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1080,1920);s.matchWidthOrHeight=0;
            var safe=UI.Rect("Safe Area",overlay.transform);var a=Screen.safeArea;safe.anchorMin=new Vector2(a.x/Screen.width,a.y/Screen.height);safe.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;
            var header=UI.Panel(safe,"Header",UI.Surface,32);UI.At(header.rectTransform,30,20,1020,160);AppBrand.Logo(header.transform,150,0,300);UI.At(UI.Label(header.transform,target.name,32,UI.Lime,TextAnchor.MiddleCenter,true).rectTransform,470,20,520,70);UI.At(UI.Label(header.transform,demonstration?"AR 拍攝 · 未驗證實際到訪":"GPS 已確認附近，請掃描圖卡",25,UI.Muted,TextAnchor.MiddleCenter).rectTransform,150,95,820,45);var back=UI.Button(header.transform,"",UI.Card,UI.White,End);UI.At((RectTransform)back.transform,20,35,90,90);UI.Icon(back.transform,"back",UI.White,22,22,46);
            var guide=UI.Rect("Viewfinder",safe);guide.anchorMin=guide.anchorMax=new Vector2(.5f,.53f);guide.pivot=new Vector2(.5f,.5f);guide.sizeDelta=new Vector2(780,780);
            for(int k=0;k<4;k++){
                float x=k%2==0?0:780,y=k<2?0:780;
                UI.At(UI.Panel(guide,"Corner",UI.Lime,4).rectTransform,x==0?0:x-85,y==0?0:y-8,85,8);
                UI.At(UI.Panel(guide,"Corner",UI.Lime,4).rectTransform,x==0?0:x-8,y==0?0:y-85,8,85);
            }
            var info=UI.Panel(safe,"AR Status",UI.Surface,24);info.rectTransform.anchorMin=new Vector2(0,0);info.rectTransform.anchorMax=new Vector2(1,0);info.rectTransform.pivot=new Vector2(.5f,0);info.rectTransform.anchoredPosition=new Vector2(0,190);info.rectTransform.sizeDelta=new Vector2(-60,190);status=UI.Label(info.transform,"",30,UI.White,TextAnchor.MiddleCenter);UI.Fill(status.rectTransform,30,20,30,20);
            var bar=UI.Panel(safe,"Capture Controls",UI.Surface,30);bar.rectTransform.anchorMin=new Vector2(0,0);bar.rectTransform.anchorMax=new Vector2(1,0);bar.rectTransform.pivot=new Vector2(.5f,0);bar.rectTransform.anchoredPosition=new Vector2(0,30);bar.rectTransform.sizeDelta=new Vector2(-60,140);
            var photo=UI.Button(bar.transform,"拍照",UI.Lime,UI.Bg,()=>capture.TakePhoto(c),32);UI.At((RectTransform)photo.transform,20,22,270,96);photoButton=photo;CaptureStyle(photo,false,UI.Lime);
            var record=UI.Button(bar.transform,"錄影／停止",UI.Attention,UI.Bg,()=>capture.ToggleRecording(),30);UI.At((RectTransform)record.transform,310,22,380,96);recordButton=record;CaptureStyle(record,false,UI.Attention);
            var pick=UI.Button(bar.transform,"相簿",UI.Card,UI.White,()=>capture.Pick(),32);UI.At((RectTransform)pick.transform,710,22,270,96);
        }
        static void CaptureStyle(Button button,bool enabled,Color accent){
            if(button==null)return;
            var block=button.colors;block.disabledColor=Color.white;button.colors=block;
            button.interactable=enabled;
            button.targetGraphic.color=enabled?accent:UI.OnPaper;
            var label=button.GetComponentInChildren<Text>();label.color=enabled?UI.Bg:UI.White;
            label.font=UI.BoldFont;
        }
        void OnCameraFrame(ARCameraFrameEventArgs args){
            if(photoButton!=null && photoButton.interactable==capture.Busy)CaptureStyle(photoButton,!capture.Busy,UI.Lime);
            bool canRecord=!capture.Busy||capture.Recording;
            if(recordButton!=null&&recordButton.interactable!=canRecord)CaptureStyle(recordButton,canRecord,UI.Attention);
        }
        bool IsNearTarget(){var location=GetComponent<LocationController>();return location!=null&&location.IsNear(target.latitude,target.longitude);}
        void Update(){if(!active)return;if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame){End();return;}if(capture.Recording){status.text="● 錄影中 · 最長 20 秒 · 無聲\n再次按錄影／停止即可完成";}if(images==null)return;ARTrackedImage visible=null;foreach(var image in images.trackables)if(image.trackingState==TrackingState.Tracking){visible=image;break;}if(visible!=null){if(badge==null)badge=MakeBadge();if(badge.parent!=visible.transform)badge.SetParent(visible.transform,false);badge.localPosition=Vector3.zero;badge.localRotation=Quaternion.Euler(0,Time.time*35,0);badge.gameObject.SetActive(true);if(!capture.Recording)status.text=(demonstration||!IsNearTarget())?"辨識成功！樂子徽章已出現。\n展示模式 · 不記錄實際到訪":"到訪互動完成！樂子徽章已出現。\n"+target.name;}else if(badge!=null){badge.gameObject.SetActive(false);if(!capture.Recording)status.text="暫時失去圖卡，請重新對準海報。";}}
        Transform MakeBadge(){var b=new GameObject("Fun Court 3D Badge").transform;Part(b,PrimitiveType.Cylinder,new Vector3(0,.006f,0),new Vector3(.14f,.005f,.14f),UI.Cyan);Part(b,PrimitiveType.Sphere,new Vector3(0,.075f,0),new Vector3(.09f,.09f,.04f),UI.Lime);Part(b,PrimitiveType.Sphere,new Vector3(0,.078f,-.022f),new Vector3(.035f,.035f,.012f),UI.Bg);var tip=Part(b,PrimitiveType.Cube,new Vector3(0,.035f,0),new Vector3(.045f,.045f,.025f),UI.Lime);tip.localRotation=Quaternion.Euler(0,0,45);for(int i=0;i<3;i++)Part(b,PrimitiveType.Sphere,new Vector3((i-1)*.03f,.14f+(i==1?.012f:0),0),new Vector3(.017f,.017f,.017f),UI.Pink);Part(b,PrimitiveType.Cube,new Vector3(0,.124f,0),new Vector3(.075f,.015f,.015f),UI.Pink);return b;}
        Transform Part(Transform p,PrimitiveType kind,Vector3 position,Vector3 scale,Color color){var g=GameObject.CreatePrimitive(kind);Destroy(g.GetComponent<Collider>());g.transform.SetParent(p,false);g.transform.localPosition=position;g.transform.localScale=scale;var renderer=g.GetComponent<Renderer>();renderer.sharedMaterial=Resources.Load<Material>("BadgeMaterial");var props=new MaterialPropertyBlock();props.SetColor("_BaseColor",color);renderer.SetPropertyBlock(props);return g.transform;}
        public void End(){if(!active)return;capture.StopRecording();if(cameraManager!=null)cameraManager.frameReceived-=OnCameraFrame;capture.Ready-=OnCaptured;capture.Notice-=OnNotice;active=false;StopAllCoroutines();if(root!=null)root.SetActive(false);if(root!=null)Destroy(root);if(badge!=null)Destroy(badge.gameObject);if(overlay!=null)Destroy(overlay);position?.Dispose();rotation?.Dispose();position=null;rotation=null;var manager=XRGeneralSettings.Instance?.Manager;if(manager!=null&&manager.activeLoader!=null){manager.StopSubsystems();manager.DeinitializeLoader();}images=null;if(appCanvas!=null){appCanvas.enabled=true;returned?.Invoke();}}
        void OnDisable(){if(active)End();}
    }
}

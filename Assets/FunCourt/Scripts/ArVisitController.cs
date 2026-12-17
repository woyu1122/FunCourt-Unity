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
    public partial class ArVisitController:MonoBehaviour {
        public bool IsActive=>active;
        Button photoButton,recordButton;ARCameraManager cameraManager;Place target;MediaCapture capture;Action<MediaDraft> captured;Canvas appCanvas;Action returned;GameObject root,overlay;Text status;Transform badge;VisitModel model;bool active,demonstration;InputAction position,rotation;
        // Preserve the six-parameter entry point used by earlier scene packages.
        public void Begin(Canvas app,Action done,bool demo,Place place,MediaCapture media,
                          Action<MediaDraft> onCaptured,bool nearby=false,string profile=null,
                          Place[] places=null,System.Collections.Generic.ISet<string> excluded=null)
        {
            if(active || place==null || (excluded!=null && excluded.Contains(place.id)))return;
            automatic=nearby && places!=null && excluded!=null && !string.IsNullOrEmpty(profile);
            owner=profile;
            visitPlaces=places??new[]{place};
            hidden=excluded??new System.Collections.Generic.HashSet<string>();
            target=place;capture=media;captured=onCaptured;
            capture.Ready+=OnCaptured;capture.Notice+=OnNotice;
            active=true;demonstration=demo;appCanvas=app;returned=done;
            StartCoroutine(StartAR());
        }
#if !UNITY_EDITOR
        ARTrackedImageManager images;
#endif
        void OnCaptured(MediaDraft d){var callback=captured;End();callback?.Invoke(d);}
        void OnNotice(string s){if(status!=null)status.text=s;}
        IEnumerator StartAR(){
            appCanvas.enabled=false;MakeOverlay();status.text="正在準備相機與 AR…";
#if UNITY_EDITOR
            if(demonstration)StartPreview();
            else
            {
                GpsScene();simulatedMetres=goal=224;gpsOpen=true;GpsFrame();
            }
            yield break;
#else
#if UNITY_ANDROID
            if(!Permission.HasUserAuthorizedPermission(Permission.Camera)){Permission.RequestUserPermission(Permission.Camera);float t=Time.realtimeSinceStartup;while(!Permission.HasUserAuthorizedPermission(Permission.Camera)&&Time.realtimeSinceStartup-t<20)yield return null;if(!Permission.HasUserAuthorizedPermission(Permission.Camera)){status.text="尚未允許相機權限。\n可返回探索，或至手機設定開啟權限後重試。";yield break;}}
#endif
            if(!demonstration)
            {
                GpsScene();
                yield return OpenGps();
                yield break;
            }
            var manager=XRGeneralSettings.Instance?.Manager;if(manager==null){status.text="AR 設定未就緒，請返回探索。";yield break;}
            if(manager.activeLoader==null)yield return manager.InitializeLoader();
            if(manager.activeLoader==null){status.text="這支手機目前無法啟動 ARCore。\n一般探索、收藏與個人排除仍可使用。";yield break;}
            manager.StartSubsystems();yield return ARSession.CheckAvailability();
            if(ARSession.state==ARSessionState.NeedsInstall){status.text="請依畫面安裝 Google Play Services for AR。";yield return ARSession.Install();}
            if(ARSession.state!=ARSessionState.Ready&&ARSession.state!=ARSessionState.SessionTracking&&ARSession.state!=ARSessionState.SessionInitializing){status.text="裝置不支援 AR，或 AR 服務尚未就緒。\n請返回探索。";yield break;}
            root=new GameObject("AR Visit");root.SetActive(false);var session=new GameObject("AR Session");session.transform.SetParent(root.transform,false);session.AddComponent<ARSession>();session.AddComponent<ARInputManager>();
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
            var safe=UI.Rect("Safe Area",overlay.transform);var a=Screen.safeArea;if(a.width<1||a.height<1)a=new Rect(0,0,Screen.width,Screen.height);s.referenceResolution=new Vector2(1080f*Screen.width/Mathf.Max(1,a.width),1920f);safe.anchorMin=new Vector2(a.x/Screen.width,a.y/Screen.height);safe.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;
#if UNITY_EDITOR
            string mode=demonstration?"Unity 模擬預覽  ·  未使用相機或 GPS":"Unity 模擬路線  ·  未使用實際定位";
#else
            string mode=demonstration?"圖卡辨識  ·  未驗證實際到訪":"GPS 到訪  ·  感應半徑 150 公尺";
#endif
            var header=UI.Panel(safe,"Header",UI.Surface,32);UI.At(header.rectTransform,30,20,1020,160);AppBrand.Logo(header.transform,150,0,300);placeLabel=UI.Label(header.transform,automatic?"附近 AR 到訪":target.name,32,UI.Lime,TextAnchor.MiddleCenter,true);
            placeLabel.resizeTextForBestFit=true;placeLabel.resizeTextMinSize=20;placeLabel.resizeTextMaxSize=32;
            UI.At(placeLabel.rectTransform,470,20,520,70);UI.At(UI.Label(header.transform,mode,25,UI.Muted,TextAnchor.MiddleCenter).rectTransform,150,95,820,45);var back=UI.Button(header.transform,"",UI.Card,UI.White,End);UI.At((RectTransform)back.transform,20,35,90,90);UI.Icon(back.transform,"back",UI.White,22,22,46);
            var guide=UI.Rect("Viewfinder",safe);guide.anchorMin=guide.anchorMax=new Vector2(.5f,.53f);guide.pivot=new Vector2(.5f,.5f);guide.sizeDelta=new Vector2(780,780);
            for(int k=0;k<4;k++){
                float x=k%2==0?0:780,y=k<2?0:780;
                UI.At(UI.Panel(guide,"Corner",UI.Lime,4).rectTransform,x==0?0:x-85,y==0?0:y-8,85,8);
                UI.At(UI.Panel(guide,"Corner",UI.Lime,4).rectTransform,x==0?0:x-8,y==0?0:y-85,8,85);
            }
            var info=UI.Panel(safe,"AR Status",UI.Surface,24);info.rectTransform.anchorMin=new Vector2(0,0);info.rectTransform.anchorMax=new Vector2(1,0);info.rectTransform.pivot=new Vector2(.5f,0);info.rectTransform.anchoredPosition=new Vector2(0,190);info.rectTransform.sizeDelta=new Vector2(-60,190);status=UI.Label(info.transform,"",30,UI.White,TextAnchor.MiddleCenter);UI.Fill(status.rectTransform,30,20,30,20);
            var bar=UI.Panel(safe,"Capture Controls",UI.Surface,30);bar.rectTransform.anchorMin=new Vector2(0,0);bar.rectTransform.anchorMax=new Vector2(1,0);bar.rectTransform.pivot=new Vector2(.5f,0);bar.rectTransform.anchoredPosition=new Vector2(0,30);bar.rectTransform.sizeDelta=new Vector2(-60,140);
#if UNITY_EDITOR
            if(demonstration)PreviewControls(bar.transform);else GpsControls(bar.transform);
#else
            var photo=UI.Button(bar.transform,"拍照",UI.Lime,UI.Bg,()=>capture.TakePhoto(c),32);UI.At((RectTransform)photo.transform,20,22,270,96);photoButton=photo;CaptureStyle(photo,false,UI.Lime);
            var record=UI.Button(bar.transform,"錄影／停止",UI.Attention,UI.Bg,()=>capture.ToggleRecording(),30);UI.At((RectTransform)record.transform,310,22,380,96);recordButton=record;CaptureStyle(record,false,UI.Attention);
            var pick=UI.Button(bar.transform,demonstration?"相簿":"離開",UI.Card,UI.White,()=>{if(demonstration)capture.Pick();else End();},32);UI.At((RectTransform)pick.transform,710,22,270,96);
#endif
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
        void Update()
        {
            if(!active)return;
            if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame){End();return;}
            if(!demonstration){GpsFrame();return;}
#if UNITY_EDITOR
            if(card!=null)PreviewFrame();
#else
            if(capture.Recording)status.text="● 錄影中 · 最長 20 秒 · 無聲\n再次按錄影／停止即可完成";
            if(images==null)return;
            Transform visible=null;
            foreach(var image in images.trackables)
                if(image.trackingState==TrackingState.Tracking && image.referenceImage.name=="FunCourtVisit")
                {visible=image.transform;break;}
            ShowBadge(visible);
            if(capture.Recording)return;
            if(visible!=null)
                status.text="辨識成功！樂子徽章已出現。\n圖卡模式 · 不記錄實際到訪";
            else if(badge!=null)status.text="暫時失去圖卡，請重新對準海報。";
#endif
        }

        float appeared;
        void ShowBadge(Transform anchor)
        {
            if(anchor==null)
            {
                if(badge!=null && badge.gameObject.activeSelf)badge.gameObject.SetActive(false);
                return;
            }
            if(badge==null || !badge.gameObject.activeSelf || badge.parent!=anchor)
            {
                if(badge==null)badge=MakeBadge();
                badge.SetParent(anchor,false);
                badge.gameObject.SetActive(true);
                appeared=Time.unscaledTime;
            }
            float elapsed=Time.unscaledTime-appeared;
            badge.localPosition=Vector3.zero;
            badge.localScale=Vector3.one*Mathf.SmoothStep(.04f,1,elapsed/.34f);
            badge.localRotation=Quaternion.identity;
            model.Pose(elapsed);
        }
        Transform MakeBadge()
        {
            model=new GameObject("Fun Court 3D Badge").AddComponent<VisitModel>();
            model.Build();
            return model.transform;
        }
        public void End(){if(!active)return;capture.StopRecording();if(cameraManager!=null)cameraManager.frameReceived-=OnCameraFrame;capture.Ready-=OnCaptured;capture.Notice-=OnNotice;active=false;StopAllCoroutines();if(!demonstration)CloseGps();if(root!=null)root.SetActive(false);if(root!=null)Destroy(root);if(badge!=null)Destroy(badge.gameObject);if(overlay!=null){overlay.SetActive(false);Destroy(overlay);}position?.Dispose();rotation?.Dispose();position=null;rotation=null;
#if !UNITY_EDITOR
            var manager=XRGeneralSettings.Instance?.Manager;
            if(demonstration&&manager!=null&&manager.activeLoader!=null){manager.StopSubsystems();manager.DeinitializeLoader();}
            images=null;
#endif
            visitPlaces=null;hidden=null;
            if(appCanvas!=null){appCanvas.enabled=true;returned?.Invoke();}}
        void OnDisable(){if(active)End();}
    }
}

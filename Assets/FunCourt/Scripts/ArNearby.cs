using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace FunCourt
{
    public partial class ArVisitController
    {
        bool automatic, gpsOpen, inRange;
        string owner;
        Text placeLabel;
        Transform gpsAnchor;
        RawImage scenery;
        Place[] visitPlaces;
        System.Collections.Generic.ISet<string> hidden;
#if UNITY_EDITOR
        Place backgroundPlace;
#endif
        int distanceShown;
#if !UNITY_EDITOR
        bool cameraReady;
        float nextSample;
#endif
        WebCamTexture rearCamera;

        void GpsScene()
        {
            root=new GameObject("Nearby Visit");
            var cam=new GameObject("Nearby Camera").AddComponent<Camera>();
            cam.transform.SetParent(root.transform,false);
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=UI.Bg;
            cam.depth=12;cam.nearClipPlane=.01f;cam.farClipPlane=3f;
            cam.orthographic=true;
            cam.orthographicSize=.139f/Mathf.Max(.32f,cam.aspect);
            gpsAnchor=new GameObject("GPS Badge Anchor").transform;
            gpsAnchor.SetParent(cam.transform,false);
            gpsAnchor.localPosition=new Vector3(0,-.054f,.6f);
            gpsAnchor.localRotation=Quaternion.Euler(-22,-10,0);

            // Render the camera feed behind the 3D model. A photo hides only the HUD.
            var layer=new GameObject("Camera backdrop",typeof(Canvas));
            layer.transform.SetParent(root.transform,false);
            var c=layer.GetComponent<Canvas>();
            c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=cam;c.planeDistance=1.6f;
            scenery=UI.Rect("Feed",layer.transform).gameObject.AddComponent<RawImage>();
            scenery.raycastTarget=false;
            var r=scenery.rectTransform;
            r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
            scenery.enabled=false;
#if !UNITY_EDITOR
            cameraReady=false;nextSample=0;
#endif
            inRange=false;distanceShown=-1;
#if UNITY_EDITOR
            backgroundPlace=null;
#endif
        }

        void FitFeed(int w,int h,int angle,bool flip)
        {
            bool swap=angle%180!=0;
            float fill=Mathf.Max(Screen.width/(float)(swap?h:w),Screen.height/(float)(swap?w:h));
            var r=scenery.rectTransform;
            r.sizeDelta=new Vector2(w*fill,h*fill);
            r.localEulerAngles=new Vector3(0,0,-angle);
            scenery.uvRect=flip?new Rect(0,1,1,-1):new Rect(0,0,1,1);
            scenery.enabled=true;
        }

        void Outside(string message)
        {
            if(inRange && capture.Recording)capture.StopRecording();
            inRange=false;
            ShowBadge(null);
            if(status!=null && status.text!=message)status.text=message;
            if(automatic && placeLabel!=null)placeLabel.text="附近 AR 到訪";
        }

        void ApplyFix(double lat,double lon,double accuracy,double age)
        {
            if(!NearbyVisit.ValidFix(lat,lon,accuracy,age))
            {
                Outside("定位精度不足或已過期\n請到空曠處，等候 GPS 更新");
                return;
            }
            var p=NearbyVisit.Nearest(visitPlaces,hidden,lat,lon,
                automatic && !capture.Busy ? null : target.id,out var metres);
            distanceShown=(int)Math.Ceiling(Math.Min(999999,metres));
            if(p==null || !NearbyVisit.InRange(metres))
            {
                string away=p==null?"附近沒有可用地點":(automatic?"最近地點":"距離目的地")+"約 "+distanceShown+" 公尺";
                Outside(away+"\n進入 150 公尺內，徽章就會出現");
                return;
            }
            if(target.id!=p.id)
            {
                if(capture.Busy){Outside("正在完成拍攝");return;}
                try{capture.Configure(p,owner,true);}
                catch(Exception){Outside("無法切換地點，請檢查手機儲存空間。");return;}
                target=p;
            }
            placeLabel.text=p.name;
            inRange=true;
            status.text="已進入範圍  ·  距離約 "+distanceShown+" 公尺\n"+p.name;
        }

#if UNITY_EDITOR
        float simulatedMetres, goal;
        void GpsControls(Transform bar)
        {
            void Control(string caption,float left,Color color,Action click)
            {
                var btn=UI.Button(bar,caption,color,color==UI.Cyan?UI.Bg:UI.White,click,31);
                btn.GetComponentInChildren<Text>().font=UI.BoldFont;
                UI.At((RectTransform)btn.transform,left,22,314,96);
            }
            Control("走近地點",20,UI.Cyan,()=>goal=32);
            Control("離開範圍",353,UI.Card,()=>goal=224);
            Control("結束預覽",686,UI.Card,End);
        }

        void SimulateRoute()
        {
            if(backgroundPlace==null)
            {
                backgroundPlace=target;
                scenery.texture=Resources.Load<Texture2D>(target.photoResource);
                if(scenery.texture!=null)
                {
                    FitFeed(scenery.texture.width,scenery.texture.height,0,false);
                    scenery.color=new Color(.80f,.80f,.80f);
                }
            }
            simulatedMetres=Mathf.MoveTowards(simulatedMetres,goal,Time.unscaledDeltaTime*118);
            // The simulated coordinates pass through the same geographic check as a phone.
            ApplyFix(backgroundPlace.latitude+simulatedMetres/111195.1,backgroundPlace.longitude,5,0);
        }
#else
        bool paused, gpsStreaming;
        float resumeAfter;
        int cameraWidth, cameraHeight, feedRotation;
        bool feedFlip;
        IEnumerator OpenGps()
        {
            status.text="正在取得精確定位與相機權限…";
#if UNITY_ANDROID
            if(!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                Permission.RequestUserPermissions(new[]{Permission.CoarseLocation,Permission.FineLocation});
                float deadline=Time.realtimeSinceStartup+25;
                while(!Permission.HasUserAuthorizedPermission(Permission.FineLocation) &&
                      Time.realtimeSinceStartup<deadline)yield return null;
                if(!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
                {status.text="請開啟精確定位，或返回選擇圖卡辨識。";yield break;}
            }
#endif
            if(!Input.location.isEnabledByUser){status.text="請在手機開啟定位，再回來重試。";yield break;}
            var devices=WebCamTexture.devices;
            if(devices.Length==0){status.text="找不到相機，請確認相機權限並重試。";yield break;}
            var device=devices[0];
            foreach(var d in devices)if(!d.isFrontFacing){device=d;break;}
            rearCamera=new WebCamTexture(device.name,1280,720,30);
            scenery.texture=rearCamera;
            gpsOpen=true;
            ResumeSensors();
            status.text="正在定位…\n進入 150 公尺內就會顯示徽章";
            yield break;
        }

        void ResumeSensors()
        {
            if(!gpsOpen||paused||rearCamera==null)return;
            if(!rearCamera.isPlaying)rearCamera.Play();
            if(!gpsStreaming && Input.location.isEnabledByUser)
            {
                Input.location.Start(5f,0f);
                gpsStreaming=true;
            }
            cameraWidth=0;resumeAfter=Time.realtimeSinceStartup;nextSample=0;
        }
        void StopSensors()
        {
            if(gpsStreaming)Input.location.Stop();
            gpsStreaming=false;cameraReady=false;
            if(rearCamera!=null && rearCamera.isPlaying)rearCamera.Stop();
        }
        void OnApplicationPause(bool pause)
        {
            paused=pause;
            if(!active||demonstration||!gpsOpen)return;
            if(pause){StopSensors();Outside("已暫停定位");}
            else ResumeSensors();
        }
        void LiveFrame()
        {
            if(paused || rearCamera==null)return;
            if(rearCamera.didUpdateThisFrame && rearCamera.width>16 && rearCamera.height>16)
            {
                if(cameraWidth!=rearCamera.width||cameraHeight!=rearCamera.height||
                    feedRotation!=rearCamera.videoRotationAngle||feedFlip!=rearCamera.videoVerticallyMirrored)
                {
                    cameraWidth=rearCamera.width;cameraHeight=rearCamera.height;
                    feedRotation=rearCamera.videoRotationAngle;feedFlip=rearCamera.videoVerticallyMirrored;
                    FitFeed(cameraWidth,cameraHeight,feedRotation,feedFlip);
                }
                cameraReady=true;
            }
            float now=Time.realtimeSinceStartup;
            if(now<nextSample)return;
            nextSample=now+.4f;
            if(!cameraReady)
            {
                Outside(now-resumeAfter<10?"相機啟動中…":"相機暫時無法使用，請返回後再試。");
                return;
            }
            if(Input.location.status!=LocationServiceStatus.Running)
            {
                Outside(now-resumeAfter<20?"等候 GPS 定位…":"無法取得位置，請檢查定位設定或移至戶外。");
                return;
            }
            var fix=Input.location.lastData;
            ApplyFix(fix.latitude,fix.longitude,fix.horizontalAccuracy,
                     DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()/1000.0-fix.timestamp);
        }
#endif
        void GpsFrame()
        {
            if(!gpsOpen)return;
#if UNITY_EDITOR
            SimulateRoute();
#else
            LiveFrame();
            bool enabled=cameraReady && inRange && !capture.Busy;
            if(photoButton!=null && photoButton.interactable!=enabled)CaptureStyle(photoButton,enabled,UI.Lime);
            bool record=enabled||capture.Recording;
            if(recordButton!=null && recordButton.interactable!=record)CaptureStyle(recordButton,record,UI.Attention);
            if(capture.Recording)status.text="● 錄影中  ·  最長 20 秒  ·  無聲\n"+target.name;
#endif
            ShowBadge(inRange?gpsAnchor:null);
        }
        void CloseGps()
        {
#if !UNITY_EDITOR
            StopSensors();
#endif
            gpsOpen=false;inRange=false;
            if(rearCamera!=null){Destroy(rearCamera);rearCamera=null;}
            gpsAnchor=null;
        }
    }
}

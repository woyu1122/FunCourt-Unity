using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif
namespace FunCourt {
    public class LocationController:MonoBehaviour {
        public bool Busy {get;private set;}
        public bool HasFix {get;private set;}
        public double Latitude {get;private set;}
        public double Longitude {get;private set;}
        public float Accuracy {get;private set;}
        public double Timestamp {get;private set;}
        public void Locate(Action<string> complete){if(!Busy)StartCoroutine(Fetch(complete));}
        IEnumerator Fetch(Action<string> complete){
            Busy=true;HasFix=false;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(!Permission.HasUserAuthorizedPermission(Permission.FineLocation)){
                Permission.RequestUserPermissions(new[]{Permission.CoarseLocation,Permission.FineLocation});float start=Time.realtimeSinceStartup;
                while(!Permission.HasUserAuthorizedPermission(Permission.FineLocation)&&Time.realtimeSinceStartup-start<20)yield return null;
                if(!Permission.HasUserAuthorizedPermission(Permission.FineLocation)){Busy=false;complete("未取得精確定位權限，可繼續使用指定區域。");yield break;}
            }
#endif
            if(!Input.location.isEnabledByUser){Busy=false;complete("定位尚未開啟，請開啟手機定位或使用指定區域。");yield break;}
            Input.location.Start(10,10);float begin=Time.realtimeSinceStartup;
            while(Input.location.status==LocationServiceStatus.Initializing&&Time.realtimeSinceStartup-begin<25)yield return null;
            if(Input.location.status!=LocationServiceStatus.Running){Input.location.Stop();Busy=false;complete("目前無法取得定位，請移至開闊處重試。");yield break;}
            var p=Input.location.lastData;
            Latitude=p.latitude;Longitude=p.longitude;Accuracy=p.horizontalAccuracy;Timestamp=p.timestamp;
            HasFix=Geo.Valid(Latitude,Longitude)&&Accuracy>0&&DateTimeOffset.UtcNow.ToUnixTimeSeconds()-Timestamp<120;
            Input.location.Stop();Busy=false;complete(HasFix?"已更新目前位置，定位誤差約 "+Mathf.RoundToInt(Accuracy)+" 公尺。":"定位資料尚未就緒，請稍後重試。");
        }
        public bool IsNear(double lat,double lon){return HasFix&&Accuracy<=100&&DateTimeOffset.UtcNow.ToUnixTimeSeconds()-Timestamp<120&&Geo.DistanceKm(Latitude,Longitude,lat,lon)*1000+Accuracy<=150;}
        void OnApplicationPause(bool paused){if(paused){Input.location.Stop();HasFix=false;}}
    }
}

using System;
using System.Collections.Generic;
namespace FunCourt {
 public static class MediaRules {
  public const int PhotoLimit=5*1024*1024,VideoLimit=10*1024*1024;
  public static string Validate(string place,string mime,long bytes,double seconds,ISet<string> known,ISet<string> banned){
   if(known==null||!known.Contains(place??""))return "找不到對應地點。";
   if(banned==null)return "個人清單尚未載入，請先返回我的頁面檢查。";
   if(banned.Contains(place))return "這個地點已排除，請先恢復候選。";
   bool photo=mime=="image/jpeg"||mime=="image/png",video=mime=="video/mp4";
   if(!photo&&!video)return "僅支援 JPG、PNG 照片與 MP4 影片。";
   if(bytes<=0||bytes>(video?VideoLimit:PhotoLimit))return video?"影片須小於 10 MB。":"照片須小於 5 MB。";
   if(video&&(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<=0||seconds>20.5))return "請選擇 20 秒以內的短片。";
   return null;
  }
 }
 [Serializable] public class MediaDraft {public string id,placeId,profile,path,thumbnail,mime,caption="",createdAt;public double seconds;public bool ar;}
}

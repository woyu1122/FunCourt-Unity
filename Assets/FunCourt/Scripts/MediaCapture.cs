using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace FunCourt {
 public class MediaCapture:MonoBehaviour {
  [Serializable] class NativeEvent {public string type,path,mime,thumbnail,message;public double seconds;}
  public event Action<MediaDraft> Ready;public event Action<string> Notice;
  Place place;string profile;bool ar;AndroidJavaClass bridge;
  public bool Busy {get;private set;} public bool Recording {get;private set;}
  public string DirectoryPath=>Path.Combine(Application.persistentDataPath,"media-drafts");
  void Awake(){try{
#if UNITY_ANDROID && !UNITY_EDITOR
   using(var native=new AndroidJavaClass("tw.funcourt.media.MediaBridge"))if(native.CallStatic<int>("status")!=0)return;
#endif
   var keep=new System.Collections.Generic.List<string>();if(Directory.Exists(DirectoryPath))foreach(var meta in Directory.GetFiles(DirectoryPath,"*.json")){var d=JsonUtility.FromJson<MediaDraft>(File.ReadAllText(meta));if(d==null||string.IsNullOrEmpty(d.path))return;keep.Add(d.path);keep.Add(d.thumbnail);}DraftStorage.PruneOrphans(DirectoryPath,keep);
  }catch{}}
  public void Configure(Place target,string owner,bool inAR){if(Busy)throw new InvalidOperationException("請先完成目前拍攝");place=target;profile=owner;ar=inAR;Directory.CreateDirectory(DirectoryPath);}
  bool HasRoom(){try{Directory.CreateDirectory(DirectoryPath);long total=0;foreach(var p in Directory.GetFiles(DirectoryPath))total+=new FileInfo(p).Length;if(Directory.GetFiles(DirectoryPath,"*.json").Length>=30||total>250L*1024*1024){Notice?.Invoke("草稿空間已滿，請先發布或刪除舊草稿。");return false;}return true;}catch{Notice?.Invoke("無法讀取草稿空間，請稍後再試。");return false;}}
  public void TakePhoto(Canvas controls){if(Busy||place==null||!HasRoom())return;Busy=true;StartCoroutine(Photo(controls));}
  IEnumerator Photo(Canvas controls){if(controls!=null)controls.enabled=false;yield return new WaitForEndOfFrame();Texture2D image=null;string path=null;string error=null;
   try{image=ScreenCapture.CaptureScreenshotAsTexture();path=Path.Combine(DirectoryPath,Guid.NewGuid().ToString("N")+".jpg");File.WriteAllBytes(path,image.EncodeToJPG(88));}catch(Exception e){error=e.Message;}finally{if(image!=null)Destroy(image);if(controls!=null)controls.enabled=true;Busy=false;}
   if(error!=null)Notice?.Invoke("照片儲存失敗："+error);else Complete(path,"image/jpeg",path,0);
  }
  public void Pick(){if(Busy||place==null||!HasRoom())return;
#if UNITY_ANDROID && !UNITY_EDITOR
   Call("pick");
#else
   Notice?.Invoke("請在 Android 手機選取相簿照片或影片。");
#endif
  }
  public void ToggleRecording(){if(Recording){StopRecording();return;}if(Busy||place==null||!HasRoom())return;
#if UNITY_ANDROID && !UNITY_EDITOR
   Call("record");
#else
   Notice?.Invoke("錄影需在 Android 手機取得系統授權。");
#endif
  }
  void Call(string method){try{bridge=bridge??new AndroidJavaClass("tw.funcourt.media.MediaBridge");using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity")){Busy=true;bridge.CallStatic(method,activity,DirectoryPath);}}catch(Exception){Busy=false;Notice?.Invoke("媒體功能無法啟動，請重試。");}}
  public void StopRecording(){
#if UNITY_ANDROID && !UNITY_EDITOR
   if(bridge!=null)using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))bridge.CallStatic("stop",activity);
#endif
  }
  void Update(){if(bridge==null)return;string text=bridge.CallStatic<string>("poll");if(string.IsNullOrEmpty(text))return;var e=JsonUtility.FromJson<NativeEvent>(text);
   if(e.type=="started"){Recording=true;Notice?.Invoke("錄影中 · 最長 20 秒 · 無聲");return;}
   Busy=Recording=false;if(e.type=="ready")Complete(e.path,e.mime,e.thumbnail,e.seconds);else Notice?.Invoke(e.message);
  }
  void Complete(string path,string mime,string thumb,double seconds){var draft=new MediaDraft{id=Guid.NewGuid().ToString("N"),placeId=place.id,profile=profile,path=path,mime=mime,thumbnail=thumb,seconds=seconds,ar=ar,createdAt=DateTime.UtcNow.ToString("o")};try{Save(draft);}catch(Exception){try{DraftStorage.RemoveFiles(DirectoryPath,new[]{path,thumb});}catch{}Notice?.Invoke("草稿未能儲存，請重試。");return;}Ready?.Invoke(draft);}
  public void Save(MediaDraft d){Directory.CreateDirectory(DirectoryPath);string p=Path.Combine(DirectoryPath,d.id+".json");File.WriteAllText(p+".tmp",JsonUtility.ToJson(d));if(File.Exists(p))File.Replace(p+".tmp",p,null);else File.Move(p+".tmp",p);}
  public MediaDraft[] Drafts(string owner){var list=new System.Collections.Generic.List<MediaDraft>();if(!Directory.Exists(DirectoryPath))return list.ToArray();foreach(var p in Directory.GetFiles(DirectoryPath,"*.json")){try{var d=JsonUtility.FromJson<MediaDraft>(File.ReadAllText(p));if(d.profile==owner&&File.Exists(d.path))list.Add(d);}catch{}}list.Sort((a,b)=>string.CompareOrdinal(b.createdAt,a.createdAt));return list.ToArray();}
  public void Remove(MediaDraft d){foreach(var p in new[]{d.path,d.thumbnail,Path.Combine(DirectoryPath,d.id+".json")})if(!string.IsNullOrEmpty(p)&&Path.GetFullPath(p).StartsWith(Path.GetFullPath(DirectoryPath)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&File.Exists(p))File.Delete(p);}
  void OnApplicationPause(bool paused){if(paused&&Recording)StopRecording();}
  void OnDestroy(){StopRecording();bridge?.Dispose();}
 }
}

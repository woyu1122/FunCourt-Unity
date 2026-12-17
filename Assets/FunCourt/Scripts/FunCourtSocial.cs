using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEngine.UI;
namespace FunCourt {
 public partial class FunCourtApp {
  MediaCapture capture;CommunityClient community;
  void SetupSocial(){capture=gameObject.AddComponent<MediaCapture>();community=gameObject.AddComponent<CommunityClient>();capture.Notice+=Toast;capture.Ready+=OnMediaReady;}
  void OnMediaReady(MediaDraft draft){if(!IsARActive())Composer(draft);}
  bool IsARActive(){var ar=GetComponent<ArVisitController>();return ar!=null&&ar.IsActive;}
  public void OpenAR(Place p,bool nearby=false)
  {
      if(Store==null || Store.Banned.Contains(p.id))return;
      var c=Modal("AR 到訪");
      Heading(c,nearby?"走近地點，解鎖徽章":p.name,
          nearby?"GPS 自動找最近的地點，免掃圖卡。":"距離這裡 150 公尺內，徽章就會出現。");
      var radar=UI.Item(c,260);
      UI.Fill(UI.Panel(radar,"Visit radius",UI.Surface,32).rectTransform);
      UI.At(UI.Label(radar,"150 m",69,UI.Cyan,TextAnchor.MiddleCenter,true).rectTransform,10,36,336,107);
      UI.At(UI.Label(radar,"GPS 感應範圍",27,UI.Muted,TextAnchor.MiddleCenter).rectTransform,10,147,336,60);
      UI.At(UI.Panel(radar,"Rule",UI.Line,2).rectTransform,351,49,3,162);
      UI.At(UI.Label(radar,"靠近就顯示",41,UI.White,TextAnchor.MiddleLeft,true).rectTransform,399,32,587,77);
      UI.At(UI.Label(radar,"開啟定位與相機，靠近時會看到 3D 徽章。離開範圍後自動隱藏。",30,UI.Muted,TextAnchor.MiddleLeft).rectTransform,400,109,564,115);
#if UNITY_EDITOR
      ActionItem(c,"預覽 GPS 到訪",()=>StartARFor(p,false,nearby),UI.Lime);
      Paragraph(c,"Unity 模擬路線  ·  "+p.name+"\n可切換走近、離開，觀察徽章變化。",109);
#else
      ActionItem(c,nearby?"開啟附近 AR":"開啟此地 GPS 到訪",()=>{
          if(Location.Busy){Toast("定位中，請稍後再試。");return;}
          StartARFor(p,false,nearby);
      },UI.Lime);
      Paragraph(c,"只在此畫面使用精確定位。GPS 誤差超過 50 公尺時，請移至開闊處。",106);
#endif
      if(!nearby)
      {
          ActionItem(c,"查看地點動態",()=>Feed(p),UI.Card);
#if !UNITY_EDITOR
          ActionItem(c,"從相簿選照片／影片",()=>PickFor(p),UI.Card);
#endif
      }
      ActionItem(c,"改用圖卡辨識",()=>CardVisit(p),UI.Card);
  }
  void CardVisit(Place p)
  {
      if(Store==null||Store.Banned.Contains(p.id))return;
      var c=Modal("圖卡辨識");
      Heading(c,p.name,"對準樂子圖卡，讓 3D 徽章出現在眼前。");
      var image=UI.Item(c,335);
      PlacePhoto.Create(image,p,0,0,1008,335);
      var main=UI.Item(c,374);
      UI.Fill(UI.Panel(main,"AR Guide",UI.Surface,32).rectTransform);
      var poster=UI.Rect("Visit Target",main).gameObject.AddComponent<RawImage>();
      poster.texture=Resources.Load<Texture2D>("VisitTarget");
      poster.raycastTarget=false;
      UI.At(poster.rectTransform,32,32,248,310);
      void Line(string text,float y,int size,Color color,bool bold=false)
      {
          var t=UI.Label(main,text,size,color,TextAnchor.MiddleLeft,bold);
          UI.At(t.rectTransform,320,y,660,66);
      }
      Line("樂子裁決所  ·  辨識圖卡",28,37,UI.Cyan,true);
      Line("01   將左側海報印成寬 18 公分的圖卡",109,29,UI.White);
      Line("02   打開手機相機，讓圖卡完整入鏡",182,29,UI.White);
      Line("03   移動圖卡，看徽章跟著轉動",255,29,UI.White);
#if UNITY_EDITOR
      ActionItem(c,"開始 3D 互動預覽",()=>StartARFor(p,true),UI.Lime);
      Paragraph(c,"Unity 模擬圖卡移動。實際辨識、拍照與錄影需使用支援 ARCore 的 Android 手機。",126);
#else
      ActionItem(c,"開啟 AR 拍攝",()=>StartARFor(p,true),UI.Lime);
      Paragraph(c,"需支援 ARCore。可拍照或錄製 20 秒無聲短片，確認後再分享。未驗證 GPS 的拍攝不列入到訪。",158);
#endif
      ActionItem(c,"查看地點動態",()=>Feed(p),UI.Card);
  }
  void StartARFor(Place p,bool demo,bool nearby=false)
  {
      if(capture.Busy){Toast("請先完成目前拍攝。");return;}
      if(Store==null || Store.Banned.Contains(p.id))return;
      try{capture.Configure(p,profile,true);}
      catch(Exception){Toast("請檢查手機儲存空間，再試一次。");return;}
      CloseModal();
      var ar=GetComponent<ArVisitController>()??gameObject.AddComponent<ArVisitController>();
      ar.Begin(canvas,Render,demo,p,capture,Composer,nearby,profile,Places,Store.Banned);
  }
  void PickFor(Place p){if(capture.Busy){Toast("請先完成目前拍攝。");return;}capture.Configure(p,profile,false);capture.Pick();}
  void Composer(MediaDraft d){var p=Places.FirstOrDefault(x=>x.id==d.placeId);if(p==null){Toast("原地點已不在資料中，草稿保留。");return;}var c=Modal("發布地點動態");Heading(c,p.name,d.mime=="video/mp4"?"短片 · "+d.seconds.ToString("0.0")+" 秒":"照片 · 已保留本機草稿");
   var preview=UI.Item(c,540);ShowLocalPhoto(preview,d.thumbnail,1008,540);if(d.mime=="video/mp4")ActionItem(c,"播放本機影片",()=>Handheld.PlayFullScreenMovie("file://"+d.path,Color.black,FullScreenMovieControlMode.Full,FullScreenMovieScalingMode.AspectFit),UI.Card);
   var inputRow=UI.Item(c,170);var input=UI.Input(inputRow,"說說這裡發生的樂子…",s=>{d.caption=s;SaveDraft(d);});UI.Fill((RectTransform)input.transform);input.lineType=InputField.LineType.MultiLineNewline;input.characterLimit=300;input.SetTextWithoutNotify(d.caption??"");input.onValueChanged.AddListener(s=>{d.caption=s;SaveDraft(d);});
   if(!string.IsNullOrWhiteSpace(community.Config.endpoint)){
   Paragraph(c,"發布後，所有 App 使用者都能在這個地點看到。請只分享你願意公開的影像。",130);
   ActionItem(c,"發布到「"+p.name+"」",()=>{if(d.profile!=profile){Toast("請切回建立草稿的本機使用者。");return;}var error=MediaRules.Validate(d.placeId,d.mime,File.Exists(d.path)?new FileInfo(d.path).Length:0,d.seconds,new HashSet<string>(Places.Select(x=>x.id)),Store?.Banned);if(error!=null){Toast(error);return;}Toast("正在上傳至 Google Drive…");community.Publish(d,r=>{if(!r.ok){Toast(r.error);return;}capture.Remove(d);Toast("已發布，大家可以看到這則動態。");Feed(p);});},UI.Lime);
   }else Paragraph(c,"雲端未連線，草稿只保存在這部手機。",85);
   ActionItem(c,"保留草稿",()=>{SaveDraft(d);CloseModal();},UI.Card);ActionItem(c,"刪除此草稿",()=>{capture.Remove(d);CloseModal();Toast("草稿已刪除。");},UI.Surface);
  }
  void SaveDraft(MediaDraft d){try{capture.Save(d);}catch{Toast("草稿文字儲存失敗，請稍後再試。");}}
  void ShowLocalPhoto(Transform parent,string path,float w,float h){if(!File.Exists(path))return;try{var t=new Texture2D(2,2);if(!t.LoadImage(File.ReadAllBytes(path))){Destroy(t);return;}ShowTexture(parent,t,w,h);}catch{}}
  void ShowTexture(Transform parent,Texture2D texture,float w,float h){var image=UI.Rect("Media preview",parent).gameObject.AddComponent<RawImage>();UI.At(image.rectTransform,0,0,w,h);image.texture=texture;image.raycastTarget=false;var fit=image.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=(float)texture.width/texture.height;image.gameObject.AddComponent<OwnedTexture>().texture=texture;}
  void Feed(Place p,string before=""){if(Store==null||Store.Banned.Contains(p.id))return;var c=Modal("地點動態");Heading(c,p.name,"在這裡，交換彼此的日常。");ActionItem(c,"＋ 拍 AR 照片／短片",()=>OpenAR(p),UI.Lime);ActionItem(c,"＋ 從相簿選取",()=>PickFor(p),UI.Card);if(string.IsNullOrWhiteSpace(community.Config.endpoint)){Paragraph(c,"目前為本機模式，拍攝後可在草稿查看。",90);ActionItem(c,"我的拍攝草稿",DraftModal,UI.Card);return;}var status=UI.Label(UI.Item(c,100),"正在讀取地點動態…",28,UI.Muted);UI.Fill(status.rectTransform);string requestedProfile=profile;community.Feed(p.id,profile,before,r=>{if(c==null||profile!=requestedProfile)return;if(!r.ok){status.text=r.error;ActionItem(c,"重新讀取",()=>Feed(p,before),UI.Card);return;}status.text=(r.posts==null||r.posts.Length==0)?"這裡還沒有動態，留下第一個樂子吧。":"最新分享";foreach(var post in r.posts??new CommunityPost[0])PostCard(c,p,post);if(!string.IsNullOrEmpty(r.next))ActionItem(c,"查看更早的動態",()=>Feed(p,r.next),UI.Card);});}
  void PostCard(Transform c,Place p,CommunityPost post){var card=UI.Panel(c,"Post "+post.id,UI.Surface,28);UI.Height(card.transform,730);UI.At(UI.Label(card.transform,post.author+"  ·  "+(post.createdAt??"").Replace("T"," ").Substring(0,Math.Min(16,(post.createdAt??"").Length)),25,UI.Muted).rectTransform,24,18,950,45);var media=UI.Rect("Post media",card.transform);UI.At(media,24,80,960,420);community.Thumbnail(post.id,t=>{if(media==null){if(t!=null)Destroy(t);return;}if(t!=null)ShowTexture(media,t,960,420);});var caption=UI.Label(card.transform,post.deleting?"刪除尚未完成，請按「重試刪除」。":post.caption??"",29,UI.White);caption.supportRichText=false;UI.At(caption.rectTransform,24,520,960,100);var open=UI.Button(card.transform,post.mime=="video/mp4"?"播放影片 ↗":"查看原圖 ↗",UI.Card,UI.Cyan,()=>Application.OpenURL(post.viewUrl),27);UI.At((RectTransform)open.transform,24,640,660,65);open.gameObject.SetActive(!post.deleting);if(post.mine){var del=UI.Button(card.transform,post.deleting?"重試刪除":"刪除",UI.Card,UI.FeeText,()=>{var confirm=Modal("刪除這則動態？");Paragraph(confirm,"刪除後不再顯示於地點動態，媒體會移到雲端硬碟垃圾桶。",150);ActionItem(confirm,"確認刪除",()=>community.Delete(post.id,profile,r=>{Toast(r.ok?"已刪除。":r.error);if(r.ok)Feed(p);}),UI.Attention);ActionItem(confirm,"保留",()=>Feed(p),UI.Card);},27);UI.At((RectTransform)del.transform,760,640,220,65);}}
  void DraftModal(){var c=Modal("我的拍攝草稿");var drafts=capture.Drafts(profile);if(drafts.Length==0)Paragraph(c,"還沒有草稿。從地點頁開始拍攝，或選取相簿照片。",150);foreach(var d in drafts){var p=Places.FirstOrDefault(x=>x.id==d.placeId);ActionItem(c,(p?.name??"地點不存在")+" · "+(d.mime=="video/mp4"?"影片":"照片"),()=>Composer(d),UI.Card);}}
 }
}

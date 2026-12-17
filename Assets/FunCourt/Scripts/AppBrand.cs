using System.Collections;using UnityEngine;using UnityEngine.UI;
namespace FunCourt {
 public static class AppBrand {
  public static RawImage Logo(Transform parent,float x,float y,float width){var image=UI.Rect("Official Fun Court Logo",parent).gameObject.AddComponent<RawImage>();image.texture=Resources.Load<Texture2D>("BrandLogo");UI.At(image.rectTransform,x,y,width,width/3);image.raycastTarget=false;return image;}
  public static IEnumerator Intro(Canvas canvas){
   var layer=UI.Rect("Brand launch animation",canvas.transform);UI.Fill(layer);var background=UI.Panel(layer,"Launch background",UI.Bg,0);UI.Fill(background.rectTransform);background.raycastTarget=true;
   var group=layer.gameObject.AddComponent<CanvasGroup>();var center=UI.Rect("Logo stage",layer);center.anchorMin=center.anchorMax=new Vector2(.5f,.5f);center.pivot=new Vector2(.5f,.5f);center.sizeDelta=new Vector2(1080,430);
   var halo=Logo(center,52,17,976);halo.color=new Color(.8f,1,.1f,0);var logo=Logo(center,70,23,940);var caption=UI.Label(center,"找樂子，不踩雷。",29,UI.Muted,TextAnchor.MiddleCenter);UI.At(caption.rectTransform,140,348,800,52);
   var logoGroup=center.gameObject.AddComponent<CanvasGroup>();logoGroup.alpha=0;
   for(float t=0;t<2.0f;t+=Time.unscaledDeltaTime){if(layer==null)yield break;float rise=Mathf.SmoothStep(0,1,t/.5f);float fall=1-Mathf.SmoothStep(0,1,(t-1.5f)/.5f);logoGroup.alpha=rise*fall;center.localScale=Vector3.one*Mathf.Lerp(.96f,1,Mathf.Clamp01(t/1.2f));halo.color=new Color(.8f,1,.1f,.18f*Mathf.Sin(Mathf.Clamp01((t-.25f)/1.1f)*Mathf.PI));group.alpha=t<1.5f?1:fall;yield return null;}
   if(layer!=null)Object.Destroy(layer.gameObject);
  }
 }
}

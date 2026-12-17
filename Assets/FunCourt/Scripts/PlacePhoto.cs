using UnityEngine;
using UnityEngine.UI;
namespace FunCourt {
    public static class PlacePhoto {
        public static RawImage Create(Transform parent,Place place,float x,float y,float width,float height,float radius=20){
            var frame=UI.Panel(parent,"Photo "+place.id,UI.Card,radius);UI.At(frame.rectTransform,x,y,width,height);frame.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            var r=UI.Rect("Photograph",frame.transform);UI.Fill(r);var image=r.gameObject.AddComponent<RawImage>();image.raycastTarget=false;
            Load(image,place,width,height);
            if(image.texture==null){image.color=UI.Card;UI.Icon(frame.transform,UI.CategoryIcon(place.category),UI.CategoryColor(place.category),width/2-30,height/2-30,60);}
            return image;
        }
        public static void Load(RawImage image,Place place,float width,float height){
            var tex=Resources.Load<Texture2D>(place.photoResource??("PlacePhotos/"+place.id));image.texture=tex;
            if(tex!=null){float imageAspect=(float)tex.width/tex.height,aspect=width/height;image.uvRect=imageAspect>aspect?new Rect((1-aspect/imageAspect)/2,0,aspect/imageAspect,1):new Rect(0,(1-imageAspect/aspect)/2,1,imageAspect/aspect);}
        }
    }
}

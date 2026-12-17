using System;
using UnityEngine;
using UnityEngine.UI;
namespace FunCourt
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class HorizontalFade:MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper v){v.Clear();var r=rectTransform.rect;var clear=color;clear.a=0;v.AddVert(new Vector3(r.xMin,r.yMin),color,Vector2.zero);v.AddVert(new Vector3(r.xMin,r.yMax),color,Vector2.zero);v.AddVert(new Vector3(r.xMax,r.yMax),clear,Vector2.zero);v.AddVert(new Vector3(r.xMax,r.yMin),clear,Vector2.zero);v.AddTriangle(0,1,2);v.AddTriangle(0,2,3);}
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public class RoundedPanel : MaskableGraphic
    {
        public float radius=24;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float rad=Mathf.Min(radius,Mathf.Min(r.width,r.height)/2);
            vh.AddVert(new Vector3(r.center.x,r.center.y),color,Vector2.zero);
            int n=0;
            for(int c=0;c<4;c++)for(int s=0;s<=8;s++){
                float a=(c*90+s*90f/8)*Mathf.Deg2Rad;
                var centre=new Vector2(c==0||c==3?r.xMax-rad:r.xMin+rad,c<2?r.yMax-rad:r.yMin+rad);
                vh.AddVert(centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*rad,color,Vector2.zero);n++;
            }
            for(int i=1;i<=n;i++)vh.AddTriangle(0,i,i==n?1:i+1);
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public class LineIcon : MaskableGraphic
    {
        public string kind="pin";public float thickness=2.5f;
        VertexHelper v;
        Vector2 P(float x,float y){var r=rectTransform.rect;return new Vector2(r.xMin+x*r.width/24,r.yMax-y*r.height/24);}
        void L(float x,float y,float a,float b){var p=P(x,y);var q=P(a,b);var d=(q-p).normalized;var n=new Vector2(-d.y,d.x)*thickness/2;int i=v.currentVertCount;v.AddVert(p+n,color,Vector2.zero);v.AddVert(q+n,color,Vector2.zero);v.AddVert(q-n,color,Vector2.zero);v.AddVert(p-n,color,Vector2.zero);v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
        void C(float x,float y,float r){for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;L(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,x+Mathf.Cos(b)*r,y+Mathf.Sin(b)*r);}}
        protected override void OnPopulateMesh(VertexHelper vh){v=vh;v.Clear();switch(kind){
            case "ring":C(12,12,11);break;
            case "crown":L(3,7,7,11);L(7,11,12,4);L(12,4,17,11);L(17,11,21,7);L(21,7,18,19);L(18,19,6,19);L(6,19,3,7);break;
            case "ban":C(12,12,9);L(6,6,18,18);break;
            case "heart":L(12,21,3,12);L(3,12,3,7);L(3,7,7,4);L(7,4,12,8);L(12,8,17,4);L(17,4,21,7);L(21,7,21,12);L(21,12,12,21);break;
            case "map":L(3,6,9,3);L(9,3,16,6);L(16,6,22,3);L(22,3,22,19);L(22,19,16,22);L(16,22,9,19);L(9,19,3,22);L(3,22,3,6);L(9,3,9,19);L(16,6,16,22);break;
            case "home":L(3,11,12,3);L(12,3,21,11);L(5,10,5,21);L(5,21,10,21);L(10,21,10,15);L(10,15,15,15);L(15,15,15,21);L(15,21,19,21);L(19,21,19,10);break;
            case "user":C(12,7,4);L(4,22,4,17);L(4,17,9,14);L(9,14,15,14);L(15,14,20,17);L(20,17,20,22);break;
            case "arrow":L(4,12,21,12);L(15,6,21,12);L(21,12,15,18);break;
            case "back":L(16,4,8,12);L(8,12,16,20);break;
            case "close":L(6,6,18,18);L(6,18,18,6);break;
            case "search":C(10,10,7);L(15,15,22,22);break;
            case "filter":L(3,6,21,6);L(3,12,21,12);L(3,18,21,18);C(8,6,2);C(16,12,2);C(9,18,2);break;
            case "camera":L(3,6,8,6);L(8,6,9,3);L(9,3,15,3);L(15,3,16,6);L(16,6,21,6);L(21,6,21,21);L(21,21,3,21);L(3,21,3,6);C(12,13,5);break;
            case "food":L(4,3,4,9);L(7,3,7,21);L(10,3,10,9);L(4,9,10,9);L(18,3,18,21);L(18,3,15,9);L(15,9,18,12);break;
            case "leaf":L(4,20,18,6);L(4,20,3,12);L(3,12,9,4);L(9,4,21,3);L(21,3,20,15);L(20,15,12,21);L(12,21,4,20);break;
            case "art":L(3,4,21,4);L(21,4,21,20);L(21,20,3,20);L(3,20,3,4);L(5,17,10,11);L(10,11,14,15);L(14,15,18,10);L(18,10,21,14);C(8,8,1);break;
            case "game":L(6,7,18,7);L(18,7,22,18);L(22,18,18,20);L(18,20,15,16);L(15,16,9,16);L(9,16,6,20);L(6,20,2,18);L(2,18,6,7);L(6,11,10,11);L(8,9,8,13);C(17,11,1);break;
            default:C(12,9,6);L(6,10,12,22);L(18,10,12,22);C(12,9,2);break;
        }}
    }
    public static class UI
    {
        public static readonly Color Bg=Hex("08121F"),Surface=Hex("111F30"),Card=Hex("142538"),Line=Hex("24364A"),White=Hex("F2F6FA"),Muted=Hex("9DACBF"),Lime=Hex("D7FF3F"),Pink=Hex("FF3AA6"),Cyan=Hex("48E4E1");
        public static Font Font,BoldFont;
        public static Color Hex(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
        public static RectTransform Rect(string name,Transform parent){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);return (RectTransform)g.transform;}
        public static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        public static void Fill(RectTransform r,float left=0,float top=0,float right=0,float bottom=0){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(left,bottom);r.offsetMax=new Vector2(-right,-top);}
        public static RoundedPanel Panel(Transform p,string name,Color c,float radius=24){var r=Rect(name,p);var g=r.gameObject.AddComponent<RoundedPanel>();g.color=c;g.radius=radius;g.raycastTarget=false;return g;}
        public static Text Label(Transform p,string text,int size,Color c,TextAnchor align=TextAnchor.UpperLeft,bool bold=false){var r=Rect(text.Length>24?text.Substring(0,24):text,p);var t=r.gameObject.AddComponent<Text>();t.font=bold&&BoldFont!=null?BoldFont:Font;t.text=text;t.fontSize=size;t.color=c;t.alignment=align;t.fontStyle=FontStyle.Normal;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;return t;}
        public static LineIcon Icon(Transform p,string kind,Color c,float x,float y,float size){var r=Rect(kind,p);At(r,x,y,size,size);var g=r.gameObject.AddComponent<LineIcon>();g.kind=kind;g.color=c;g.thickness=size/13;g.raycastTarget=false;return g;}
        public static Button Button(Transform p,string text,Color bg,Color fg,Action action,int size=30){var panel=Panel(p,"Button "+text,bg,24);panel.raycastTarget=true;var b=panel.gameObject.AddComponent<Button>();b.targetGraphic=panel;b.colors=new ColorBlock{normalColor=Color.white,highlightedColor=Color.white,pressedColor=new Color(.75f,.8f,.85f),selectedColor=Color.white,disabledColor=Color.gray,colorMultiplier=1,fadeDuration=.1f};b.onClick.AddListener(()=>action?.Invoke());var t=Label(b.transform,text,size,fg,TextAnchor.MiddleCenter,false);Fill(t.rectTransform,12,2,12,2);return b;}
        public static void Height(Transform r,float h){var e=r.gameObject.AddComponent<LayoutElement>();e.minHeight=e.preferredHeight=h;e.flexibleHeight=0;}
        public static RectTransform Item(Transform p,float h){var r=Rect("Item",p);Height(r,h);return r;}
        public static RectTransform Stack(Transform p,float spacing=20,int pad=0){var r=Rect("Stack",p);var v=r.gameObject.AddComponent<VerticalLayoutGroup>();v.padding=new RectOffset(pad,pad,pad,pad);v.spacing=spacing;v.childControlWidth=true;v.childControlHeight=true;v.childForceExpandWidth=true;v.childForceExpandHeight=false;return r;}
        public static RectTransform Scroll(Transform p,float top,float bottom){var r=Rect("Scroll",p);Fill(r,0,top,0,bottom);r.gameObject.AddComponent<Image>().color=new Color(0,0,0,0);r.gameObject.AddComponent<RectMask2D>();var s=r.gameObject.AddComponent<ScrollRect>();s.horizontal=false;s.movementType=ScrollRect.MovementType.Clamped;s.scrollSensitivity=65;s.viewport=r;var content=Stack(r,24,36);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;s.content=content;return content;}
        public static InputField Input(Transform p,string placeholder,Action<string> changed){var bg=Panel(p,"Search",Surface,24);bg.raycastTarget=true;var field=bg.gameObject.AddComponent<InputField>();field.targetGraphic=bg;var t=Label(bg.transform,"",32,White,TextAnchor.MiddleLeft);Fill(t.rectTransform,76,0,20,0);var ph=Label(bg.transform,placeholder,30,Muted,TextAnchor.MiddleLeft);Fill(ph.rectTransform,76,0,20,0);field.textComponent=t;field.placeholder=ph;field.caretColor=Lime;field.onEndEdit.AddListener(s=>changed(s));Icon(bg.transform,"search",Muted,26,25,34);return field;}
        public static Color CategoryColor(string cat){return cat=="美食"?Hex("FFB35C"):cat=="文藝"?Pink:cat=="戶外"?Lime:cat=="體驗"?Cyan:Hex("A899FF");}
        public static string CategoryIcon(string cat){return cat=="美食"?"food":cat=="文藝"?"art":cat=="戶外"?"leaf":cat=="體驗"?"game":"heart";}
    }
}

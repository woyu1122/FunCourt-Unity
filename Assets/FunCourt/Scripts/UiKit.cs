using System;
using UnityEngine;
using UnityEngine.UI;
namespace FunCourt
{
    public static class UI
    {
        public static readonly Color Bg=Hex("04101C"),Surface=Hex("0B1C2D"),Card=Hex("132940"),Line=Hex("24364A"),White=Hex("F2F6FA"),Muted=Hex("C6D6E8"),Lime=Hex("DEFF32"),Pink=Hex("FF278E"),Cyan=Hex("48E4E1");
        // Roles stay consistent across categories and over light or dark photography.
        public static readonly Color DistanceText=Hex("72EAFF"), FeeText=Hex("FFE4A3"),
            OnPaper=Hex("384C64"), Paper=Hex("F4F7FC"), SearchPaper=Hex("F0F4FB"),
            Attention=Hex("FF72AE"), TitleInk=Hex("102239");
        public static Font Font,BoldFont;
        public static Color Hex(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
        public static RectTransform Rect(string name,Transform parent){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);return (RectTransform)g.transform;}
        public static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        public static void Fill(RectTransform r,float left=0,float top=0,float right=0,float bottom=0){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(left,bottom);r.offsetMax=new Vector2(-right,-top);}
        public static RoundedPanel Panel(Transform p,string name,Color c,float radius=24){var r=Rect(name,p);var g=r.gameObject.AddComponent<RoundedPanel>();g.color=c;g.radius=radius;g.raycastTarget=false;return g;}
        public static Text Label(Transform p,string text,int size,Color c,TextAnchor align=TextAnchor.UpperLeft,bool bold=false){var r=Rect(text.Length>24?text.Substring(0,24):text,p);var t=r.gameObject.AddComponent<Text>();t.font=bold&&BoldFont!=null?BoldFont:Font;t.text=text;t.fontSize=size;t.color=c;t.alignment=align;t.fontStyle=FontStyle.Normal;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;return t;}
        public static LineIcon Icon(Transform p,string kind,Color c,float x,float y,float size){var r=Rect(kind,p);At(r,x,y,size,size);var g=r.gameObject.AddComponent<LineIcon>();g.kind=kind;g.color=c;g.thickness=size/13;g.raycastTarget=false;return g;}
        public static Button Button(Transform p,string text,Color bg,Color fg,Action action,int size=30){var panel=Panel(p,"Button "+text,bg,24);panel.raycastTarget=true;var b=panel.gameObject.AddComponent<Button>();b.targetGraphic=panel;b.colors=new ColorBlock{normalColor=Color.white,highlightedColor=Color.white,pressedColor=new Color(.92f,.94f,.97f),selectedColor=Color.white,disabledColor=Color.gray,colorMultiplier=1,fadeDuration=.1f};b.onClick.AddListener(()=>action?.Invoke());if(string.IsNullOrEmpty(text))return b;var t=Label(b.transform,text,size,fg,TextAnchor.MiddleCenter,false);Fill(t.rectTransform,12,2,12,2);return b;}
        public static void Height(Transform r,float h){var e=r.gameObject.AddComponent<LayoutElement>();e.minHeight=e.preferredHeight=h;e.flexibleHeight=0;}
        public static RectTransform Item(Transform p,float h){var r=Rect("Item",p);Height(r,h);return r;}
        public static RectTransform Stack(Transform p,float spacing=20,int pad=0){var r=Rect("Stack",p);var v=r.gameObject.AddComponent<VerticalLayoutGroup>();v.padding=new RectOffset(pad,pad,pad,pad);v.spacing=spacing;v.childControlWidth=true;v.childControlHeight=true;v.childForceExpandWidth=true;v.childForceExpandHeight=false;return r;}
        public static RectTransform Scroll(Transform p,float top,float bottom){var r=Rect("Scroll",p);Fill(r,0,top,0,bottom);r.gameObject.AddComponent<Image>().color=new Color(0,0,0,0);r.gameObject.AddComponent<RectMask2D>();var s=r.gameObject.AddComponent<ScrollRect>();s.horizontal=false;s.movementType=ScrollRect.MovementType.Clamped;s.scrollSensitivity=65;s.viewport=r;var content=Stack(r,24,36);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;s.content=content;return content;}
        public static InputField Input(Transform p,string placeholder,Action<string> changed){var bg=Panel(p,"Search",Surface,24);bg.raycastTarget=true;var field=bg.gameObject.AddComponent<InputField>();field.targetGraphic=bg;var t=Label(bg.transform,"",32,White,TextAnchor.MiddleLeft);Fill(t.rectTransform,76,0,20,0);var ph=Label(bg.transform,placeholder,30,Muted,TextAnchor.MiddleLeft);Fill(ph.rectTransform,76,0,20,0);field.textComponent=t;field.placeholder=ph;field.caretColor=Lime;field.onEndEdit.AddListener(s=>changed(s));Icon(bg.transform,"search",Muted,26,25,34);return field;}
        public static Color CategoryColor(string cat){return cat=="美食"?Hex("FFB35C"):cat=="文藝"?DistanceText:cat=="戶外"?Lime:cat=="體驗"?Cyan:Hex("A899FF");}
        public static string CategoryIcon(string cat){return cat=="美食"?"food":cat=="文藝"?"art":cat=="戶外"?"leaf":cat=="體驗"?"game":"heart";}
    }
}

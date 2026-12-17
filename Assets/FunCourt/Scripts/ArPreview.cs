#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;

namespace FunCourt
{
    // An explicit editor simulation. It never starts XR, requests a camera,
    // writes visit data or publishes media. The model is the mobile one.
    public partial class ArVisitController
    {
        Transform card;
        Text toggleLabel;
        bool inFrame;
        float slide, rotationGoal, angle;

        Transform Part(Transform parent,PrimitiveType kind,Vector3 position,Vector3 scale,Color color)
        {
            var g=GameObject.CreatePrimitive(kind);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localScale=scale;
            var renderer=g.GetComponent<Renderer>();
            renderer.sharedMaterial=Resources.Load<Material>("BadgeMaterial");
            var props=new MaterialPropertyBlock();
            props.SetColor("_BaseColor",color);
            renderer.SetPropertyBlock(props);
            return g.transform;
        }
        void PreviewControls(Transform bar)
        {
            var toggle = UI.Button(bar,"移開圖卡",UI.Cyan,UI.Bg,()=>{
                inFrame=!inFrame;
                toggleLabel.text=inFrame?"移開圖卡":"放回圖卡";
            },32);
            toggleLabel=toggle.GetComponentInChildren<Text>();
            toggleLabel.font=UI.BoldFont;
            UI.At((RectTransform)toggle.transform,20,22,336,96);
            var rotate=UI.Button(bar,"旋轉圖卡",UI.Card,UI.White,()=>rotationGoal+=60,31);
            UI.At((RectTransform)rotate.transform,375,22,315,96);
            var done=UI.Button(bar,"結束預覽",UI.Card,UI.White,End,31);
            UI.At((RectTransform)done.transform,710,22,290,96);
        }

        void StartPreview()
        {
            root=new GameObject("AR Visit • Unity Preview");
            var cam=new GameObject("Preview Camera").AddComponent<Camera>();
            cam.transform.SetParent(root.transform,false);
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=UI.Bg;
            cam.depth=12;
            cam.nearClipPlane=.01f; cam.farClipPlane=2;
            cam.orthographic=true;
            cam.orthographicSize=.179f/Mathf.Max(.36f,cam.aspect);
            cam.transform.position=new Vector3(0,.378f,-.45f);
            cam.transform.LookAt(new Vector3(0,.033f,0));

            card=new GameObject("VisitTarget • 18 cm").transform;
            card.SetParent(root.transform,false);
            var sheet=Part(card,PrimitiveType.Quad,Vector3.zero,new Vector3(.18f,.225f,1),Color.white);
            sheet.localRotation=Quaternion.Euler(90,0,0);
            var block=new MaterialPropertyBlock();
            block.SetTexture("_BaseMap",Resources.Load<Texture2D>("VisitTarget"));
            block.SetColor("_BaseColor",Color.white);
            sheet.GetComponent<Renderer>().SetPropertyBlock(block);
            Part(card,PrimitiveType.Cube,new Vector3(0,-.002f,0),new Vector3(.182f,.003f,.227f),UI.White);
            Part(card,PrimitiveType.Cube,new Vector3(0,-.005f,0),new Vector3(.186f,.003f,.231f),UI.Cyan);
            // Fine perspective grid, behind the card.
            for(int i=-12; i<=12; ++i)
            {
                Color line=UI.Hex("12283C");
                Part(root.transform,PrimitiveType.Cube,new Vector3(i*.045f,-.012f,0),new Vector3(.00042f,.0002f,1.18f),line);
                Part(root.transform,PrimitiveType.Cube,new Vector3(0,-.012f,i*.045f),new Vector3(1.18f,.0002f,.00042f),line);
            }
            slide=1; inFrame=true; rotationGoal=angle=-12;
            PreviewFrame();
        }

        void PreviewFrame()
        {
            slide=Mathf.MoveTowards(slide,inFrame?0:1,Time.unscaledDeltaTime*1.42f);
            angle=Mathf.MoveTowards(angle,rotationGoal,Time.unscaledDeltaTime*90);
            card.localPosition=Vector3.left*(.29f*Mathf.SmoothStep(0,1,slide));
            card.localRotation=Quaternion.Euler(0,angle,0);
            bool tracked=slide<.025f;
            ShowBadge(tracked?card:null);
            status.text=tracked?"圖卡已對準  ·  3D 徽章跟著圖卡移動\n試試旋轉或移開圖卡":"圖卡離開畫面  ·  徽章已隱藏\n放回圖卡，徽章就會再次出現";
        }
    }
}
#endif


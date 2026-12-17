using System;
using UnityEngine;
using UnityEngine.UI;
namespace FunCourt
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class HorizontalFade:MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper v){v.Clear();var r=rectTransform.rect;var clear=color;clear.a=0;v.AddVert(new Vector3(r.xMin,r.yMin),color,Vector2.zero);v.AddVert(new Vector3(r.xMin,r.yMax),color,Vector2.zero);v.AddVert(new Vector3(r.xMax,r.yMax),clear,Vector2.zero);v.AddVert(new Vector3(r.xMax,r.yMin),clear,Vector2.zero);v.AddTriangle(0,1,2);v.AddTriangle(0,2,3);}
    }
}

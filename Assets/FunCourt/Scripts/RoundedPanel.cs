using System;
using UnityEngine;
using UnityEngine.UI;
namespace FunCourt
{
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
}

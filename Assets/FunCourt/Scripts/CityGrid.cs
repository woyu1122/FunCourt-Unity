using UnityEngine;
using UnityEngine.UI;

namespace FunCourt
{
    // Decorative illustration for the explore banner only. Real map uses RoadMap.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CityGrid : MaskableGraphic
    {
        VertexHelper mesh;
        Vector2 Point(float x,float y)
        {
            var r=rectTransform.rect;
            return new Vector2(r.xMin+x*r.width/1008f,r.yMax-y*r.height/426f);
        }
        void Line(Vector2 a,Vector2 b,float width,Color tint)
        {
            var p=Point(a.x,a.y); var q=Point(b.x,b.y);
            var n=new Vector2(q.y-p.y,p.x-q.x).normalized*width*.5f;
            int k=mesh.currentVertCount;
            mesh.AddVert(p+n,tint,Vector2.zero);mesh.AddVert(q+n,tint,Vector2.zero);
            mesh.AddVert(q-n,tint,Vector2.zero);mesh.AddVert(p-n,tint,Vector2.zero);
            mesh.AddTriangle(k,k+1,k+2);mesh.AddTriangle(k,k+2,k+3);
        }
        void Route(float width,Color tint,params Vector2[] nodes)
        {
            for(int i=1;i<nodes.Length;i++)Line(nodes[i-1],nodes[i],width,tint);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh=vh;vh.Clear();
            var street=UI.Hex("19344C");var road=UI.Hex("31516C");
            Line(new Vector2(480,200),new Vector2(1050,200),640,UI.Hex("0C2139"));
            for(int j=-4;j<17;j++)
            {
                var p=new Vector2(360+j*60, -85);
                Line(p,p+new Vector2(-208,630),j%5==1?7:2,street);
                p=new Vector2(200,j*43-90);
                Line(p,p+new Vector2(920,305),j%3==1?6:2,street);
            }
            for(int i=0;i<45;i++){
                int a=i%9,b=i/9;
                Vector2 p=new Vector2(370+a*60-b*28,12+a*20+b*80);
                if(i%7==0 || i%5==0)Line(p,p+new Vector2(39,13),30,UI.Hex("103C40"));
            }
            Route(28,UI.Hex("0C4264"),new Vector2(984,-30),new Vector2(942,80),new Vector2(794,164),new Vector2(779,258),new Vector2(647,384),new Vector2(631,475));
            Route(9,road,new Vector2(300,225),new Vector2(498,289),new Vector2(643,259),new Vector2(1080,403));
            Route(8,road,new Vector2(550,-25),new Vector2(526,55),new Vector2(780,139),new Vector2(1040,95));
            Route(7,road,new Vector2(960,470),new Vector2(762,320),new Vector2(695,298),new Vector2(800,-20));
            Route(5,road,new Vector2(369,478),new Vector2(510,261),new Vector2(590,-20));
            var neon=UI.Hex("29DCF1");
            Vector2[] path={new Vector2(569,299),new Vector2(640,275),new Vector2(703,296),new Vector2(746,151),new Vector2(877,124)};
            Route(15,new Color(.06f,.82f,1,.17f),path);
            Route(4,neon,path);
        }
    }
}

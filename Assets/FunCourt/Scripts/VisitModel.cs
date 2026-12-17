using System.Collections.Generic;
using UnityEngine;
using static FunCourt.UI;

namespace FunCourt
{
    // Distances are in metres. All decoration shares two meshes and one material.
    public sealed class VisitModel : MonoBehaviour
    {
        Material metal;
        Mesh platform, pin;
        Transform floating;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, float glow=0)
        {
            int n=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);
            var paint=QualitySettings.activeColorSpace==ColorSpace.Linear?color.linear:color;
            paint.a=glow;
            colors.Add(paint);colors.Add(paint);colors.Add(paint);
            triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
        }

        // Clockwise contours. Join the matching edges of two rings.
        void Strip(Vector3[] a,Vector3[] b,Color ink,float glow=0)
        {
            for(int i=0;i<a.Length;i++)
            {
                int j=(i+1)%a.Length;
                Tri(a[i],a[j],b[i],ink,glow);
                Tri(b[i],a[j],b[j],ink,glow);
            }
        }
        void Cap(Vector3[] ring,Vector3 centre,Color ink,float glow=0)
        {
            for(int i=0;i<ring.Length;i++)
                Tri(centre,ring[i],ring[(i+1)%ring.Length],ink,glow);
        }
        static Vector3[] Ring(float r,float h,bool vertical=false,bool drop=false)
        {
            var result=new Vector3[72];
            for(int i=0;i<result.Length;i++)
            {
                float a=Mathf.PI*2*i/result.Length;
                float x=r*Mathf.Sin(a),y=r*Mathf.Cos(a);
                if(drop && y<-.5f*r)y=-.5f*r-(.8660254f*r-Mathf.Abs(x))*1.60f;
                result[i]=vertical?new Vector3(x,y,h):new Vector3(x,h,-y);
            }
            return result;
        }
        void Spark(float x,float y,float size,float z,Color color)
        {
            var edge=new Vector3[8];
            for(int i=0;i<8;i++)
            {
                float r=size*(i%2==0?1:.38f);
                edge[i]=new Vector3(x+.86f*r*Mathf.Sin(i*Mathf.PI/4),y+r*Mathf.Cos(i*Mathf.PI/4),z);
            }
            Cap(edge,new Vector3(x,y,z-.0035f),color,.64f);
        }
        Mesh Finish(GameObject target,string label)
        {
            var mesh=new Mesh{name=label};
            mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetColors(colors);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            target.AddComponent<MeshFilter>().sharedMesh=mesh;
            target.AddComponent<MeshRenderer>().sharedMaterial=metal;
            vertices.Clear();colors.Clear();triangles.Clear();
            return mesh;
        }
        public void Build()
        {
            metal=new Material(Resources.Load<Shader>("VisitMetal"));
            var deep=Hex("07162C");var blue=Hex("125175");var teal=Hex("0785A1");
            var a=Ring(.059f,.001f);var b=Ring(.064f,.004f);
            var c=Ring(.064f,.011f);var d=Ring(.061f,.014f);
            Strip(a,b,teal);Strip(b,c,deep);Strip(c,d,teal);
            Strip(Ring(.0642f,.005f),Ring(.0642f,.007f),Cyan,1);
            Strip(d,Ring(.058f,.014f),Cyan,1);
            Strip(Ring(.058f,.014f),Ring(.051f,.014f),deep);
            Strip(Ring(.051f,.014f),Ring(.0495f,.014f),blue);
            Cap(Ring(.0495f,.014f),Vector3.up*.014f,deep);
            Strip(Ring(.024f,.0143f),Ring(.022f,.0143f),Cyan,.90f);
            Strip(Ring(.011f,.0144f),Ring(.007f,.0144f),Lime,.95f);
            for(int i=0;i<12;i++)
            {
                Vector3 Tick(float angle,float length)=>new Vector3(Mathf.Sin(angle)*length,.0145f,Mathf.Cos(angle)*length);
                float t=i*Mathf.PI/6;
                Tri(Tick(t-.041f,.056f),Tick(t+.041f,.056f),Tick(t,.051f),i%3==0?Lime:Cyan,.97f);
            }
            platform=Finish(gameObject,"Visit • Locator");
            floating=new GameObject("Floating Pin").transform;
            floating.SetParent(transform,false);
            // Double-sided pin and inset sparkle. The card can be approached from either side.
            var front=Ring(.043f,-.009f,true,true);var back=Ring(.043f,.009f,true,true);
            Strip(front,back,Hex("769918"));
            for(int k=-1;k<=1;k+=2)
            {
                var bevel=Ring(.039f,k*.013f,true,true);
                var hole=Ring(.025f,k*.013f,true);
                var inner=Ring(.022f,k*.010f,true);
                Strip(k<0?front:back,bevel,Hex("F2FF96"),.18f);
                Strip(bevel,hole,Lime,.62f);
                Strip(hole,inner,Hex("425227"));
                Cap(inner,Vector3.forward*k*.010f,deep);
                Spark(0,0,.017f,k*.014f,k<0?Cyan:Lime);
            }
            Spark(-.059f,.018f,.011f,0,Cyan);
            Spark(.053f,.035f,.013f,0,Pink);
            Spark(.066f,.015f,.006f,0,White);
            pin=Finish(floating.gameObject,"Visit • Pin and stars");
            Pose(0);
        }
        public void Pose(float t)
        {
            floating.localPosition=Vector3.up*(.107f+.004f*Mathf.Sin(t*3.4f));
            floating.localRotation=Quaternion.Euler(13,Mathf.Sin(t*1.1f)*19,0);
        }
        void OnDestroy()
        {
            if(platform)Destroy(platform);
            if(pin)Destroy(pin);
            if(metal)Destroy(metal);
        }
    }
}

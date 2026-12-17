using System;
using UnityEngine;
using UnityEngine.UI;
namespace FunCourt
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class LineIcon : MaskableGraphic
    {
        public string kind="pin";public float thickness=2.5f;
        VertexHelper v;
        Vector2 P(float x,float y){var r=rectTransform.rect;return new Vector2(r.xMin+x*r.width/24,r.yMax-y*r.height/24);}
        void L(float x,float y,float a,float b){var p=P(x,y);var q=P(a,b);var d=(q-p).normalized;p-=d*thickness*.32f;q+=d*thickness*.32f;var n=new Vector2(-d.y,d.x)*thickness/2;int i=v.currentVertCount;v.AddVert(p+n,color,Vector2.zero);v.AddVert(q+n,color,Vector2.zero);v.AddVert(q-n,color,Vector2.zero);v.AddVert(p-n,color,Vector2.zero);v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
        void C(float x,float y,float r){for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;L(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,x+Mathf.Cos(b)*r,y+Mathf.Sin(b)*r);}}
        protected override void OnPopulateMesh(VertexHelper vh){v=vh;v.Clear();switch(kind){
            case "bookmark":L(5,3,19,3);L(19,3,19,21);L(19,21,12,16);L(12,16,5,21);L(5,21,5,3);break;
            case "down":L(5,9,12,16);L(12,16,19,9);break;
            case "spark":L(12,1,15,9);L(15,9,23,12);L(23,12,15,15);L(15,15,12,23);L(12,23,9,15);L(9,15,1,12);L(1,12,9,9);L(9,9,12,1);break;
            case "grid":for(int x=4;x<17;x+=10)for(int y=4;y<17;y+=10){L(x,y,x+6,y);L(x+6,y,x+6,y+6);L(x+6,y+6,x,y+6);L(x,y+6,x,y);}break;
            case "aim":C(12,12,7);C(12,12,2.5f);L(12,1,12,5);L(12,19,12,23);L(1,12,5,12);L(19,12,23,12);break;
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
}

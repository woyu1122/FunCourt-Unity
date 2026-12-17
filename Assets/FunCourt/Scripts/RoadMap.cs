using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace FunCourt {
    // Web Mercator raster map. Fetch only tiles intersecting the visible viewport.
    public class RoadMap:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IScrollHandler {
        const float Tile=384,Width=1008,Height=1050;
        double centreX,centreY,homeLat,homeLon;int zoom=16;RectTransform tiles,pins;Text notice;List<Place> places;Action<Place> select;Vector2 drag;bool dragging;UnityWebRequest request;
        readonly List<Texture2D> textures=new List<Texture2D>();readonly List<GameObject> transient=new List<GameObject>();
        public static Vector2 TileCoordinate(double latitude,double longitude,int z){double n=Math.Pow(2,z);double lat=Math.Max(-85.05112878,Math.Min(85.05112878,latitude))*Math.PI/180;return new Vector2((float)((longitude+180)/360*n),(float)((1-Math.Log(Math.Tan(lat)+1/Math.Cos(lat))/Math.PI)/2*n));}
        public void Init(double lat,double lon,List<Place> list,Action<Place> onSelect){homeLat=lat;homeLon=lon;places=list;select=onSelect;var p=TileCoordinate(lat,lon,zoom);centreX=p.x;centreY=p.y;gameObject.AddComponent<RectMask2D>();GetComponent<RoundedPanel>().raycastTarget=true;tiles=UI.Rect("Road Tiles",transform);UI.Fill(tiles);pins=UI.Rect("Place Pins",transform);UI.Fill(pins);
            var credit=UI.Button(transform,"© OpenStreetMap contributors",new Color(1,1,1,.94f),UI.Bg,()=>Application.OpenURL("https://www.openstreetmap.org/copyright"),20);UI.At((RectTransform)credit.transform,400,Height-52,590,44);
            var plus=UI.Button(transform,"+",Color.white,new Color(.35f,.37f,.63f),()=>ChangeZoom(1),48);UI.At((RectTransform)plus.transform,900,22,86,88);var minus=UI.Button(transform,"−",Color.white,new Color(.35f,.37f,.63f),()=>ChangeZoom(-1),48);UI.At((RectTransform)minus.transform,900,120,86,88);var reset=UI.Button(transform,"",Color.white,new Color(.35f,.37f,.63f),Recenter);UI.At((RectTransform)reset.transform,900,218,86,88);UI.Icon(reset.transform,"pin",UI.Cyan,20,20,46);
            notice=UI.Label(transform,"正在載入道路…",24,UI.Bg,TextAnchor.MiddleCenter);UI.At(notice.rectTransform,20,16,850,65);Draw();
        }
        void Recenter(){var p=TileCoordinate(homeLat,homeLon,zoom);centreX=p.x;centreY=p.y;Draw();}
        void ChangeZoom(int amount){int next=Mathf.Clamp(zoom+amount,11,18);if(next==zoom)return;double scale=Math.Pow(2,next-zoom);centreX*=scale;centreY*=scale;zoom=next;Draw();}
        void Clear(){StopAllCoroutines();if(request!=null){request.Abort();request.Dispose();request=null;}foreach(var g in transient)if(g!=null)Destroy(g);transient.Clear();foreach(var tex in textures)if(tex!=null)Destroy(tex);textures.Clear();}
        void Draw(){Clear();tiles.anchoredPosition=pins.anchoredPosition=Vector2.zero;notice.text="正在載入道路…";var queue=new List<Tuple<int,int,RawImage>>();int count=1<<zoom;int left=(int)Math.Floor(centreX-Width/2/Tile),right=(int)Math.Floor(centreX+Width/2/Tile),top=(int)Math.Floor(centreY-Height/2/Tile),bottom=(int)Math.Floor(centreY+Height/2/Tile);
            for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){if(y<0||y>=count)continue;var r=UI.Rect("Tile",tiles);UI.At(r,(float)((x-centreX)*Tile+Width/2),(float)((y-centreY)*Tile+Height/2),Tile+.5f,Tile+.5f);var image=r.gameObject.AddComponent<RawImage>();image.color=new Color(.85f,.88f,.89f);image.raycastTarget=false;transient.Add(r.gameObject);queue.Add(Tuple.Create((x%count+count)%count,y,image));}
            var centre=UI.Rect("Search Centre",pins);UI.At(centre,(float)((TileCoordinate(homeLat,homeLon,zoom).x-centreX)*Tile+Width/2 )-30,(float)((TileCoordinate(homeLat,homeLon,zoom).y-centreY)*Tile+Height/2)-30,60,60);var dot=centre.gameObject.AddComponent<RoundedPanel>();dot.radius=30;dot.color=UI.Cyan;dot.raycastTarget=false;transient.Add(centre.gameObject);
            var groups=new List<List<Place>>();var positions=new List<Vector2>();foreach(var p in places){var t=TileCoordinate(p.latitude,p.longitude,zoom);var pos=new Vector2((float)((t.x-centreX)*Tile+Width/2),(float)((t.y-centreY)*Tile+Height/2));if(pos.x<0||pos.x>Width||pos.y<0||pos.y>Height-65)continue;int found=positions.FindIndex(q=>Vector2.Distance(q,pos)<70);if(found>=0)groups[found].Add(p);else{groups.Add(new List<Place>{p});positions.Add(pos);}}
            for(int i=0;i<groups.Count;i++){var group=groups[i];var pos=positions[i];var p=group[0];bool cluster=group.Count>1;int number=places.IndexOf(p)+1;var b=UI.Button(pins,cluster?group.Count+"點":number.ToString("00"),cluster?UI.Surface:UI.CategoryColor(p.category),cluster?UI.White:UI.Bg,()=>{if(cluster){var t=TileCoordinate(p.latitude,p.longitude,zoom);centreX=t.x;centreY=t.y;ChangeZoom(1);}else select(p);},23);UI.At((RectTransform)b.transform,pos.x-35,pos.y-35,72,72);if(!cluster){var photo=PlacePhoto.Create(b.transform,p,5,5,62,62,31);var n=UI.Panel(b.transform,"Number",Color.white,12);UI.At(n.rectTransform,42,44,38,31);UI.Fill(UI.Label(n.transform,number.ToString("00"),18,UI.Bg,TextAnchor.MiddleCenter).rectTransform);}transient.Add(b.gameObject);}
            StartCoroutine(Load(queue));
        }
        IEnumerator Load(List<Tuple<int,int,RawImage>> queue){string cache=Path.Combine(Application.temporaryCachePath,"osm-tiles");Directory.CreateDirectory(cache);bool failed=false;foreach(var item in queue){string file=Path.Combine(cache,zoom+"_"+item.Item1+"_"+item.Item2+".png");byte[] bytes=null;if(File.Exists(file)&&DateTime.UtcNow-File.GetLastWriteTimeUtc(file)<TimeSpan.FromDays(7)){try{bytes=File.ReadAllBytes(file);}catch(IOException){}}
                if(bytes==null){request=UnityWebRequest.Get("https://tile.openstreetmap.org/"+zoom+"/"+item.Item1+"/"+item.Item2+".png");request.SetRequestHeader("User-Agent","FunCourtUniversityMVP/0.1 (Unity Android; tw.funcourt.explore)");request.timeout=12;yield return request.SendWebRequest();if(request.result==UnityWebRequest.Result.Success){bytes=request.downloadHandler.data;try{File.WriteAllBytes(file,bytes);}catch(IOException){}}else failed=true;request.Dispose();request=null;}
                if(bytes!=null&&item.Item3!=null){var tex=new Texture2D(2,2,TextureFormat.RGB24,false);if(ImageConversion.LoadImage(tex,bytes)){tex.wrapMode=TextureWrapMode.Clamp;item.Item3.texture=tex;item.Item3.color=Color.white;textures.Add(tex);}else{Destroy(tex);failed=true;}}}
            notice.text=failed?"部分道路載入失敗，請確認網路後重新開啟附近頁。":"";
        }
        static void Soften(Texture2D tex){var pixels=tex.GetPixels32();for(int i=0;i<pixels.Length;i++){var p=pixels[i];float grey=(p.r*.299f+p.g*.587f+p.b*.114f);float saturation=.26f;float white=.26f;pixels[i]=new Color32((byte)Mathf.Lerp(grey+(p.r-grey)*saturation,255,white),(byte)Mathf.Lerp(grey+(p.g-grey)*saturation,255,white),(byte)Mathf.Lerp(grey+(p.b-grey)*saturation,255,white),255);}tex.SetPixels32(pixels);tex.Apply(false,false);}
        public void OnBeginDrag(PointerEventData e){drag=Vector2.zero;dragging=true;}
        public void OnDrag(PointerEventData e){float scale=GetComponentInParent<Canvas>().scaleFactor;drag+=e.delta/scale;tiles.anchoredPosition=pins.anchoredPosition=drag;}
        public void OnEndDrag(PointerEventData e){if(!dragging)return;dragging=false;centreX-=drag.x/Tile;centreY+=drag.y/Tile;int n=1<<zoom;centreX=(centreX%n+n)%n;centreY=Math.Max(0,Math.Min(n,centreY));Draw();}
        public void OnScroll(PointerEventData e){if(Mathf.Abs(e.scrollDelta.y)>0)ChangeZoom(e.scrollDelta.y>0?1:-1);}
        void OnDisable(){Clear();}
    }
}

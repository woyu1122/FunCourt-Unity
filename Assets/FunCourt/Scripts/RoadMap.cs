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
        double centreX,centreY,homeLat,homeLon;int zoom=15;RectTransform tiles,pins;Text notice;List<Place> places;Action<Place> select;Vector2 drag;bool dragging;UnityWebRequest request;
        readonly List<Texture2D> textures=new List<Texture2D>();readonly List<GameObject> transient=new List<GameObject>();
        public static Vector2 TileCoordinate(double latitude,double longitude,int z){double n=Math.Pow(2,z);double lat=Math.Max(-85.05112878,Math.Min(85.05112878,latitude))*Math.PI/180;return new Vector2((float)((longitude+180)/360*n),(float)((1-Math.Log(Math.Tan(lat)+1/Math.Cos(lat))/Math.PI)/2*n));}
        public void Init(double lat,double lon,List<Place> list,Action<Place> onSelect){homeLat=lat;homeLon=lon;places=list;select=onSelect;var p=TileCoordinate(lat,lon,zoom);centreX=p.x;centreY=p.y;gameObject.AddComponent<RectMask2D>();GetComponent<RoundedPanel>().raycastTarget=true;tiles=UI.Rect("Road Tiles",transform);UI.Fill(tiles);pins=UI.Rect("Place Pins",transform);UI.Fill(pins);
            var credit=UI.Button(transform,"© OpenStreetMap contributors",UI.SearchPaper,UI.Bg,()=>Application.OpenURL("https://www.openstreetmap.org/copyright"),20);UI.At((RectTransform)credit.transform,400,Height-52,590,44);
            var plus=UI.Button(transform,"+",Color.white,UI.OnPaper,()=>ChangeZoom(1),48);UI.At((RectTransform)plus.transform,900,22,86,88);var minus=UI.Button(transform,"−",Color.white,UI.OnPaper,()=>ChangeZoom(-1),48);UI.At((RectTransform)minus.transform,900,120,86,88);var reset=UI.Button(transform,"",Color.white,UI.OnPaper,Recenter);UI.At((RectTransform)reset.transform,900,218,86,88);UI.Icon(reset.transform,"aim",UI.Hex("4655AA"),20,20,46);
            var noticeBox=UI.Panel(transform,"Map status",UI.Surface,28);UI.At(noticeBox.rectTransform,20,16,665,70);
            notice=UI.Label(noticeBox.transform,"正在載入道路…",27,UI.White,TextAnchor.MiddleCenter);UI.Fill(notice.rectTransform,12,0,12,0);Draw();
        }
        void Recenter(){var p=TileCoordinate(homeLat,homeLon,zoom);centreX=p.x;centreY=p.y;Draw();}
        void ChangeZoom(int amount){int next=Mathf.Clamp(zoom+amount,11,18);if(next==zoom)return;double scale=Math.Pow(2,next-zoom);centreX*=scale;centreY*=scale;zoom=next;Draw();}
        void Clear(){StopAllCoroutines();if(request!=null){request.Abort();request.Dispose();request=null;}foreach(var g in transient)if(g!=null)Destroy(g);transient.Clear();foreach(var tex in textures)if(tex!=null)Destroy(tex);textures.Clear();}
        void Draw(){Clear();tiles.anchoredPosition=pins.anchoredPosition=Vector2.zero;notice.transform.parent.gameObject.SetActive(true);notice.text="正在載入道路…";var queue=new List<Tuple<int,int,RawImage>>();int count=1<<zoom;int left=(int)Math.Floor(centreX-Width/2/Tile),right=(int)Math.Floor(centreX+Width/2/Tile),top=(int)Math.Floor(centreY-Height/2/Tile),bottom=(int)Math.Floor(centreY+Height/2/Tile);
            for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){if(y<0||y>=count)continue;var r=UI.Rect("Tile",tiles);UI.At(r,(float)((x-centreX)*Tile+Width/2),(float)((y-centreY)*Tile+Height/2),Tile+.5f,Tile+.5f);var image=r.gameObject.AddComponent<RawImage>();image.color=new Color(.85f,.88f,.89f);image.raycastTarget=false;transient.Add(r.gameObject);queue.Add(Tuple.Create((x%count+count)%count,y,image));}
            var centre=UI.Rect("Search Centre",pins);UI.At(centre,(float)((TileCoordinate(homeLat,homeLon,zoom).x-centreX)*Tile+Width/2 )-30,(float)((TileCoordinate(homeLat,homeLon,zoom).y-centreY)*Tile+Height/2)-30,60,60);var glow=UI.Panel(centre,"Range",new Color(.14f,.42f,1,.22f),110);UI.At(glow.rectTransform,-58,-58,176,176);
            var dot=centre.gameObject.AddComponent<RoundedPanel>();dot.radius=30;dot.color=Color.white;dot.raycastTarget=false;transient.Add(centre.gameObject);
            var origin=UI.Panel(centre,"Location",UI.Hex("1C65FC"),24);UI.At(origin.rectTransform,8,8,44,44);
            var groups=new List<List<Place>>();var positions=new List<Vector2>();foreach(var p in places){var t=TileCoordinate(p.latitude,p.longitude,zoom);var pos=new Vector2((float)((t.x-centreX)*Tile+Width/2),(float)((t.y-centreY)*Tile+Height/2));if(pos.x<32||pos.x>Width-32||pos.y<50||pos.y>Height-45)continue;int found=positions.FindIndex(q=>Vector2.Distance(q,pos)<102 && zoom<18);if(found>=0)groups[found].Add(p);else{groups.Add(new List<Place>{p});positions.Add(pos);}}
            for(int i=0;i<groups.Count;i++){var group=groups[i];var pos=positions[i];var p=group[0];bool cluster=group.Count>1;
                int number=places.IndexOf(p)+1;
                var b=UI.Button(pins,cluster?group.Count+" 點":"",cluster?UI.Surface:UI.CategoryColor(p.category),UI.White,()=>{
                    if(cluster){var t=TileCoordinate(p.latitude,p.longitude,zoom);centreX=t.x;centreY=t.y;ChangeZoom(1);}else select(p);
                },24);
                b.GetComponent<RoundedPanel>().radius=50;
                UI.At((RectTransform)b.transform,pos.x-48,pos.y-114,96,96);
                var tail=UI.Panel(b.transform,"Pin tail",cluster?UI.Surface:UI.CategoryColor(p.category),5);
                UI.At(tail.rectTransform,48,70,30,30);tail.rectTransform.localRotation=Quaternion.Euler(0,0,-45);
                if(!cluster){
                    PlacePhoto.Create(b.transform,p,7,7,82,82,41);
                    var n=UI.Panel(b.transform,"Number",UI.Bg,17);UI.At(n.rectTransform,65,53,49,36);
                    UI.Fill(UI.Label(n.transform,number.ToString("00"),20,UI.White,TextAnchor.MiddleCenter,true).rectTransform);
                    if(pos.y>162&&pos.x>140&&pos.x<774 && groups.Count<9 && !positions.Exists(q=>q.y<pos.y && q.y>pos.y-188 && Mathf.Abs(q.x-pos.x)<191)){
                        var width=Mathf.Clamp(p.name.Length*24+34,116,316);
                        var chip=UI.Panel(b.transform,"Place name",UI.Surface,20);
                        UI.At(chip.rectTransform,48-width*.5f,-55,width,49);
                        var lbl=UI.Label(chip.transform,p.name,24,UI.White,TextAnchor.MiddleCenter,true);
                        lbl.resizeTextForBestFit=true;lbl.resizeTextMinSize=17;lbl.resizeTextMaxSize=24;UI.Fill(lbl.rectTransform,4,0,4,0);
                    }
                }
                transient.Add(b.gameObject);}
            queue.Sort((a,b)=>((a.Item1+.5-centreX)*(a.Item1+.5-centreX)+(a.Item2+.5-centreY)*(a.Item2+.5-centreY)).CompareTo((b.Item1+.5-centreX)*(b.Item1+.5-centreX)+(b.Item2+.5-centreY)*(b.Item2+.5-centreY)));
            StartCoroutine(Load(queue));
        }
        IEnumerator Load(List<Tuple<int,int,RawImage>> queue){string cache=Path.Combine(Application.temporaryCachePath,"osm-tiles");Directory.CreateDirectory(cache);bool failed=false;foreach(var item in queue){string file=Path.Combine(cache,zoom+"_"+item.Item1+"_"+item.Item2+".png");byte[] bytes=null;if(File.Exists(file)&&DateTime.UtcNow-File.GetLastWriteTimeUtc(file)<TimeSpan.FromDays(7)){try{bytes=File.ReadAllBytes(file);}catch(IOException){}}
                if(bytes==null){request=UnityWebRequest.Get("https://tile.openstreetmap.org/"+zoom+"/"+item.Item1+"/"+item.Item2+".png");request.SetRequestHeader("User-Agent","FunCourtUniversityMVP/0.3.1 (Unity Android; tw.funcourt.explore)");request.timeout=7;yield return request.SendWebRequest();if(request.result==UnityWebRequest.Result.Success){bytes=request.downloadHandler.data;try{File.WriteAllBytes(file,bytes);}catch(IOException){}}else{
                        failed=true;
                        if(request.responseCode==429||request.responseCode==403||request.result==UnityWebRequest.Result.ConnectionError){
                            request.Dispose();request=null;notice.text="道路暫時無法載入，請稍後重試。";yield break;
                        }
                    }request.Dispose();request=null;}
                if(bytes!=null&&item.Item3!=null){var tex=new Texture2D(2,2,TextureFormat.RGB24,false);if(ImageConversion.LoadImage(tex,bytes,true)){tex.wrapMode=TextureWrapMode.Clamp;item.Item3.texture=tex;item.Item3.color=Color.white;textures.Add(tex);}else{Destroy(tex);failed=true;}}}
            notice.text=failed?"部分道路未載入，請確認網路。":"";notice.transform.parent.gameObject.SetActive(failed);
        }
        public void OnBeginDrag(PointerEventData e){drag=Vector2.zero;dragging=true;}
        public void OnDrag(PointerEventData e){float scale=GetComponentInParent<Canvas>().scaleFactor;drag+=e.delta/scale;tiles.anchoredPosition=pins.anchoredPosition=drag;}
        public void OnEndDrag(PointerEventData e){if(!dragging)return;dragging=false;centreX-=drag.x/Tile;centreY+=drag.y/Tile;int n=1<<zoom;centreX=(centreX%n+n)%n;centreY=Math.Max(0,Math.Min(n,centreY));Draw();}
        public void OnScroll(PointerEventData e){if(Mathf.Abs(e.scrollDelta.y)>0)ChangeZoom(e.scrollDelta.y>0?1:-1);}
        void OnDisable(){Clear();}
    }
}

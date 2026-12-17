using System;
using System.IO;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using FunCourt;
using FunCourt.Editor;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class PreviewRun
{
    const string key="FunCourt.QA030";
    static int ticks;
    static double started;
    static PreviewRun(){if(SessionState.GetBool(key,false))Wait();}
    static void Wait(){started=EditorApplication.timeSinceStartup;EditorApplication.update-=Ready;EditorApplication.update+=Ready;}
    public static void Start(){
        EditorSceneManager.OpenScene("Assets/FunCourt/Scenes/Main.unity");
        SessionState.SetBool(key,true);Wait();
        Debug.Log("QA start");
    }
    static bool requested=false;
    static void Ready(){
        if(!requested&&!EditorApplication.isPlayingOrWillChangePlaymode && EditorApplication.timeSinceStartup-started>3 && !EditorApplication.isCompiling && !EditorApplication.isUpdating){
            requested=true;Debug.Log("QA request");
            try{PreviewTools.Portrait(1080,2160);}catch(Exception error){Debug.LogError(error.Message);}
            EditorApplication.EnterPlaymode();
        }
        if(EditorApplication.timeSinceStartup-started>90){Quit(2);return;}
        if(!Application.isPlaying||++ticks<12||FunCourtApp.Instance==null)return;
        EditorApplication.update-=Ready;Debug.Log("QA running");
        var a=FunCourtApp.Instance;a.StartCoroutine(Guard(Environment.GetCommandLineArgs().Contains("-film")?Film(a):Run(a)));
    }
    static void Quit(int code){SessionState.SetBool(key,false);EditorApplication.Exit(code);}
    static IEnumerator Guard(IEnumerator task){
        while(true){
            object current;
            try{if(!task.MoveNext())break;current=task.Current;}
            catch(Exception ex){Debug.LogException(ex);Quit(1);yield break;}
            if(current is IEnumerator nested && !(current is CustomYieldInstruction)){
                yield return GuardStep(nested);
            }else yield return current;
        }
        Debug.Log("QA_PASS");Quit(0);
    }
    static IEnumerator GuardStep(IEnumerator task){
        while(true){
            object current;
            try{if(!task.MoveNext())break;current=task.Current;}
            catch(Exception ex){Debug.LogException(ex);Quit(1);yield break;}
            yield return current;
        }
    }
    static void Shot(string name){
        Directory.CreateDirectory("Builds/QA");
        var img=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes("Builds/QA/"+name+".png",img.EncodeToPNG());
        Debug.Log("SHOT "+name+" "+img.width+" x "+img.height);
        Object.Destroy(img);
    }
    static Button Find(string text){
        var b=Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(bt=>bt.GetComponentsInChildren<Text>().Any(t=>t.text==text));
        if(b==null)throw new Exception("Missing: "+text);
        return b;
    }
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Debug.Log("QA "+msg);}
    static int frame;
    static readonly WaitForEndOfFrame endFrame=new WaitForEndOfFrame();
    static FunCourtApp app;
    static string moviePath;
    static IEnumerator Record(int count){
        for(int i=0;i<count;i++){
            yield return endFrame;
            var img=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(moviePath+"/"+(frame++).ToString("D4")+".jpg",img.EncodeToJPG(94));
            Object.Destroy(img);
        }
    }
    static IEnumerator Tap(Button button,int hold=30){
        var r=(RectTransform)button.transform;var pos=(Vector2)r.TransformPoint(r.rect.center);
        var es=UnityEngine.EventSystems.EventSystem.current;
        var ev=new UnityEngine.EventSystems.PointerEventData(es){position=pos,button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};
        var results=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(ev,results);
        var hit=results.Count>0?results[0].gameObject.GetComponentInParent<Button>():null;
        if(hit!=button)throw new Exception("Hit test failed: "+button.name+" at "+pos+" hit "+(hit==null?"null":hit.name));
        var dot=UI.Panel(button.GetComponentInParent<Canvas>().rootCanvas.transform,"Touch",Color.white,65);
        var ring=UI.Icon(dot.transform,"ring",UI.Cyan,0,0,122);UI.Fill(ring.rectTransform);
        for(int i=0;i<7;i++){
            float z=i/7f;float d=55+z*84;
            dot.color=new Color(1,1,1,.66f*(1-z));ring.color=new Color(.2f,.95f,1f,1-z);
            UI.At(dot.rectTransform,pos.x-d/2,Screen.height-pos.y-d/2,d,d);
            yield return Record(1);
        }
        dot.gameObject.SetActive(false);Object.Destroy(dot.gameObject);
        UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,ev,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        Debug.Log("QA tapped "+button.name);
        yield return Record(hold);
    }
    static IEnumerator Film(FunCourtApp a){
        app=a;
        moviePath="Builds/Film";Directory.CreateDirectory(moviePath);
        Time.captureFramerate=24;
        yield return new WaitForSecondsRealtime(2);
        a.StartCoroutine(AppBrand.Intro(a.mainCanvas));
        yield return Record(74);Shot("home");
        yield return Tap(a.exploreList.Find("AR Visit").GetComponent<Button>(),58);Shot("ar");
        yield return Tap(Find("預覽 GPS 到訪"),36);Shot("far");
        Check(!GameObject.Find("Fun Court 3D Badge"),"Outside GPS radius");
        yield return Tap(Find("走近地點"),79);Shot("near");
        Check(GameObject.Find("Fun Court 3D Badge")!=null,"Entered radius");
        yield return Tap(Find("離開範圍"),61);Shot("away");
        Check(!GameObject.Find("Fun Court 3D Badge"),"Left radius");
        yield return Tap(Find("走近地點"),65);
        Check(GameObject.Find("Fun Court 3D Badge")!=null,"Reentered radius");
        yield return Tap(Find("結束預覽"),20);
        Debug.Log("QA GPS frames "+frame);
        yield return Tap(a.topBar.Find("Camera").GetComponent<Button>(),18);
        yield return Tap(Find("改用圖卡辨識"),38);Shot("card");
        yield return Tap(Find("開始 3D 互動預覽"),68);Shot("viewfinder");
        Check(GameObject.Find("Fun Court 3D Badge")!=null,"3D badge in preview");
        yield return Tap(Find("旋轉圖卡"),38);Shot("rotate");
        yield return Tap(Find("移開圖卡"),39);Shot("lost");
        Check(GameObject.Find("Fun Court 3D Badge")==null,"Preview lost");
        yield return Tap(Find("放回圖卡"),62);Shot("returned");
        Check(GameObject.Find("Fun Court 3D Badge")!=null,"Preview recovered");
        yield return Tap(Find("結束預覽"),24);
        Check(a.mainCanvas.enabled && !GameObject.Find("AR Overlay"),"Preview exit");
        Debug.Log("QA AR frames "+frame);
        yield return Tap(a.exploreList.Find("Map Banner").GetComponent<Button>(),60);Shot("map");
        var tile=GameObject.Find("Place ltu-chunan");
        var labels=tile.GetComponentsInChildren<Text>();
        Check(labels.Any(t=>t.text=="搜尋中心" && t.color==UI.DistanceText && t.fontSize==30),"Location contrast");
        Check(labels.Any(t=>t.text=="費用待確認" && t.color==UI.FeeText && t.fontSize==30),"Fee contrast");
        yield return Tap(a.discoveryBar.Find("Filters").GetComponent<Button>(),15);
        var modal=GameObject.Find("Modal 篩選");
        yield return Tap(modal.GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<Text>()?.text=="文藝"),14);
        yield return Tap(Find("3 km"),23);Shot("filter");
        yield return Tap(Find("查看 4 個地點"),28);
        yield return Tap(a.navigation.Find("探索").GetComponent<Button>(),28);Shot("filtered");
        yield return Tap(a.exploreList.Find("Row 0").GetChild(1).GetComponent<Button>(),35);Shot("details");
        yield return Tap(Find("不喜歡這裡"),22);Shot("confirm");
        yield return Tap(Find("確認不喜歡"),38);Shot("excluded");
        Check(a.Candidates().Count==3,"Filtered");
        yield return Tap(a.navigation.Find("裁決").GetComponent<Button>(),35);Shot("draw");
        yield return Tap(Find("隨機抽一個"),99);Shot("result");
        yield return Tap(Find("查看地點"),38);
        yield return Tap(Find("加入收藏"),19);
        yield return Tap(GameObject.Find("Modal 地點情報").transform.GetComponentsInChildren<Button>().First(b=>b.gameObject.name=="Button "),15);
        yield return Tap(a.navigation.Find("收藏").GetComponent<Button>(),32);Shot("saved");
        yield return Tap(a.navigation.Find("我的").GetComponent<Button>(),30);Shot("profile");
        yield return Tap(Find("管理不喜歡清單"),38);Shot("unlike");
        yield return Tap(Find("恢復候選"),19);
        Check(a.Candidates().Count==4,"Recovered");
        yield return Tap(GameObject.Find("Modal 不喜歡清單").transform.GetComponentsInChildren<Button>().First(b=>b.gameObject.name=="Button "),13);
        yield return Tap(a.navigation.Find("探索").GetComponent<Button>(),40);
        Debug.Log("QA film frames "+frame);
        Time.captureFramerate=0;
    }


    static IEnumerator Run(FunCourtApp a){
        var end=new WaitForEndOfFrame();var wait=new WaitForSecondsRealtime(.48f);
        yield return new WaitForSecondsRealtime(2);yield return end;
        Shot("home");
        Check(a.mainCanvas && a.Store!=null && a.Places.Length==67,"Scene");
        Check(a.Store.FilePath.Contains("FunCourtQA"),"Isolated data");
        a.exploreList.Find("Map Banner").GetComponent<Button>().onClick.Invoke();
        yield return new WaitForSecondsRealtime(5f);yield return end;Shot("map");
        a.Go("探索");yield return wait;
        var tile=a.exploreList.Find("Row 0").GetChild(1);
        tile.Find("Bookmark").GetComponent<Button>().onClick.Invoke();
        Check(a.Store.Favourites.Contains("taichung-574"),"Save");
        a.Go("收藏");yield return wait;yield return end;Shot("saved");
        a.Go("探索");yield return wait;
        a.discoveryBar.Find("Filters").GetComponent<Button>().onClick.Invoke();yield return wait;
        Find("3 km").onClick.Invoke();
        var modal=GameObject.Find("Modal 篩選");
        modal.GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<Text>()?.text=="文藝").onClick.Invoke();
        yield return wait;yield return end;Shot("filter");
        Find("查看 4 個地點").onClick.Invoke();
        yield return wait;yield return end;Shot("filtered");Check(a.Candidates().Count==4,"4 eligible");
        a.exploreList.Find("Row 0").GetChild(1).GetComponent<Button>().onClick.Invoke();
        yield return wait;yield return end;Shot("details");
        Find("不喜歡這裡").onClick.Invoke();yield return wait;yield return end;Shot("confirm");
        Find("確認不喜歡").onClick.Invoke();
        Check(a.Candidates().Count==3 && a.Candidates().All(p=>p.name!="彩虹村"),"3 eligible");
        yield return wait;yield return end;Shot("excluded");
        a.Go("我的");yield return new WaitForSecondsRealtime(2.4f);yield return end;Shot("profile");
        Find("管理不喜歡清單").onClick.Invoke();yield return wait;yield return end;Shot("unlike");
        Find("恢復候選").onClick.Invoke();yield return wait;Check(a.Candidates().Count==4,"Restored 4");a.CloseModal();
        a.Go("探索");yield return wait;a.searchBox.text="彩虹村";yield return wait;Check(a.Candidates().Count==1,"Search 1");
        a.searchBox.text="";yield return wait;Check(a.Candidates().Count==4,"Clear");
        a.navigation.Find("裁決").GetComponent<Button>().onClick.Invoke();yield return wait;yield return end;Shot("draw");
        Find("隨機抽一個").onClick.Invoke();
        yield return new WaitForSecondsRealtime(1.85f);yield return end;Shot("result");
        Check(Find("查看地點")!=null,"Draw");
        a.Go("探索");yield return wait;
        a.topBar.Find("Camera").GetComponent<Button>().onClick.Invoke();yield return wait;yield return end;Shot("ar");
        Find("改用圖卡辨識").onClick.Invoke();yield return wait;
        Find("開始 3D 互動預覽").onClick.Invoke();yield return new WaitForSecondsRealtime(1.65f);yield return end;Shot("viewfinder");
        Check(GameObject.Find("AR Overlay")!=null,"AR overlay");
        var model=GameObject.Find("Fun Court 3D Badge");
        Check(model!=null && model.activeInHierarchy,"Badge");
        var old=model.transform.parent.localRotation;
        Find("旋轉圖卡").onClick.Invoke();yield return new WaitForSecondsRealtime(.85f);yield return end;Shot("rotate");
        Check(Quaternion.Angle(old,model.transform.parent.localRotation)>55,"Rotate");
        Find("移開圖卡").onClick.Invoke();yield return new WaitForSecondsRealtime(.9f);yield return end;Shot("lost");
        Check(!model.activeInHierarchy,"Tracking loss");
        Find("放回圖卡").onClick.Invoke();yield return new WaitForSecondsRealtime(1.4f);
        Check(model.activeInHierarchy,"Tracking recovery");
        Find("結束預覽").onClick.Invoke();yield return wait;
        Check(a.mainCanvas.enabled && !GameObject.Find("AR Overlay"),"Return from AR");
        a.exploreList.Find("AR Visit").GetComponent<Button>().onClick.Invoke();yield return wait;
        Find("改用圖卡辨識").onClick.Invoke();yield return wait;
        Find("開始 3D 互動預覽").onClick.Invoke();yield return new WaitForSecondsRealtime(1.25f);
        Check(GameObject.Find("Fun Court 3D Badge")!=null,"Preview re-entry");
        a.GetComponent<ArVisitController>().End();yield return wait;
        a.Go("探索");yield return wait;
        a.discoveryBar.Find("Filters").GetComponent<Button>().onClick.Invoke();
        Find("重設全部篩選").onClick.Invoke();yield return wait;
        a.exploreList.Find("Load More").GetComponent<Button>().onClick.Invoke();
        Check(a.exploreList.Find("Row 7")!=null,"More");
        a.searchBox.text="找不到的地點字串";yield return wait;
        Check(a.Candidates().Count==0 && a.exploreList.Find("No Results").gameObject.activeInHierarchy,"Empty results");
        a.exploreList.Find("No Results/Reset").GetComponent<Button>().onClick.Invoke();yield return wait;
        Check(a.Candidates().Count==65,"Reset");
    }
}

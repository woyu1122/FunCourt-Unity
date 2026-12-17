using System.Collections;using System.IO;using UnityEngine;
namespace FunCourt.Editor {
 public static class LaunchPreviewCapture {
  public static string Status="idle";
  public static void Begin(){Object.FindFirstObjectByType<FunCourtApp>().StartCoroutine(Capture());}
  static IEnumerator Capture(){var app=Object.FindFirstObjectByType<FunCourtApp>();app.Go("探索");var canvas=GameObject.Find("FunCourt Canvas").GetComponent<Canvas>();Directory.CreateDirectory("Builds/launch-preview");app.StartCoroutine(AppBrand.Intro(canvas));Status="capturing";var times=new System.Collections.Generic.List<string>();float began=Time.realtimeSinceStartup;
   for(int i=0;i<23;i++){yield return new WaitForEndOfFrame();times.Add((Time.realtimeSinceStartup-began).ToString(System.Globalization.CultureInfo.InvariantCulture));var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes("Builds/launch-preview/frame-"+i.ToString("D3")+".png",image.EncodeToPNG());Object.Destroy(image);yield return new WaitForSecondsRealtime(.1f);}
   File.WriteAllLines("Builds/launch-preview/times.txt",times);Status="23 Unity frames captured";
  }
 }
}

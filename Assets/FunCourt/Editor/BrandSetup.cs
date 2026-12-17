using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.Build;
namespace FunCourt.Editor {
 public static class BrandSetup {
  [MenuItem("Fun Court/Apply official brand")]
  public static void Apply(){
   var path="Assets/FunCourt/Resources/BrandLogo.png";var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Default;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.maxTextureSize=4096;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.isReadable=true;imp.SaveAndReimport();
   var source=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
   // Render a native square launcher canvas using the supplied artwork, preserving its aspect ratio.
   var icon=new Texture2D(1024,1024,TextureFormat.RGBA32,false);var pixels=Enumerable.Repeat(new Color32(10,22,31,255),1024*1024).ToArray();icon.SetPixels32(pixels);
   Stamp(icon,source,new Rect(35,341,954,954f/3),new Rect(0,0,1,1));icon.Apply();var iconPath="Assets/FunCourt/Resources/AppIcon.png";File.WriteAllBytes(iconPath,icon.EncodeToPNG());Object.DestroyImmediate(icon);AssetDatabase.ImportAsset(iconPath,ImportAssetOptions.ForceUpdate);
   var ii=(TextureImporter)AssetImporter.GetAtPath(iconPath);ii.maxTextureSize=1024;ii.mipmapEnabled=false;ii.textureCompression=TextureImporterCompression.Uncompressed;ii.SaveAndReimport();var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{texture},IconKind.Any);
   foreach(var kind in PlayerSettings.GetSupportedIconKindsForPlatform(BuildTargetGroup.Android)){var icons=PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android,kind);foreach(var item in icons){item.SetTexture(texture,0);for(int i=1;i<item.maxLayerCount;i++)item.SetTexture(i<item.minLayerCount?texture:null,i);}PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android,kind,icons);}
   PlayerSettings.SplashScreen.show=false;PlayerSettings.SplashScreen.showUnityLogo=false;AssetDatabase.SaveAssets();
  }
  static void Stamp(Texture2D dst,Texture2D src,Rect box,Rect uv){for(int y=(int)box.y;y<box.yMax;y++)for(int x=(int)box.x;x<box.xMax;x++){var c=src.GetPixelBilinear(uv.x+(x-box.x)/box.width*uv.width,uv.y+(y-box.y)/box.height*uv.height);dst.SetPixel(x,y,Color.Lerp(dst.GetPixel(x,y),c,c.a));}}
 }
}

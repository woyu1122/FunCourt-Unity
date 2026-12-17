using System.IO;
using System.Xml;
using UnityEditor.Android;
namespace FunCourt.Editor {
    public class AndroidManifestPostprocessor:IPostGenerateGradleAndroidProject {
        public int callbackOrder=>100;
        public void OnPostGenerateGradleAndroidProject(string path){
            var file=Path.Combine(path,"src/main/AndroidManifest.xml");var xml=new XmlDocument();xml.Load(file);var app=xml.SelectSingleNode("/manifest/application");const string ns="http://schemas.android.com/apk/res/android";
            XmlElement data=null;var duplicates=new System.Collections.Generic.List<XmlNode>();
            foreach(XmlNode child in app.ChildNodes)if(child is XmlElement item&&item.Name=="meta-data"&&item.GetAttribute("name",ns)=="unityplayer.SkipPermissionsDialog"){if(data==null)data=item;else duplicates.Add(item);}
            foreach(var duplicate in duplicates)app.RemoveChild(duplicate);
            if(data==null){data=xml.CreateElement("meta-data");data.SetAttribute("name",ns,"unityplayer.SkipPermissionsDialog");app.AppendChild(data);}
            data.SetAttribute("value",ns,"true");xml.Save(file);
        }
    }
}

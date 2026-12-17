using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace FunCourt.Editor {
    public static class PreviewTools {
        [MenuItem("Fun Court/Design/Portrait 1080 x 2160")] public static void Phone()=>Portrait(1080,2160);
        public static void Portrait(int width=1080,int height=1920){
            var a=typeof(UnityEditor.Editor).Assembly;var sizes=a.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizes);var instance=singleton.GetProperty("instance").GetValue(null);
            var group=sizes.GetProperty("currentGroup",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(instance);var sizeType=a.GetType("UnityEditor.GameViewSize");var kind=a.GetType("UnityEditor.GameViewSizeType");var size=Activator.CreateInstance(sizeType,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{Enum.ToObject(kind,1),width,height,"FunCourt "+width+"x"+height},null);
            int total=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
            int index=-1;var lookup=group.GetType().GetMethod("GetGameViewSize",new[]{typeof(int)});
            if(lookup!=null)for(int i=0;i<total;i++){
                object entry=lookup.Invoke(group,new object[]{i});
                if(Convert.ToInt32(sizeType.GetProperty("width")?.GetValue(entry))==width&&Convert.ToInt32(sizeType.GetProperty("height")?.GetValue(entry))==height){index=i;break;}
            }
            if(index<0){group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});index=total;}
            var window=EditorWindow.GetWindow(a.GetType("UnityEditor.GameView"));window.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(window,index);window.Focus();window.Repaint();
        }
    }
}

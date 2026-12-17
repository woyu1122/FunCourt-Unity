using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace FunCourt.Editor {
    public static class PreviewTools {
        public static void Portrait(int width=1080,int height=1920){
            var a=typeof(UnityEditor.Editor).Assembly;var sizes=a.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizes);var instance=singleton.GetProperty("instance").GetValue(null);
            var group=sizes.GetProperty("currentGroup",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(instance);var sizeType=a.GetType("UnityEditor.GameViewSize");var kind=a.GetType("UnityEditor.GameViewSizeType");var size=Activator.CreateInstance(sizeType,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{Enum.ToObject(kind,1),width,height,"FunCourt "+width+"x"+height},null);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});int total=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);var window=EditorWindow.GetWindow(a.GetType("UnityEditor.GameView"));window.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(window,total-1);window.Focus();window.Repaint();
        }
    }
}

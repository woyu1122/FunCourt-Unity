using System;using System.IO;using System.Collections.Generic;
namespace FunCourt {
 public static class DraftStorage {
  public static void RemoveFiles(string directory,IEnumerable<string> files){string root=Path.GetFullPath(directory)+Path.DirectorySeparatorChar;foreach(var file in files){if(string.IsNullOrEmpty(file))continue;string path=Path.GetFullPath(file);if(path.StartsWith(root,StringComparison.OrdinalIgnoreCase)&&File.Exists(path))File.Delete(path);}}
  public static void PruneOrphans(string directory,IEnumerable<string> referenced){if(!Directory.Exists(directory))return;var keep=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var p in referenced)if(!string.IsNullOrEmpty(p))keep.Add(Path.GetFullPath(p));foreach(var p in Directory.GetFiles(directory)){var ext=Path.GetExtension(p).ToLowerInvariant();if((ext==".jpg"||ext==".png"||ext==".mp4"||ext==".tmp")&&!keep.Contains(Path.GetFullPath(p)))RemoveFiles(directory,new[]{p});}}
 }
}

using System;using System.IO;using FunCourt;
public static class DraftStorageTests {
 public static string Run(){var dir=Path.Combine(Path.GetTempPath(),"funcourt-draft-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);try{
  var kept=Path.Combine(dir,"kept.jpg");var orphan=Path.Combine(dir,"failed-save.mp4");var temp=Path.Combine(dir,"draft.json.tmp");File.WriteAllText(kept,"photo");File.WriteAllText(orphan,"video");File.WriteAllText(temp,"partial");
  DraftStorage.PruneOrphans(dir,new[]{kept});if(!File.Exists(kept)||File.Exists(orphan)||File.Exists(temp))throw new Exception("restart cleanup must preserve referenced media and remove orphaned capture");
  File.WriteAllText(orphan,"failed metadata");DraftStorage.RemoveFiles(dir,new[]{orphan,Path.Combine(dir,"..","outside.jpg")});if(File.Exists(orphan))throw new Exception("failed-save cleanup");
  return "PASS draft restart recovery / failed-save cleanup / path scope";
 }finally{Directory.Delete(dir,true);}}
}

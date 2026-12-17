using System;
using System.Collections.Generic;
using FunCourt;
public static class MediaTests {
 static void Check(bool b,string label){if(!b)throw new Exception(label);Console.WriteLine("PASS "+label);}
 public static string Run(){var ban=new HashSet<string>();var ids=new HashSet<string>{"ltu-chunan"};
 Check(MediaRules.Validate("ltu-chunan","image/jpeg",1200,0,ids,ban)==null,"JPEG accepted for known place");
 Check(MediaRules.Validate("unknown","image/jpeg",1200,0,ids,ban)!=null,"Unknown location rejected");
 Check(MediaRules.Validate("ltu-chunan","image/jpeg",1200,0,ids,null)!=null,"Unavailable BAN state fails closed");
 Check(MediaRules.Validate("ltu-chunan","text/html",1200,0,ids,ban)!=null,"Executable content rejected");
 Check(MediaRules.Validate("ltu-chunan","video/mp4",10*1024*1024+1,10,ids,ban)!=null,"Oversized video rejected");
 Check(MediaRules.Validate("ltu-chunan","video/mp4",1200,21,ids,ban)!=null,"Overlong video rejected");
 Check(MediaRules.Validate("ltu-chunan","image/jpeg",0,0,ids,ban)!=null,"Empty media rejected");
 ban.Add("ltu-chunan");Check(MediaRules.Validate("ltu-chunan","image/jpeg",1200,0,ids,ban)!=null,"BAN excludes publishing");
 return "RESULT 8 passed, 0 failed";}
}

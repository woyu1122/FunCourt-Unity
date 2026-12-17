using System;
using System.IO;
using System.Collections.Generic;
using FunCourt;
public static class FunCourtCoreTests
{
    static int passed, failed;
    static string directory;
    static List<string> messages;
    static void Assert(bool value, string why) { if(!value) throw new Exception(why); }
    static void Test(string name, Action test) { try { test(); passed++; messages.Add("PASS "+name); } catch(Exception e) { failed++; messages.Add("FAIL "+name+": "+e.Message); } }
    static Place P(string id, int price=100, string category="體驗", double lat=24.18, double lon=120.65) { return new Place{id=id,name=id,price=price,category=category,latitude=lat,longitude=lon,tags=new[]{"朋友"}}; }
    static Filters F() { return new Filters{latitude=24.18,longitude=120.65,radiusKm=10}; }
    static HashSet<string> Ban(params string[] ids) { return new HashSet<string>(ids); }
    public static string Run()
    {
        passed=0;failed=0;messages=new List<string>();directory=Path.Combine(Path.GetTempPath(),"funcourt-tests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
        try {
            Test("GPS radius includes exactly 150 metres",()=>{
                Assert(NearbyVisit.InRange(150) && !NearbyVisit.InRange(150.01) && !NearbyVisit.InRange(-1),"bad boundary");
            });
            Test("GPS rejects stale, inaccurate, or invalid fixes",()=>{
                Assert(NearbyVisit.ValidFix(24,120,50,30),"boundary should pass");
                Assert(!NearbyVisit.ValidFix(24,120,50,31) && !NearbyVisit.ValidFix(24,120,51,0),"bad fix accepted");
                Assert(!NearbyVisit.ValidFix(24,120,0,0) && !NearbyVisit.ValidFix(double.NaN,120,1,0),"invalid position accepted");
            });
            Test("GPS picks the nearest eligible place in an overlap",()=>{
                var places=new[]{P("next",lat:24.181),P("closest"),P("far",lat:24.20)};
                double m;
                var selected=NearbyVisit.Nearest(places,Ban("closest"),24.18,120.65,null,out m);
                Assert(selected.id=="next" && m>110 && m<112,"excluded place selected");
                Assert(NearbyVisit.Nearest(places,Ban(),24.18,120.65,null,out m).id=="closest","wrong nearest");
            });
            Test("A named visit never falls back to a different place",()=>{
                var places=new[]{P("near"),P("far",lat:24.20)};
                double m;
                Assert(NearbyVisit.Nearest(places,Ban(),24.18,120.65,"far",out m).id=="far" && !NearbyVisit.InRange(m),"wrong match");
                Assert(NearbyVisit.Nearest(places,Ban("near"),24.18,120.65,"near",out m)==null,"blocked place revived");
                Assert(NearbyVisit.Nearest(places,null,24.18,120.65,null,out m)==null,"missing profile must not match");
            });
            Test("Eligible places remain and sort by distance",()=>{var r=Recommendation.Filter(new[]{P("far",100,"體驗",24.20),P("near")},F(),Ban());Assert(r.Count==2 && r[0].id=="near","expected near then far");});
            Test("Banned place excluded even if only candidate",()=>{var r=Recommendation.Filter(new[]{P("x")},F(),Ban("x"));Assert(r.Count==0,"must not revive BAN");});
            Test("Random never returns a banned candidate",()=>{for(int i=0;i<10;i++){var p=Recommendation.Random(new[]{P("x"),P("y")},F(),Ban("x"),new Random(i));Assert(p!=null&&p.id=="y","expected y");}});
            Test("Random empty pool stays empty",()=>Assert(Recommendation.Random(new[]{P("x")},F(),Ban("x"),new Random(1))==null,"no fallback"));
            Test("Budget excludes over-limit and unknown when disabled",()=>{var f=F();f.maxBudget=200;f.includeUnknownPrice=false;var r=Recommendation.Filter(new[]{P("free",0),P("ok",200),P("expensive",201),P("unknown",-1)},f,Ban());Assert(r.Count==2&&r.Exists(x=>x.id=="free")&&r.Exists(x=>x.id=="ok"),"budget boundaries wrong");});
            Test("Unknown price only included by explicit filter",()=>{var f=F();f.maxBudget=0;f.includeUnknownPrice=true;var r=Recommendation.Filter(new[]{P("u",-1)},f,Ban());Assert(r.Count==1&&r[0].price==-1,"must preserve unknown");});
            Test("Interest radius and search all constrain candidates",()=>{var f=F();f.category="體驗";f.search="朋友";f.radiusKm=1;var r=Recommendation.Filter(new[]{P("ok"),P("wrongtype",1,"美食"),P("far",1,"體驗",25.0)},f,Ban());Assert(r.Count==1&&r[0].id=="ok","filter mismatch");});
            Test("Duplicate place ids do not create duplicate recommendations",()=>{var r=Recommendation.Filter(new[]{P("same"),P("same")},F(),Ban());Assert(r.Count==1,"expected one place");});
            Test("Distance uses real kilometres",()=>{double d=Geo.DistanceKm(0,0,0,1);Assert(d>111.1&&d<111.3,"expected about 111.2 km");});
            Test("Invalid coordinates excluded",()=>{var r=Recommendation.Filter(new[]{P("bad",1,"體驗",double.NaN),P("ok")},F(),Ban());Assert(r.Count==1&&r[0].id=="ok","invalid point leaked");});
            Test("BAN survives reopening and unban restores eligibility",()=>{var a=new ProfileStore(directory,"persist");a.Ban("x");var b=new ProfileStore(directory,"persist");Assert(b.Banned.Contains("x"),"BAN lost on restart");b.Unban("x");Assert(!new ProfileStore(directory,"persist").Banned.Contains("x"),"unban not persisted");});
            Test("Local profiles keep independent bans and favourites",()=>{var a=new ProfileStore(directory,"alice");a.Ban("x");a.ToggleFavourite("y");var b=new ProfileStore(directory,"bob");Assert(b.Banned.Count==0&&b.Favourites.Count==0,"profile leakage");var again=new ProfileStore(directory,"alice");Assert(again.Banned.Contains("x")&&again.Favourites.Contains("y"),"profile data lost");});
            Test("Corrupt primary cannot revive a more recent BAN from stale backup",()=>{var a=new ProfileStore(directory,"recovery");a.Ban("x");a.Ban("y");File.WriteAllText(a.FilePath,"corrupt data");bool threw=false;try{new ProfileStore(directory,"recovery");}catch(InvalidDataException){threw=true;}Assert(threw,"old backup must not silently revive y");});
            Test("Corrupt state without backup fails closed",()=>{var a=new ProfileStore(directory,"broken");Directory.CreateDirectory(Path.GetDirectoryName(a.FilePath));File.WriteAllText(a.FilePath,"corrupt");bool threw=false;try{new ProfileStore(directory,"broken");}catch(InvalidDataException){threw=true;}Assert(threw,"must not silently erase BAN");});
            Test("Missing primary with backup fails closed rather than rolling back bans",()=>{var a=new ProfileStore(directory,"interrupted");a.Ban("x");a.Ban("y");File.Delete(a.FilePath);bool threw=false;try{new ProfileStore(directory,"interrupted");}catch(InvalidDataException){threw=true;}Assert(threw,"missing primary must not roll back latest BAN");});
            Test("Missing primary after first BAN is not mistaken for a new profile",()=>{var a=new ProfileStore(directory,"first-ban");a.Ban("x");File.Delete(a.FilePath);bool threw=false;try{new ProfileStore(directory,"first-ban");}catch(InvalidDataException){threw=true;}Assert(threw,"single saved BAN must fail closed when state disappears");});
        } finally {Directory.Delete(directory,true);}
        messages.Add("RESULT "+passed+" passed, "+failed+" failed");
        return String.Join("\n",messages);
    }
}

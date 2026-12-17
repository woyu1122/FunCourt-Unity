using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
namespace FunCourt
{
    [Serializable] public class Place
    {
        public string id, name, category, address, description, priceNote, source, checkedAt, hours;
        public string photoUrl, photoResource, photoSource, photoCredit;
        public string[] tags;
        public int price = -1;
        public double latitude, longitude;
    }
    public class Filters
    {
        public string category = "全部", search = "";
        public int maxBudget = -1;
        public bool includeUnknownPrice = true;
        public double radiusKm = 10, latitude, longitude;
    }
    public static class Geo
    {
        public static bool Valid(double lat, double lon) { return !double.IsNaN(lat) && !double.IsNaN(lon) && !double.IsInfinity(lat) && !double.IsInfinity(lon) && Math.Abs(lat)<=90 && Math.Abs(lon)<=180; }
        public static double DistanceKm(double a, double b, double c, double d)
        {
            if(!Valid(a,b)||!Valid(c,d)) return double.PositiveInfinity;
            double rad=Math.PI/180, dl=(c-a)*rad, dn=(d-b)*rad;
            double h=Math.Pow(Math.Sin(dl/2),2)+Math.Cos(a*rad)*Math.Cos(c*rad)*Math.Pow(Math.Sin(dn/2),2);
            return 6371.0088*2*Math.Asin(Math.Sqrt(Math.Max(0,Math.Min(1,h))));
        }
    }
    // Shared by live GPS and the interactive route in the editor. A selected
    // area or a manual map position is never a location fix.
    public static class NearbyVisit
    {
        public const int Radius = 150;
        public static bool ValidFix(double lat,double lon,double accuracy,double age)
        {
            return Geo.Valid(lat,lon) && accuracy>0 && accuracy<=50 && age>=-5 && age<=30;
        }
        public static Place Nearest(IEnumerable<Place> places,ISet<string> excluded,
                                    double lat,double lon,string onlyId,out double metres)
        {
            metres=double.PositiveInfinity;
            Place best=null;
            if(places==null || excluded==null || !Geo.Valid(lat,lon))return null;
            foreach(var p in places)
            {
                if(p==null || string.IsNullOrWhiteSpace(p.id) || excluded.Contains(p.id) ||
                   (onlyId!=null && p.id!=onlyId))continue;
                double d=Geo.DistanceKm(lat,lon,p.latitude,p.longitude)*1000;
                if(d>=metres)continue;
                metres=d;best=p;
            }
            return best;
        }
        public static bool InRange(double metres) => metres>=0 && metres<=Radius;
    }
    public static class Recommendation
    {
        public static List<Place> Filter(IEnumerable<Place> places, Filters filters, ISet<string> banned)
        {
            var distance=new Dictionary<string,double>(StringComparer.Ordinal);
            var result=new List<Place>(); var seen=new HashSet<string>(StringComparer.Ordinal);
            if(places==null||filters==null||!Geo.Valid(filters.latitude,filters.longitude)) return result;
            foreach(var p in places)
            {
                if(p==null||String.IsNullOrWhiteSpace(p.id)||!seen.Add(p.id)||!Geo.Valid(p.latitude,p.longitude))continue;
                if(banned!=null&&banned.Contains(p.id))continue;
                if(!String.IsNullOrEmpty(filters.category)&&filters.category!="全部"&&p.category!=filters.category)continue;
                if(p.price<0&&!filters.includeUnknownPrice)continue;
                if(p.price>=0&&filters.maxBudget>=0&&p.price>filters.maxBudget)continue;
                double km=Geo.DistanceKm(filters.latitude,filters.longitude,p.latitude,p.longitude);
                if(km>filters.radiusKm)continue;
                if(!String.IsNullOrWhiteSpace(filters.search)){
                    string haystack=(p.name??"")+" "+(p.category??"")+" "+String.Join(" ",p.tags??new string[0]);
                    if(haystack.IndexOf(filters.search.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                }
                distance[p.id]=km;
                result.Add(p);
            }
            result.Sort((a,b)=>{int compare=distance[a.id].CompareTo(distance[b.id]);return compare!=0?compare:StringComparer.Ordinal.Compare(a.id,b.id);});
            return result;
        }
        public static Place Random(IEnumerable<Place> places, Filters filters, ISet<string> banned, System.Random random)
        {
            var list=Filter(places,filters,banned);return list.Count==0?null:list[(random??new System.Random()).Next(list.Count)];
        }
    }
    public class ProfileStore
    {
        public HashSet<string> Banned { get; private set; } = new HashSet<string>();
        public HashSet<string> Favourites { get; private set; } = new HashSet<string>();
        public string RecoveryWarning { get; private set; }
        public string FilePath { get; private set; }
        public ProfileStore(string root, string profile)
        {
            if(String.IsNullOrWhiteSpace(profile))throw new ArgumentException("profile");
            Directory.CreateDirectory(root);
            using(var hash=SHA256.Create())FilePath=Path.Combine(root,BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(profile))).Replace("-","").ToLowerInvariant()+".state");
            if(!File.Exists(FilePath)&&!File.Exists(FilePath+".bak")&&!File.Exists(FilePath+".tmp")&&!File.Exists(FilePath+".initialized"))return;
            try { Load(File.ReadAllText(FilePath,Encoding.UTF8)); }
            catch(Exception first) when (first is IOException || first is FormatException || first is InvalidDataException || first is ArgumentException)
            {
                // A backup may predate a successful BAN. Never resume with a stale list.
                throw new InvalidDataException("個人清單無法讀取，為避免遺失排除紀錄已停止列出候選。請保留原始清單檔案並修復後重試。",first);
            }
        }
        void Load(string content)
        {
            var lines=content.Replace("\r","").Split('\n');
            if(lines.Length<2||lines[0]!="FUNCOURT1"||!lines[lines.Length-1].StartsWith("SHA256\t",StringComparison.Ordinal))throw new InvalidDataException("Bad state header");
            string body=String.Join("\n",lines.Take(lines.Length-1));
            if(lines[lines.Length-1]!="SHA256\t"+Checksum(body))throw new InvalidDataException("State checksum mismatch");
            var bans=new HashSet<string>();var favourites=new HashSet<string>();
            foreach(var line in lines.Skip(1).Take(lines.Length-2))
            {
                var fields=line.Split('\t');if(fields.Length!=2)throw new InvalidDataException("Bad state record");
                string id=Encoding.UTF8.GetString(Convert.FromBase64String(fields[1]));
                if(String.IsNullOrWhiteSpace(id))throw new InvalidDataException("Empty id");
                if(fields[0]=="B")bans.Add(id);else if(fields[0]=="F")favourites.Add(id);else throw new InvalidDataException("Unknown state record");
            }
            Banned=bans;Favourites=favourites;
        }
        static string Checksum(string data) { using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(data))); }
        void Save(HashSet<string> bans,HashSet<string> favourites)
        {
            var lines=new List<string>{"FUNCOURT1"};
            lines.AddRange(bans.OrderBy(x=>x,StringComparer.Ordinal).Select(x=>"B\t"+Convert.ToBase64String(Encoding.UTF8.GetBytes(x))));
            lines.AddRange(favourites.OrderBy(x=>x,StringComparer.Ordinal).Select(x=>"F\t"+Convert.ToBase64String(Encoding.UTF8.GetBytes(x))));
            string body=String.Join("\n",lines);string temporary=FilePath+".tmp";
            File.WriteAllText(temporary,body+"\nSHA256\t"+Checksum(body),new UTF8Encoding(false));
            // Preserve evidence of a prior save even when the first state file is lost.
            if(!File.Exists(FilePath+".initialized"))File.WriteAllText(FilePath+".initialized","FUNCOURT1",new UTF8Encoding(false));
            if(File.Exists(FilePath))
            {
                // Preserve a known-good backup when the primary file was recovered.
                File.Replace(temporary,FilePath,String.IsNullOrEmpty(RecoveryWarning)?FilePath+".bak":null);
            }
            else File.Move(temporary,FilePath);
            Banned=bans;Favourites=favourites;RecoveryWarning=null;
        }
        public void Ban(string id) { if(String.IsNullOrWhiteSpace(id))throw new ArgumentException("id");var b=new HashSet<string>(Banned);b.Add(id);Save(b,new HashSet<string>(Favourites)); }
        public void Unban(string id) { var b=new HashSet<string>(Banned);b.Remove(id);Save(b,new HashSet<string>(Favourites)); }
        public void ToggleFavourite(string id) { if(String.IsNullOrWhiteSpace(id))throw new ArgumentException("id");var f=new HashSet<string>(Favourites);if(!f.Remove(id))f.Add(id);Save(new HashSet<string>(Banned),f); }
    }
}

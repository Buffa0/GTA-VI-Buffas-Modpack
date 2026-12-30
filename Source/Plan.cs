using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

public class Edit { public int at,remove; public string[] lines; }
public class Patch { public string name,before,after; public Edit[] edits; }
public class Entry { public string version; public string id; }
public class Export { public int aviary_modlist; public Entry[] mods; }

public class Plan {
 public static string dir=AppDomain.CurrentDomain.BaseDirectory;
  public string game;
 public Action<int> progress=x=>{};
 public int okCount,missing,changed,extras,pandaMissing;
 public bool hook,rootHook;
 public string backup;
 public List<string> expected=new List<string>();
 public bool Contains(string rel){return File.Exists(Full(rel));}
 public bool Matches(string rel){return reference.ContainsKey(rel) && FileHash(Full(rel))==reference[rel];}
 public void Dependencies(){
   hook=Matches(@"mods\ViceHook.dll");
   rootHook=Matches("ViceHook.dll") && Matches("vise_core.dll");
   foreach(var f in File.ReadAllLines(dir+"Panda.txt"))if(!Contains(f))pandaMissing++;
 }
 public List<string> messages=new List<string>();
 public Dictionary<string,byte[]> pending=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
 Dictionary<string,string> originals=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 public Dictionary<string,string> reference=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 static Encoding latin=Encoding.GetEncoding(28591);
 static JavaScriptSerializer json=new JavaScriptSerializer();
 public static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","");}
 public static string FileHash(string p){if(!File.Exists(p))return null;using(var h=SHA256.Create())using(var f=File.OpenRead(p))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");}
 public static string Code(bool contractor=false){
  var c=File.ReadAllText(dir+(contractor?"AVIARY-Contractor.txt":"AVIARY-LIST.txt")).Trim();
  if(!c.StartsWith("AVIARY-LIST:"))throw new Exception("Fel format");
  var encoded=c.Substring(12).Replace('-','+').Replace('_','/');
  encoded=encoded.PadRight(encoded.Length+(4-encoded.Length%4)%4,'=');
  var l=json.Deserialize<Export>(Encoding.UTF8.GetString(Convert.FromBase64String(encoded)));
  if(l.aviary_modlist!=1 || l.mods.Any(x=>x.id=="vise") || l.mods.Any(x=>x.id=="the-contractor")!=contractor || l.mods.Select(x=>x.id).Distinct().Count()!=(contractor?57:56) || l.mods.Length!=(contractor?57:56) || l.mods.Any(x=>new[]{"engine-drivetrain-swaps","native-quit","diamond-casino","open-all-interiors","vicehustling","vi-emotes"}.Contains(x.id)))throw new Exception("Kontrollera importlistan");
  return c;
 }
 public Plan(string g){
  game=Path.GetFullPath(g).TrimEnd('\\');
  if(Directory.GetParent(game)==null)throw new Exception("Välj spelmappen.");if(!File.Exists(game+@"\vodka-continued.exe"))throw new Exception("Välj mappen med vodka-continued.exe.");
  foreach(var row in File.ReadAllLines(dir+"Reference.csv").Skip(1)){
   var cells=row.Split(',');reference.Add(cells[0].Trim('"'),cells[1].Trim('"'));
  }
 }
 string Full(string rel){
  string p=Path.GetFullPath(Path.Combine(game,rel));
  if(!p.StartsWith(game+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("Fel sökväg");
  for(string q=p;q!=game;q=Path.GetDirectoryName(q))
    if((File.Exists(q)||Directory.Exists(q))&&(File.GetAttributes(q)&FileAttributes.ReparsePoint)!=0)throw new Exception("Länkad sökväg "+q);
  return p;
 }
 public string leo="unknown",leoEdition="";
 public int leoFiles;
 public sealed class OutfitState {public string edition{get;set;}public string game{get;set;}public Dictionary<string,string> installed{get;set;}}
 public sealed class Paths {public string gameDir{get;set;}}
 public sealed class Launcher {public Paths paths{get;set;}}
 public void CheckOutfitters(){
  leo="unknown";leoFiles=0;leoEdition="";
  try{
   var state=Full(@"mods\WardrobeStudio-setup-state.json");
   var parts=new[]{@"plugins\WardrobeStudio.asi",@"plugins\WardrobeStudio.ini",@"mods\WardrobeStudioArchives.dll"};
   int found=parts.Count(rel=>{var p=Full(rel);return File.Exists(p)&&new FileInfo(p).Length>0;});
   if(!File.Exists(state)){leo=found==0?"missing":"unknown";return;}
   if(found!=parts.Length){leo="partial";return;}
   var setup=json.Deserialize<OutfitState>(File.ReadAllText(state));
   if(setup==null||setup.installed==null)return;
   if(setup.edition=="immersive")leoEdition=" · Immersive";
   var config=json.Deserialize<Launcher>(File.ReadAllText(Full("launcher-config.json")));
   if(config==null||config.paths==null)return;
   var dir=config.paths.gameDir;
   if(String.IsNullOrEmpty(dir)||!Regex.IsMatch(dir,@"^[a-zA-Z]:[\\/]")||!Directory.Exists(dir))return;
   var root=Path.GetFullPath(dir).TrimEnd('\\');
   if(String.IsNullOrEmpty(setup.game)||!String.Equals(root,Path.GetFullPath(setup.game).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)){leo="path";return;}
   const string prefix="<game>/pack/wardrobe000/";
   if(!setup.installed.ContainsKey(prefix+"content.xml")||!setup.installed.ContainsKey(prefix+"setup2.xml"))return;
   var pack=Path.Combine(root,@"pack\wardrobe000");
   foreach(var kv in setup.installed){
    if(!kv.Key.StartsWith(prefix,StringComparison.Ordinal))continue;
    var name=kv.Key.Substring(prefix.Length);
    if(!Regex.IsMatch(name,@"^[a-zA-Z0-9_./-]+$")||name.Contains("..")||name.StartsWith("/"))return;
    var path=Path.GetFullPath(Path.Combine(pack,name));
    if(!path.StartsWith(pack+"\\",StringComparison.OrdinalIgnoreCase))return;
    if(!File.Exists(path)){leo="partial";return;}
    for(string p=path;p!=root;p=Path.GetDirectoryName(p))if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return;
    if(!String.Equals(FileHash(path),kv.Value,StringComparison.OrdinalIgnoreCase)){leo="different";return;}
    leoFiles++;
   }
   leo="ok";
  }catch(Exception){leo="unknown";}
 }
 public void CheckRuntime(){
  if(FileHash(dir+@"VISE122\files.txt")!="790C859748C1CC3B5EF969F086A7F3130BE67BCE39EF8E9E54EFD59397651431")throw new IOException("VISE 1.2.2 manifest");
  if(Process.GetProcessesByName("vodka-continued").Length!=0||Process.GetProcessesByName("vodka-continued-launcher").Length!=0)throw new IOException("Stäng Continued och launchern. Close Continued and its launcher.");
  if(Contains("vise-bundle.json")){
   var m=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Full("vise-bundle.json")));
   if(new Version((string)m["version"])>new Version("1.2.2"))throw new IOException("Nyare VISE / Newer VISE");
  }
 }
 public void Runtime(bool slots){
  CheckRuntime();
  foreach(string line in File.ReadAllLines(dir+@"VISE122\files.txt")){
   string r=line.Substring(66).Replace('/','\\'),source=dir+@"VISE122\"+r;
   byte[] data=File.ReadAllBytes(source);
   if(Hash(data)!=line.Substring(0,64).ToUpperInvariant())throw new IOException("VISE checksum: "+r);
   string h=FileHash(Full(r));
   if(r=="vise.ini"){
    if(h!=null){if(slots)Defaults(r,r,"text_label_max_overrides=4096");continue;}
    if(slots)data=latin.GetBytes(latin.GetString(data).Replace("[vise]","[vise]\r\ntext_label_max_overrides=4096"));
   }
   if(h!=null&&r.StartsWith(@"plugins\locales\"))continue;
   Add(r,data,h);
  }
 }
 public bool contractor;
 public void Compare(){
  CheckRuntime();
  CheckOutfitters();
  int ok=0,read=0;Dependencies();
  foreach(var r in reference){
   progress(5+(++read)*85/reference.Count);if(r.Key.Contains("contractor")&&!contractor)continue;string h;try{h=FileHash(Full(r.Key));}catch(IOException){if(!r.Key.Contains("contractor"))throw;messages.Add("Blockerad / Blocked: "+r.Key);missing++;continue;}if(h==r.Value||(r.Key==@"scripts\eatme.luau"&&h=="BA72AAAE36FFDFE1F18777EF2B80AEBAA7F6421364D54DEFC9E59AE156897545")||(r.Key==@"scripts\no_witnesses.luau"&&h=="749D0FFEBAFAAA3C8CC74E0B5D1D62BE6597855D294524B1A8D109EAF33866DF")){ok++;continue;}
   if(h==null)missing++;else changed++;messages.Add((h==null?"Saknas    ":"Avviker    ")+r.Key);
  }
  foreach(var d in new[]{"mods","plugins","scripts","packages"}){
   if(!Directory.Exists(Full(d)))continue;
   var files=d=="packages"?Directory.GetDirectories(Full(d)).Select(p=>Path.Combine(p,"vise.mod.json")).Where(File.Exists):
     Directory.GetFiles(Full(d)).Where(p=>Regex.IsMatch(p,d=="mods"?@"\.(asi|dll)$":d=="plugins"?@"\.asi$":@"\.luau$",RegexOptions.IgnoreCase));
   foreach(var f in files){string rel=f.Substring(game.Length+1);if(!reference.ContainsKey(rel)&&!rel.Equals(@"scripts\vi_stance.luau",StringComparison.OrdinalIgnoreCase)){extras++;messages.Add("Extra    "+rel);}}
  }
  okCount=ok;progress(95);
 }
 void Add(string rel,byte[] content,string before){
  var p=Full(rel);if(FileHash(p)!=before)throw new Exception("Filen ändrades under kontrollen. "+rel);
  if(content!=null && Hash(content)==before)return;
  if(before!=null && new FileInfo(p).IsReadOnly)throw new IOException("Skrivskyddad fil / Read-only file "+rel);
  originals[rel]=before;pending[rel]=content;
  messages.Add((content==null?"Flytta från    ":before==null?"Lägg till    ":"Ändra    ")+rel);
 }
 public void Set(string rel,params string[] pairs){
  string p=Full(rel);
  if(!File.Exists(p)){messages.Add("Saknas, hoppas över    "+rel);return;}
  var raw=File.ReadAllBytes(p);var s=latin.GetString(raw);
  foreach(var item in pairs){
   int i=item.IndexOf('=');var k=item.Substring(0,i);var v=item.Substring(i+1);
   var pattern=rel.EndsWith(".luau")?@"(?m)^(local CONFIG = \{\r?\n[ \t]*enabled = )(true|false)(?=,)":@"(?m)^([ \t]*"+Regex.Escape(k)+@"[ \t]*=[ \t]*)([^#;\r\n]+?)(?=[ \t]*(?:[#;]|\r?$))";
   var matches=Regex.Matches(s,pattern);
   if(matches.Count!=1){messages.Add("Ingen entydig rad    "+k);continue;}
   var a=matches[0].Groups[2];if(a.Value==v)continue;
   messages.Add("    "+k+"    "+a.Value+" → "+v);
   s=s.Remove(a.Index,a.Length).Insert(a.Index,v);
  }
  Add(rel,latin.GetBytes(s),Hash(raw));
 }
 void Heavy(){
  string a=@"mods\HeavyWeight.asi",b=@"plugins\HeavyWeight.asi",r=@"Kerosene\addons\heavy-weight\";
  if(!File.Exists(Full(@"plugins\Kerosene.asi"))){messages.Add("Heavy Weight kräver Kerosene i plugins.");return;}
  if(File.Exists(Full(b)) && File.Exists(Full(a))){messages.Add("Två HeavyWeight.asi. Kontrollera i aVIary.");return;}
  if(!File.Exists(Full(b))&&!File.Exists(Full(a))){messages.Add("Heavy Weight saknas.");return;}
  var copy=new Dictionary<string,byte[]>();
  foreach(var file in new[]{"faces.bin","garments.ini","defaults\\jason_default.ini","defaults\\jason_beer_belly.ini","defaults\\lucia_apple.ini","defaults\\lucia_pear.ini","defaults\\lucia_hourglass.ini","defaults\\lucia_realistic_apple.ini","defaults\\min\\lucia_underweight.ini","defaults\\min\\jason_underweight.ini","defaults\\muscle\\jason_buffed.ini","defaults\\muscle\\lucia_the_juice.ini"}){
   var dest="plugins\\"+r+file;var source="mods\\"+r+file;
   if(File.Exists(Full(dest)))continue;
   if(!File.Exists(Full(source))){messages.Add("Ofullständiga resurser. Kontrollera Heavy Weight i aVIary.");return;}
   copy.Add(dest,File.ReadAllBytes(Full(source)));
  }
  if((copy.Count>0||!File.Exists(Full(b)))&&FileHash(Full(File.Exists(Full(b))?b:a))!=reference[b]){messages.Add("Annan Heavy Weight-version. Flytt hoppas över.");return;}
  foreach(var f in copy)Add(f.Key,f.Value,null);
  if(!File.Exists(Full(b))){var bytes=File.ReadAllBytes(Full(a));Add(b,bytes,null);Add(a,null,Hash(bytes));}
 }
 void Defaults(string r,string mod,params string[] pairs){
  if(!Contains(r)&&!Contains(mod)){messages.Add("Saknas / Missing: "+mod);return;}
  string h=FileHash(Full(r)),s=h==null?"":latin.GetString(File.ReadAllBytes(Full(r)));
  foreach(var pair in pairs){
   string k=pair.Split('=')[0],pattern=@"(?im)^[ \t]*"+Regex.Escape(k)+@"[ \t]*=[ \t]*([^#;\r\n]*)";
   var m=Regex.Matches(s,pattern);
   if(m.Count>1){messages.Add("Kontrollera / Check "+r);return;}
   if(m.Count==1){
    var a=m[0].Groups[1];
    if(r=="vise.ini"&&int.Parse(a.Value)>=4096)continue;
    s=s.Remove(a.Index,a.Length).Insert(a.Index,pair.Split('=')[1]);
   }else if(r=="vise.ini"){
    var sec=Regex.Match(s,@"(?im)^(?:\xEF\xBB\xBF)?[ \t]*\[vise\][ \t]*(?=\r?$)");
    if(!sec.Success){messages.Add("Kontrollera / Check vise.ini");return;}
    s=s.Insert(sec.Index+sec.Length,"\r\n"+pair);
   }else s+=(s.Length>0&&!s.EndsWith("\n")?"\r\n":"")+pair+"\r\n";
  }
  Add(r,latin.GetBytes(s),h);
 }
 public void Build(bool[] flags){
  if(flags.Length>=19){
   if(flags[16])Defaults(@"plugins\DrivingOverhaul.ini",@"plugins\DrivingOverhaul.asi","mode_button=12","hud_key=123");
   if(flags[17]){
    string r=@"scripts\.data\real_guns_sound.json",h=FileHash(Full(r));
    if(h!=null||Contains(@"scripts\real_guns_sound.luau")){
     var obj=json.Deserialize<Dictionary<string,object>>(h==null?"{}":File.ReadAllText(Full(r)));
     if(obj==null)throw new IOException(r);
     if(!obj.ContainsKey("volume")||!object.Equals(obj["volume"],100)){
      obj["volume"]=100;Add(r,Encoding.UTF8.GetBytes(json.Serialize(obj)),h);
     }
    }else messages.Add("Saknas / Missing: Real Guns");
   }
   Runtime(flags[18]);
  }
  if(flags[0])Heavy();
  if(flags[1])Defaults(@"plugins\Kerosene\addons\heavy-weight\values.ini",@"plugins\HeavyWeight.asi","Heavy Weight/Stuffed Belly=1","Heavy Weight/Unlock Weight Gain After Making Gainz=1");
  if(flags[2])Set(@"plugins\Kerosene\settings.ini","addons_enabled=1","clean_key=none","first_person_key=none","clean_pad=none","ghost_key=none","ghost_pad=none","noclip_key=none","noclip_pad=none");
  if(flags[3])Set("evail-keys.ini","Menu key=F3","1=High beams","2=Hazard lights","3=Windows","4=Trunk","5=Hood","6=Lock doors","7=Engine");
  if(flags[4])Set(@"plugins\NativeFirstPerson.ini","fov_on_foot=99","fov_in_vehicle=99");
  if(flags[5])Set(@"plugins\addon-packs\settings.ini","map_markers=0","locked_homes=80","people=1");
  if(flags[6])Set(@"mods\VarIableWeather.ini","enabled=1");
  if(contractor&&flags[7])Set(@"scripts\contractor_cover.luau","enabled=false");
  if(flags[8]){
   const string witness=@"scripts\no_witnesses.luau";
   var current=FileHash(Full(witness));
   var bytes=File.ReadAllBytes(dir+@"NoWitnesses\no_witnesses.luau");
   if(Hash(bytes)!=reference[witness])throw new IOException("No Witnesses checksum");
   var original=Encoding.UTF8.GetString(bytes);
   var notice=File.ReadAllText(dir+@"NoWitnesses\notice.txt").Replace("\r\n","\n").TrimEnd()+"\n";
   var alerted=original.Replace("local function add_witness(ped: string)",notice+"local function add_witness(ped: string)").Replace("table.insert(witnesses, ped)","table.insert(witnesses, ped)\n        watchWitness(ped)").Replace("    check_witnesses(ped, wanted)","    check_witnesses(ped, wanted)\n    pcall(checkPhone)");
   if(Hash(Encoding.UTF8.GetBytes(alerted))!="749D0FFEBAFAAA3C8CC74E0B5D1D62BE6597855D294524B1A8D109EAF33866DF")throw new IOException("Notice checksum");
   bool known=false;
   for(int mask=0;mask<8;mask++){
    var variant=((mask&4)!=0?alerted:original).Replace("bodies = true, cameras = true","bodies = "+((mask&1)!=0?"true":"false")+", cameras = "+((mask&2)!=0?"true":"false"));
    var data=Encoding.UTF8.GetBytes(variant);
    if(Hash(data)==current)known=true;
    if(mask==(flags.Length<13?3:((flags[11]?1:0)+(flags[12]?2:0)+(flags.Length>13&&flags[13]?4:0))))bytes=data;
   }
   if(known||current==null||current=="DC7964FF28852B4B736C62751D86463295C82B9F430A4374E8262B2376C0AD53"||current=="EEB19F61EABCC51001939F98B7FB6C1BEFBAD10243C0B67A1BE4CD3CCCB8C984")Add(witness,bytes,current);
   else if(current!=reference[witness])messages.Add("Annan version / Other version: "+witness);
  }
  if(flags.Length>14 && flags[14]){
   const string keys=@"scripts\lib\eatme_keys.luau";
   var keyHash=FileHash(Full(keys));
   if(keyHash=="FD151E380BC889FF95F46C846F85D58A7DB719E6728B148B31A61C4541268D6B")Add(keys,Encoding.UTF8.GetBytes(File.ReadAllText(Full(keys)).Replace("eat = \"F6\"","eat = \"M\"")),keyHash);
   else if(keyHash==null||!File.ReadAllText(Full(keys)).Contains("eat = \"M\""))messages.Add("EatMe · M skipped / hoppades över");
  }
  if(flags.Length>15 && flags[15]){
   const string food=@"scripts\eatme.luau";
   var baseHash=FileHash(Full(food));
   if(baseHash=="436299240EB1E081E0BB1D2E933E3E41B18980113D67F0B964BE038AAA63F2B6"){
    var updated=File.ReadAllText(Full(food)).Replace("if vise.input.just_pressed(KEY_EAT) then","if not page.open and not phone_open() and vise.input.pad_is_down and vise.input.pad_just_pressed and vise.input.pad_is_down(\"RS\") and vise.input.pad_just_pressed(\"DPAD_LEFT\") then\n        eat_next()\n    elseif vise.input.just_pressed(KEY_EAT) then");
    var data=Encoding.UTF8.GetBytes(updated);
    if(Hash(data)!="BA72AAAE36FFDFE1F18777EF2B80AEBAA7F6421364D54DEFC9E59AE156897545")throw new IOException("EatMe checksum");
    Add(food,data,baseHash);
   }else if(baseHash!="BA72AAAE36FFDFE1F18777EF2B80AEBAA7F6421364D54DEFC9E59AE156897545")messages.Add("EatMe · RS skipped / hoppades över");
  }
  var processed=new HashSet<string>();foreach(var p in json.Deserialize<Patch[]>(File.ReadAllText(dir+"Andringar.json"))){
   int idx=Array.IndexOf(new[]{"no_witnesses.luau","contractor_moves.luau","InPerpetuity.luau"},p.name);
   if(p.name=="lib/inperpetuity_content.luau")idx=2;if(idx<0||(!contractor&&idx==1)||!flags[idx+8])continue;
   string rel="scripts\\"+p.name.Replace('/','\\'),path=Full(rel);
      if(processed.Contains(rel))continue;
   var old=FileHash(path);if(old==p.after){processed.Add(rel);continue;}
   if(p.name=="InPerpetuity.luau" && p.before.StartsWith("6EBB")==false && old!=p.before)continue;
   if(old==null&&idx==0)path=dir+@"NoWitnesses\no_witnesses.luau";
   if(!String.Equals(FileHash(path),p.before,StringComparison.OrdinalIgnoreCase)){messages.Add("Saknas eller annan version    "+rel);continue;}
   var lines=File.ReadAllText(path).Split('\n').ToList();
   foreach(var e in p.edits.OrderByDescending(x=>x.at)){lines.RemoveRange(e.at,e.remove);lines.InsertRange(e.at,e.lines);}
   var bytes=Encoding.UTF8.GetBytes(string.Join("\n",lines));
   if(Hash(bytes)!=p.after||p.after!=reference[rel])throw new Exception("Fel kontrollsumma "+rel);
   Add(rel,bytes,old);processed.Add(rel);
  }
  progress(100);
 }
 public string Apply(){
  CheckRuntime();
  if(pending.Count==0)throw new Exception("Inga ändringar valda.");
  if(Process.GetProcessesByName("vodka-continued").Length!=0)throw new Exception("Stäng spelet först.");
  var b=Path.Combine(Directory.GetParent(game).FullName,"Buffa-backup-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
  backup=b;int steps=0;progress(0);if(Directory.Exists(b))throw new Exception("Backupmappen finns redan.");
  Directory.CreateDirectory(b);
  foreach(var r in originals){
   progress((++steps)*45/originals.Count);string p=Full(r.Key);if(FileHash(p)!=r.Value)throw new Exception("Kontrollera igen. Filen ändrades "+r.Key);
   if(r.Value==null)continue;
   string dest=Path.Combine(b,r.Key);Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(p,dest);
   if(FileHash(dest)!=r.Value)throw new Exception("Fel i säkerhetskopia "+r.Key);
  }
  File.WriteAllLines(Path.Combine(b,"Nya-filer.txt"),originals.Where(x=>x.Value==null).Select(x=>x.Key));
  var done=new Stack<string>();
  try{
   foreach(var r in pending.OrderBy(x=>x.Value==null?1:0)){
    progress(45+(++steps-originals.Count)*50/originals.Count);var p=Full(r.Key);Directory.CreateDirectory(Path.GetDirectoryName(p));
    if(FileHash(p)!=originals[r.Key])throw new Exception("Ändrad fil "+r.Key);
    if(r.Value==null){File.Delete(p);done.Push(r.Key);continue;}
    using(var fs=new FileStream(p,originals[r.Key]==null?FileMode.CreateNew:FileMode.Open,FileAccess.Write,FileShare.None)){
     done.Push(r.Key);fs.SetLength(0);fs.Write(r.Value,0,r.Value.Length);
    }
    if(FileHash(p)!=Hash(r.Value))throw new Exception("Verifieringsfel "+r.Key);
   }
  }catch(Exception e){
   string err="";foreach(var k in done){try{if(originals[k]==null)File.Delete(Full(k));else File.Copy(Path.Combine(b,k),Full(k),true);}catch{err+=" "+k;}}
   throw new Exception(e.Message+"\nBackup "+b+(err==""?"\nÄndringar återställda.":"\nKontrollera "+err));
  }
  progress(100);return b;
 }
}



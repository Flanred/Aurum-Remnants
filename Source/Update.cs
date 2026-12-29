using System;
using System.IO;
using System.Net.Http;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Web.Script.Serialization;

partial class App {
 const string VersionString="0.3.0";
 const string Repo="Flanred/Aurum-Remnants";
 const string SetupName="Aurum-Remnants-Setup.exe";
 const string Releases="https://github.com/"+Repo+"/releases/download/";
 static readonly HttpClient github=new HttpClient{Timeout=TimeSpan.FromSeconds(90),MaxResponseContentBufferSize=32000000};
 readonly Timer updateTimer=new Timer{Interval=6*60*60*1000};
 readonly bool installed=File.Exists(Path.Combine(root,"installed.txt"));
 bool updating,automatic;
 sealed class Package {
  public string Tag,Url,Hash,PathName;
 }
 static Package pending;

 static Package SelectRelease(string json){
  var parser=new JavaScriptSerializer();
  var release=parser.Deserialize<Dictionary<string,object>>(json);
  string tag=(string)release["tag_name"];
  if((bool)release["draft"]||(bool)release["prerelease"]||!Regex.IsMatch(tag,@"\Av[0-9]+\.[0-9]+\.[0-9]+\z"))
   throw new InvalidDataException("Wymagane jest stabilne wydanie.");
  if(new Version(tag.Substring(1))<=new Version(VersionString))return null;
  var asset=parser.ConvertToType<Dictionary<string,object>[]>(release["assets"]).SingleOrDefault(a=>(string)a["name"]==SetupName);
  if(asset==null)throw new InvalidDataException("Brak instalatora Windows.");
  string url=Releases+tag+"/"+SetupName;
  var uploader=parser.ConvertToType<Dictionary<string,object>>(asset["uploader"]);
  if((string)asset["browser_download_url"]!=url||(string)uploader["login"]!="github-actions[bot]"||(string)asset["state"]!="uploaded")
   throw new InvalidDataException("Nie potwierdzono źródła instalatora.");
  string digest=asset["digest"] as string;
  if(!Regex.IsMatch(digest??"",@"\Asha256:[0-9a-f]{64}\z"))throw new InvalidDataException("Brak SHA-256 z GitHuba.");
  return new Package{Tag=tag,Url=url,Hash=digest.Substring(7)};
 }
 static void Verify(Stream stream,string expected){
  using(var sha=SHA256.Create()){
   string actual=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
   if(!string.Equals(actual,expected,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Niezgodna suma SHA-256. Instalacja zatrzymana.");
  }
 }
 // Let Windows Attachment Services apply the user's security policy to the download.
 [ComImport,Guid("73db1241-1e85-4581-8e4f-a81e1d0f8c57"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IAttachmentExecute {
  void SetClientTitle([MarshalAs(UnmanagedType.LPWStr)]string title);
  void SetClientGuid(ref Guid guid);
  void SetLocalPath([MarshalAs(UnmanagedType.LPWStr)]string path);
  void SetFileName([MarshalAs(UnmanagedType.LPWStr)]string name);
  void SetSource([MarshalAs(UnmanagedType.LPWStr)]string url);
  void SetReferrer([MarshalAs(UnmanagedType.LPWStr)]string url);
  void CheckPolicy();
  void Prompt(IntPtr parent,int prompt,out int action);
  void Save();
 }
 static void ApplyWindowsPolicy(Package pkg){
  var type=Type.GetTypeFromCLSID(new Guid("4125DD96-E03A-4103-8F70-E0597D803B9C"),true);
  var attachment=(IAttachmentExecute)Activator.CreateInstance(type);
  try{attachment.SetLocalPath(pkg.PathName);attachment.SetSource(pkg.Url);attachment.Save();}
  finally{Marshal.FinalReleaseComObject(attachment);}
 }
 static string UpdateDir=>Path.Combine(home,"updates");
 static void Discard(Package pkg){
  if(pkg==null||pkg.PathName==null)return;
  try{File.Delete(pkg.PathName);Directory.Delete(Path.GetDirectoryName(pkg.PathName));}catch{}
 }
 void ConfigureUpdates(bool enabled){
  automatic=enabled&&installed;
  updateTimer.Stop();
  if(automatic){updateTimer.Start();_=Updater(true,true);}
  else{
   Discard(pending);pending=null;
   Send("update",new{text=installed?"Aktualizacje automatyczne wyłączone.":"Wersja przenośna. Zainstaluj program, aby włączyć automat."});
  }
 }
 async Task Updater(bool download,bool background=false){
  if(updating||closing)return;
  if(pending!=null){if(download)Close();else ReadyMessage();return;}
  updating=true;
  Package pkg=null;
  try{
   Send("update",new{text="Sprawdzam GitHub…",busy=true});
   if(github.DefaultRequestHeaders.UserAgent.Count==0)github.DefaultRequestHeaders.UserAgent.ParseAdd("Aurum-Remnants/"+VersionString);
   pkg=SelectRelease(await github.GetStringAsync("https://api.github.com/repos/"+Repo+"/releases/latest"));
   if(closing||(background&&!automatic))return;
   if(pkg==null){Send("update",new{text="Masz aktualną wersję "+VersionString+"."});return;}
   if(!download){Send("update",new{text="Dostępna wersja "+pkg.Tag+".",available=true});return;}
   Send("update",new{text="Pobieram "+pkg.Tag+" i sprawdzam SHA-256…",busy=true});
   var data=await github.GetByteArrayAsync(pkg.Url);
   if(closing||(background&&!automatic))return;
   using(var stream=new MemoryStream(data))Verify(stream,pkg.Hash);
   string folder=Path.Combine(UpdateDir,Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(folder);
   pkg.PathName=Path.Combine(folder,SetupName);
   using(var file=new FileStream(pkg.PathName,FileMode.CreateNew,FileAccess.Write,FileShare.None))file.Write(data,0,data.Length);
   ApplyWindowsPolicy(pkg);
   if(closing||(background&&!automatic))return;
   pending=pkg;
   ReadyMessage();
   if(!background)Close();
  }catch(Exception e){if(!closing&&(!background||automatic))Send("update",new{text="GitHub • "+e.Message});}
  finally{if(pkg!=pending)Discard(pkg);updating=false;}
 }
 void ReadyMessage(){Send("update",new{text=pending.Tag+" • sprawdzono SHA-256. Instalacja przy zamknięciu.",available=true,ready=true});}
 static void ApplyPending(){
  if(pending==null)return;
  try{
   using(var file=File.Open(pending.PathName,FileMode.Open,FileAccess.Read,FileShare.Read)){
    Verify(file,pending.Hash);
    bool upgrade=File.Exists(Path.Combine(root,"installed.txt"));
    Process.Start(new ProcessStartInfo(pending.PathName,upgrade?"/SILENT /NORESTART":""){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(pending.PathName)});
   }
  }catch(Exception e){MessageBox.Show("Nie uruchomiono aktualizacji. "+e.Message,"Aurum");}
 }
 static void CleanDownloads(){
  try{
   if(!Directory.Exists(UpdateDir))return;
   foreach(string folder in Directory.GetDirectories(UpdateDir)){
    if(!Guid.TryParseExact(Path.GetFileName(folder),"N",out var id)||(File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)continue;
    var file=Path.Combine(folder,SetupName);
    if(File.GetLastWriteTimeUtc(file)<DateTime.UtcNow.AddHours(-1))Discard(new Package{PathName=file});
   }
  }catch{}
 }
 // Runs without opening the overlay, accessing the network or changing user settings.
 static int UpdateTests(){
  try{
   string hash="ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
   string tag="v999.0.0";
   var fixture=new JavaScriptSerializer().Serialize(new{tag_name=tag,draft=false,prerelease=false,assets=new[]{new{name=SetupName,state="uploaded",digest="sha256:"+hash,uploader=new{login="github-actions[bot]"},browser_download_url=Releases+tag+"/"+SetupName}}});
   if(SelectRelease(fixture).Hash!=hash||SelectRelease(fixture.Replace(tag,"v0.0.1"))!=null||SelectRelease(fixture.Replace(tag,"v"+VersionString))!=null)return 1;
   foreach(string bad in new[]{fixture.Replace(Repo,"other/Aurum-Remnants"),fixture.Replace("github-actions","other"),fixture.Replace(hash,"abc"),fixture.Replace("false","true")}){
    try{SelectRelease(bad);return 2;}catch(InvalidDataException){}
   }
   Verify(new MemoryStream(new byte[]{97,98,99}),hash);
   try{Verify(new MemoryStream(new byte[]{97,98}),hash);return 3;}catch(InvalidDataException){}
   return 0;
  }catch{return 4;}
 }
}

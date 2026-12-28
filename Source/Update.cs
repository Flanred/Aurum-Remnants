using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Windows.Forms;
partial class App {
 const string VersionString="0.2.0";
 const string Archive="Aurum-Remnants-Win11-x64.zip";
 bool updating;
 static readonly HttpClient github=new HttpClient{Timeout=TimeSpan.FromSeconds(60),MaxResponseContentBufferSize=32000000};
 async Task Updater(string repo,bool download){
  if(updating)return;
  updating=true;
  try{
   if(!Regex.IsMatch(repo,@"\A[A-Za-z0-9][A-Za-z0-9-]{0,38}/Aurum-Remnants\z",RegexOptions.IgnoreCase))throw new Exception("Wpisz właściciela i nazwę repozytorium.");
   if(github.DefaultRequestHeaders.UserAgent.Count==0)github.DefaultRequestHeaders.UserAgent.ParseAdd("Aurum-Remnants/"+VersionString);
   string json;
   using(var response=await github.GetAsync("https://api.github.com/repos/"+repo+"/releases/latest")){
    if(response.StatusCode==HttpStatusCode.NotFound)throw new Exception("Nie znaleziono publicznego wydania. Sprawdź adres i zakładkę Releases.");
    response.EnsureSuccessStatusCode();json=await response.Content.ReadAsStringAsync();
   }
   var release=js.Deserialize<Dictionary<string,object>>(json);
   var tag=(string)release["tag_name"];
   if(!Regex.IsMatch(tag,@"\Av\d+\.\d+\.\d+\z"))throw new Exception("Nieobsługiwany numer wydania.");
   if(new Version(tag.Substring(1))<=new Version(VersionString)){Send("update",new{text="Masz aktualną wersję "+VersionString});return;}
   var asset=js.ConvertToType<Dictionary<string,object>[]>(release["assets"]).FirstOrDefault(a=>(string)a["name"]==Archive);
   if(asset==null)throw new Exception("Wydanie nie zawiera paczki Windows.");
   if(!download){Send("update",new{text="Dostępna wersja "+tag,available=true});return;}
   if(MessageBox.Show(this,"Pobrać "+tag+" z github.com/"+repo+" do nowego folderu? Sprawdź, czy ufasz właścicielowi.","Aurum",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes){Send("update",new{text="Anulowano pobieranie.",available=true});return;}
   string url="https://github.com/"+repo+"/releases/download/"+tag+"/"+Archive;
   string digest=asset.ContainsKey("digest")?asset["digest"] as string:null;
   string hash=(digest??"").StartsWith("sha256:")?digest.Substring(7):(await github.GetStringAsync(url+".sha256")).Trim().Split(' ')[0];
   if(!Regex.IsMatch(hash,@"\A[0-9a-fA-F]{64}\z"))throw new Exception("Brakuje sumy kontrolnej SHA-256.");
   var data=await github.GetByteArrayAsync(url);
   using(var sha=SHA256.Create()){
    if(!String.Equals(BitConverter.ToString(sha.ComputeHash(data)).Replace("-",""),hash,StringComparison.OrdinalIgnoreCase))throw new Exception("Niezgodna suma pliku. Zatrzymano aktualizację.");
   }
   var folder=Path.Combine(home,"versions",tag+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
   await Task.Run(()=>Unpack(data,folder));
   Send("update",new{text="Zapisano "+tag+". Zamknij starszą wersję i uruchom Aurum-Remnants.exe z nowego folderu."});
   System.Diagnostics.Process.Start("explorer.exe","\""+folder+"\"");
  }catch(Exception e){Send("update",new{text="GitHub • "+e.Message});}
  finally{updating=false;}
 }
 static void Unpack(byte[] data,string folder){
  Directory.CreateDirectory(folder);
  long total=0;
  using(var zip=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read)){
   foreach(var f in zip.Entries){
    if(f.Name.Length==0)continue;
    var name=f.FullName.Replace('/','\\');
    if(name.Contains(":")||name.Contains("..")||Path.IsPathRooted(name)||(total+=f.Length)>64000000)throw new InvalidDataException("Błędna paczka.");
    var path=Path.GetFullPath(Path.Combine(folder,name));
    if(!path.StartsWith(folder+"\\",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    using(var src=f.Open())using(var dst=File.Open(path,FileMode.CreateNew,FileAccess.Write))src.CopyTo(dst);
   }
  }
  if(!File.Exists(Path.Combine(folder,"Aurum-Remnants.exe")))throw new InvalidDataException("Brak programu.");
 }
}

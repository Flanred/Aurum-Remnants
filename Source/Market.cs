using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;
partial class App {
 readonly Timer refresh=new Timer{Interval=300000};
 string league="";
 bool closing;
 DateTime cooldown;
 class Cached {public string ETag,Body;public DateTime Until;}
 readonly Dictionary<string,Cached> cache=new Dictionary<string,Cached>();
 const string site="https://poe.ninja/poe2/api/economy/";
 const string categories="Currency Runes LineageSupportGems UncutGems Verisium Expedition Ritual SoulCores Idols Essences Abyss Breach Delirium Fragments Forgemarks UniqueWeapons UniqueArmours UniqueAccessories UniqueFlasks UniqueCharms UniqueJewels UniqueSanctumRelics UniqueTablets PrecursorTablets";
 async Task<string> Fetch(string url){
  Cached c;
  if(cache.TryGetValue(url,out c)&&DateTime.UtcNow<c.Until)return c.Body;
  if(DateTime.UtcNow<cooldown)return null;
  using(var req=new HttpRequestMessage(HttpMethod.Get,url)){
   if(c!=null&&c.ETag!=null)req.Headers.TryAddWithoutValidation("If-None-Match",c.ETag);
   using(var resp=await client.SendAsync(req)){
    if((int)resp.StatusCode==429||(int)resp.StatusCode==403){
     var retry=resp.Headers.RetryAfter;
     cooldown=retry?.Date?.UtcDateTime??DateTime.UtcNow.Add(retry?.Delta??TimeSpan.FromMinutes(5));return null;
    }
    if(resp.StatusCode!=HttpStatusCode.NotModified){
     if(!resp.IsSuccessStatusCode)return null;
     string raw=await resp.Content.ReadAsStringAsync();
     if(!raw.TrimStart().StartsWith(url.EndsWith("leagues")?"[":"{"))return null;
     c=new Cached{Body=raw};
     System.Collections.Generic.IEnumerable<string> tags;
     if(resp.Headers.TryGetValues("ETag",out tags))foreach(var v in tags){c.ETag=v;break;}
    }
    if(c==null)return null;
    var age=resp.Headers.Age??TimeSpan.Zero;
    c.Until=DateTime.UtcNow.Add((resp.Headers.CacheControl?.MaxAge??TimeSpan.FromMinutes(5))-age);
    if(resp.Headers.CacheControl?.NoStore!=true)cache[url]=c;
    return c.Body;
   }
  }
 }
 // One conditional request for all leagues. No screen data or search terms.
 const string gemUrl="https://oracle.pushka.biz/api/v1/gem-prices";
 DateTime nextGems;
 string gemTag;
 async Task RefreshGems(){
  if(closing||DateTime.UtcNow<nextGems)return;
  nextGems=DateTime.UtcNow.AddMinutes(30);
  try{
   using(var req=new HttpRequestMessage(HttpMethod.Get,gemUrl)){
    if(gemTag!=null)req.Headers.TryAddWithoutValidation("If-None-Match",gemTag);
    using(var resp=await client.SendAsync(req)){
     if(resp.StatusCode==HttpStatusCode.NotModified){
      nextGems=DateTime.UtcNow.AddHours(6);return;
     }
     if(!resp.IsSuccessStatusCode){
      var retry=resp.Headers.RetryAfter;
      var wait=retry?.Date?.UtcDateTime??DateTime.UtcNow.Add(retry?.Delta??TimeSpan.Zero);
      if(wait>nextGems)nextGems=wait;
      throw new HttpRequestException();
     }
     var raw=await resp.Content.ReadAsStringAsync();
     if(closing)return;
     if(raw.Length>250000||!raw.TrimStart().StartsWith("{"))throw new FormatException();
     Send("gemPrices",raw);
     gemTag=resp.Headers.ETag?.ToString();
     nextGems=DateTime.UtcNow.AddHours(6);
    }
   }
  }catch{if(!closing)Send("gemUnavailable",true);}
 }
 async Task Market(string requested){
  if(fetching||closing)return;
  if(requested!=league)return;
  fetching=true;
  _=RefreshGems();
  int ok=0;
  Send("start",requested);
  try{
   try{var ls=await Fetch(site+"leagues");if(ls!=null)Send("leagues",ls);}catch{}
   foreach(var type in categories.Split(' ')){
    if(closing||requested!=league)break;
    var path=type.StartsWith("Unique")||type=="PrecursorTablets"?"stash/current/item":"exchange/current";
    string url=site+path+"/overview?league="+Uri.EscapeDataString(requested)+"&type="+type;
    try{
     var raw=await Fetch(url);
     if(raw!=null&&requested==league&&!closing){Send("feed",new{league=requested,type,raw});ok++;}
    }catch{}
    if(DateTime.UtcNow<cooldown)break;
    await Task.Delay(450);
   }
  }finally{
   fetching=false;
   if(!closing){
    if(league!=requested){cache.Clear();_=Market(league);}
    else Send("end",new{league,ok,limit=DateTime.UtcNow<cooldown});
   }
  }
 }
}

using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;

class Badge:Form{
 protected override bool ShowWithoutActivation=>true;
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x080800A0;return c;}}
 public Badge(int x,int y,string text,Color color,int scale){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;BackColor=Color.FromArgb(16,16,19);Opacity=.96;
  Font=new Font("Segoe UI",scale,FontStyle.Bold,GraphicsUnit.Pixel);
  Size=new Size(Math.Max(110,TextRenderer.MeasureText(text,Font).Width+26),scale+14);
  Location=new Point(x,y-Height/2);
  Paint+=(s,e)=>{using(var p=new Pen(color)){e.Graphics.DrawRectangle(p,0,0,Width-1,Height-1);e.Graphics.FillRectangle(p.Brush,0,0,4,Height);}
   TextRenderer.DrawText(e.Graphics,text,Font,ClientRectangle,color,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);};
 }
}
partial class App:Form{
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr value);
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int sz);
 [DllImport("dwmapi.dll")] static extern int DwmFlush();
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AurumPoE2");
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string state=Path.Combine(home,"remnants.json");
 JavaScriptSerializer js=new JavaScriptSerializer{MaxJsonLength=32000000,RecursionLimit=60};
 WebView2 view=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=Color.FromArgb(16,16,18)};
 List<Badge> badges=new List<Badge>();
 Timer timer=new Timer();
 NotifyIcon tray;
 Rectangle screen; int dx,dy;
 bool busy,ready,fetching;int generation; Ocr engine;
 static HttpClient client=new HttpClient(new HttpClientHandler{AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate}){Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=6000000};
 [STAThread]static void Main(string[] args){
  if(args.Length==1&&args[0]=="--test-updater"){Environment.ExitCode=UpdateTests();return;}
  Environment.SetEnvironmentVariable("OMP_THREAD_LIMIT","1",EnvironmentVariableTarget.Process);
  SetProcessDpiAwarenessContext((IntPtr)(-4));Application.EnableVisualStyles();
  using(var mutex=new System.Threading.Mutex(true,"Local\\AurumPoE2_v1",out var first)){
   if(!first){MessageBox.Show("Aurum jest już uruchomiony. Użyj klawisza panelu (domyślnie F8).");return;}
   try{Directory.CreateDirectory(home);CleanDownloads();Application.Run(new App());}catch(Exception e){MessageBox.Show(e.Message,"Aurum");}
  }
  ApplyPending();
 }
 public App(){
  var id=File.Exists(root+"github.txt")?File.ReadAllText(root+"github.txt").Trim():"";
  client.DefaultRequestHeaders.UserAgent.ParseAdd("Aurum-Remnants/"+VersionString+" (PoE2; +https://github.com/"+(System.Text.RegularExpressions.Regex.IsMatch(id,@"^[A-Za-z0-9-]+/Aurum-Remnants$")?id+"/issues":"search?q=Aurum-Remnants")+")");
  screen=Screen.PrimaryScreen.Bounds;Text="AURUM    /    PoE 2      •      "+VersionString;
  MinimumSize=new Size(780,580);Size=new Size(895,740);StartPosition=FormStartPosition.CenterScreen;
  BackColor=view.DefaultBackgroundColor;Controls.Add(view);TopMost=true;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  tray=new NotifyIcon{Icon=Icon,Text="Aurum • PoE 2",Visible=true};
  tray.DoubleClick+=(s,e)=>Panel();
  tray.ContextMenuStrip=new ContextMenuStrip();
  tray.ContextMenuStrip.Items.Add("Otwórz panel",null,(s,e)=>Panel());
  tray.ContextMenuStrip.Items.Add("Zakończ",null,(s,e)=>Close());
  FormClosed+=(s,e)=>{tray.Visible=false;tray.Dispose();if(!busy)engine?.Dispose();};
  timer.Tick+=(s,e)=>CancelScan();
  updateTimer.Tick+=async(s,e)=>await Updater(true,true);
  refresh.Tick+=async(s,e)=>await Market(league);
  FormClosing+=(s,e)=>{closing=true;updateTimer.Stop();refresh.Stop();CancelScan();for(int i=1;i<=2;i++)UnregisterHotKey(Handle,i);};
  Shown+=async(s,e)=>{
   try{
    int dark=1;DwmSetWindowAttribute(Handle,20,ref dark,4);
    var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(home,"WebView"));
    await view.EnsureCoreWebView2Async(env);
    var core=view.CoreWebView2;core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;
    core.Settings.AreBrowserAcceleratorKeysEnabled=false;
    core.NewWindowRequested+=(a,b)=>b.Handled=true;
    core.NavigationStarting+=(a,b)=>{if(ready||(b.Uri!="about:blank"&&!b.Uri.StartsWith("data:text/html")))b.Cancel=true;};
    core.WebMessageReceived+=async(a,b)=>{try{await MessageFromUI(js.Deserialize<Dictionary<string,object>>(b.WebMessageAsJson));}catch(Exception ex){Error(ex.Message);}};
    core.NavigateToString(File.ReadAllText(root+"panel.html"));
   }catch(Exception ex){MessageBox.Show("Sprawdź instalację WebView2 Runtime oraz komplet plików.\n"+ex.Message);Close();}
  };
 }
 void Send(string key,object value){if(!IsDisposed&&!view.IsDisposed&&view.CoreWebView2!=null)view.CoreWebView2.PostWebMessageAsJson(js.Serialize(new{key,value}));}
 void Error(string s){Panel();Send("error",s);}
 void Clear(){timer.Stop();foreach(var b in badges)b.Dispose();badges.Clear();}
 void Panel(){CancelScan();Show();WindowState=FormWindowState.Normal;Activate();SetForegroundWindow(Handle);}
 void KeysSet(int[] keys){
  for(int i=1;i<=2;i++)UnregisterHotKey(Handle,i);
  for(int i=0;i<2;i++){
   int key=keys[i];if(key<1||key>11||!RegisterHotKey(Handle,i+1,0x4000,(uint)(111+key)))Send("error","Skrót F"+key+" jest zajęty. Zmień go w ustawieniach.");
  }
 }

 // WM_INPUT observes button-down events while a scan is pending or labels are visible.
 // No mouse hook, no interception of game input, no cursor coordinates are retained.
 [StructLayout(LayoutKind.Sequential)] struct RawDevice { public ushort page,usage; public uint flags; public IntPtr target; }
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(RawDevice[] d,uint n,uint size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h,uint command,IntPtr data,ref uint size,uint header);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 bool listening;
 Timer fallback=new Timer{Interval=16};
 int lastButtons;
 int Buttons(){int m=0;foreach(int k in new[]{1,2,4,5,6})if(GetAsyncKeyState(k)<0)m|=1<<k;return m;}
 void Listen(bool on){
  if(listening==on)return;
  listening=on;
  var rid=new RawDevice{page=1,usage=2,flags=on?0x100u:1u,target=on?Handle:IntPtr.Zero};
  bool ok=RegisterRawInputDevices(new[]{rid},1,(uint)Marshal.SizeOf(typeof(RawDevice)));
  fallback.Stop();fallback.Tick-=PollMouse;
  if(on&&!ok){lastButtons=Buttons();fallback.Tick+=PollMouse;fallback.Start();}
 }
 void PollMouse(object a,EventArgs e){int m=Buttons();if((m&~lastButtons)!=0)CancelScan();lastButtons=m;}
 unsafe bool MouseDownEvent(IntPtr lParam){
  const uint Header=24; // x64 RAWINPUTHEADER
  byte* buf=stackalloc byte[128];uint size=128;
  uint n=GetRawInputData(lParam,0x10000003,(IntPtr)buf,ref size,Header);
  return n!=uint.MaxValue && n>=Header+6 && *(uint*)buf==0 && ((*(ushort*)(buf+Header+4))&0x155)!=0;
 }
 void CancelScan(){generation++;Listen(false);Clear();}
 protected override void WndProc(ref Message m){
  if(m.Msg==0xff && listening && MouseDownEvent(m.LParam))CancelScan();
  if(m.Msg==0x312&&ready){
   if(m.WParam.ToInt32()==1)_=Scan();
   else if(Visible&&WindowState!=FormWindowState.Minimized)Hide();else Panel();
   return;
  }
  base.WndProc(ref m);
 }
 async Task Scan(){
  if(busy||closing)return;
  busy=true;CancelScan();int gen=generation;
  try{
   Hide();Listen(true);await Task.Delay(100);if(gen!=generation||closing)return;DwmFlush();
   int h=screen.Height,w=(int)Math.Round(466*h/864.0);h=(int)(h*.71);
   var crop=new Rectangle(screen.Left+dx,screen.Top+dy,w,h);
   byte[] data;
   using(var bmp=new Bitmap(w,h,PixelFormat.Format24bppRgb)){
    using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(crop.Location,Point.Empty,crop.Size);
    data=Gray(bmp);
   }
   var rows=await Task.Run(()=>Engine().Read(data,w,h));
   if(gen!=generation||closing)return;
   if(rows.Count==0){
    var b=new Badge(crop.Right,crop.Top+175,"Brak odczytu",Color.Wheat,15);
    badges.Add(b);b.Show();timer.Interval=2300;timer.Start();
   }else Send("rows",new{rows,gen,x=w+dx,y=dy});
  }catch(Exception e){if(gen==generation&&!closing)Error("Sprawdź pakiet Visual C++ x64 i pliki OCR. "+e.Message);}
  finally{busy=false;}
 }
 Ocr Engine(){if(engine==null)engine=new Ocr(root+"tessdata");return engine;}
 static unsafe byte[] Gray(Bitmap bmp){
  int w=bmp.Width,h=bmp.Height;byte[] a=new byte[w*h];
  var d=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
  for(int y=0;y<h;y++){byte* p=(byte*)d.Scan0+y*d.Stride;for(int x=0;x<w;x++,p+=3)a[y*w+x]=(byte)((p[0]+p[1]+p[2])/3);}
  bmp.UnlockBits(d);return a;
 }
 async Task MessageFromUI(Dictionary<string,object> d){
  string op=(string)d["op"];
  switch(op){
   case "init":
    string json=File.Exists(state)?File.ReadAllText(state):"{}";
    ready=true;
    Send("init",new{json,installed,version=VersionString});break;
   case "save":
    File.WriteAllText(state+".tmp",(string)d["json"]);
    if(File.Exists(state))File.Replace(state+".tmp",state,state+".bak");else File.Move(state+".tmp",state);break;
   case "settings":
    dx=(int)d["dx"];dy=(int)d["dy"];KeysSet(js.ConvertToType<int[]>(d["keys"]));break;
   case "hide":Hide();break;
   case "clear":CancelScan();break;
   case "auto":ConfigureUpdates((bool)d["enabled"]);break;
   case "github":await Updater((bool)d["download"]);break;
   case "test":{
    CancelScan();Hide();Listen(true);
    int[] y={207,287,334,382};int[] v={2500,750,500,250};
    for(int i=0;i<4;i++){
     var b=new Badge(screen.Left+582,screen.Top+y[i],"TEST   "+v[i]+" c",i==0?Color.FromArgb(243,204,129):Color.FromArgb(201,223,217),16);
     badges.Add(b);b.Show();
    }
    timer.Interval=6000;timer.Start();break;}

   case "market":
    var requested=(string)d["league"];
    if(requested.Length>0&&requested.Length<100){
     league=requested;refresh.Stop();refresh.Start();await Market(league);
    }
    break;
   case "badges":{
    if((int)d["gen"]!=generation)return;Clear();
    foreach(var item in js.ConvertToType<Dictionary<string,object>[]>(d["list"])){
     var b=new Badge(screen.Left+(int)d["x"],screen.Top+(int)item["y"],(string)item["text"],ColorTranslator.FromHtml((string)item["color"]),(int)d["size"]);
     badges.Add(b);b.Show();
    }
    if((bool)d["alert"])System.Media.SystemSounds.Asterisk.Play();
    if((int)d["ms"]>0){timer.Interval=(int)d["ms"];timer.Start();}break;}
  }
 }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.IO;
using System.Text;
public class Ocr:IDisposable {
#if CHECK
 const string L="libtesseract.so.5";
#else
 const string L="tesseract50.dll";
#endif
 [DllImport(L)] static extern IntPtr TessBaseAPICreate();
 [DllImport(L)] static extern void TessBaseAPIDelete(IntPtr p);
 [DllImport(L)] static extern int TessBaseAPIInit3(IntPtr p,byte[] path,string lang);
 [DllImport(L)] static extern void TessBaseAPISetPageSegMode(IntPtr p,int mode);
 [DllImport(L)] static extern void TessBaseAPISetImage(IntPtr p,IntPtr data,int w,int h,int bpp,int stride);
 [DllImport(L)] static extern IntPtr TessBaseAPIGetUTF8Text(IntPtr p);
 [DllImport(L)] static extern int TessBaseAPIMeanTextConf(IntPtr p);
 [DllImport(L)] static extern void TessDeleteText(IntPtr t);
 IntPtr ptr;
 public Ocr(string dir){
  ptr=TessBaseAPICreate();
  if(TessBaseAPIInit3(ptr,Encoding.UTF8.GetBytes(dir+"\0"),"eng")!=0)throw new Exception("Nie można wczytać tessdata/eng.traineddata");
  TessBaseAPISetPageSegMode(ptr,7);
 }
 public void Dispose(){if(ptr!=IntPtr.Zero)TessBaseAPIDelete(ptr);ptr=IntPtr.Zero;}
 public int conf;
 public unsafe string Text(byte[] gray,int w,int h,int x0,int y0,int x1,int y1,int cut=128){
  x0=Math.Max(0,x0);x1=Math.Min(x1,w);y0=Math.Max(0,y0);y1=Math.Min(y1,h);
  if(x1<=x0||y1<=y0)return "";
  int s=Math.Max(2,Math.Min(6,80/(y1-y0))),W=(x1-x0)*s+24,H=(y1-y0)*s+24;
  byte[] pixels=Enumerable.Repeat((byte)255,W*H).ToArray();
  for(int j=0;j<H-24;j++)for(int i=0;i<W-24;i++){
   double fx=(double)i/s,fy=(double)j/s;
   int x=x0+(int)fx,y=y0+(int)fy,r=Math.Min(x+1,x1-1),b=Math.Min(y+1,y1-1);
   fx-=(int)fx;fy-=(int)fy;
   double val=(1-fy)*((1-fx)*gray[y*w+x]+fx*gray[y*w+r])+fy*((1-fx)*gray[b*w+x]+fx*gray[b*w+r]);
   pixels[(j+12)*W+i+12]=(byte)Math.Max(0,Math.Min(255,128+(val-cut)*3));
  }
  fixed(byte* d=pixels){
   TessBaseAPISetImage(ptr,(IntPtr)d,W,H,1,W);
   var p=TessBaseAPIGetUTF8Text(ptr);if(p==IntPtr.Zero)return "";
   conf=TessBaseAPIMeanTextConf(ptr);
   try{int len=0;while(Marshal.ReadByte(p,len)!=0)len++;var bytes=new byte[len];Marshal.Copy(p,bytes,0,len);return Encoding.UTF8.GetString(bytes).Trim();}finally{TessDeleteText(p);}
  }
 }
 public List<object> Read(byte[] a,int w,int h){
  double s=w/466.0;
  Func<double,int> px=v=>(int)Math.Round(v*s);
  int left=px(43),right=px(432);
  var rows=new List<object>(); int start=-1;
  for(int y=px(118);y<h;y++){
   int sum=0; for(int x=left;x<right;x++)sum+=a[y*w+x];
   if(sum/(right-left)>114 && y<h-1){ if(start<0)start=y;continue; }
   int top=start;start=-1;
   if(top<0||y-top<px(26)||y-top>px(68))continue;
   bool wrap=y-top>px(45);
   int mid=y-px(15),ly=mid-px(10),hy=mid+px(10);
   int first=right,last=0;
   for(int x=right-1;x>=(wrap?left:px(111));x--){
    bool dark=false;for(int z=ly;z<=hy;z++)if(a[z*w+x]<92){dark=true;break;}
    if(dark){first=x;if(last==0)last=x;}
    if((last==0?right:first)-x>px(10))break;
   }
   if(last-first<px(12))continue;
   int n=0;
   for(int i=0;i<11;i++){
    int x0=px(45+i*32.5),x1=x0+px(23);if(!wrap&&x1>first)break;
    int hits=0;
    for(int z=top+px(4);z<top+px(25);z++)for(int x=x0;x<x1;x++)if(a[z*w+x]<108)hits++;
    if(hits<12*s*s)break;n++;
   }
   string raw=Text(a,w,h,first-px(3),ly,last+px(4),hy,107);
   int score=conf;
   string alt=Text(a,w,h,first-px(3),ly,last+px(4),hy,127);
   int altScore=conf;
   string third="";
   if(raw!=alt||score<65||altScore<65)third=Text(a,w,h,first-px(3),ly,last+px(4),hy,91);
   if(raw.Length+alt.Length+third.Length==0)continue;
   rows.Add(new {raw,alt,score,altScore,third,thirdScore=conf,n,y=mid});
#if CHECK
   Console.WriteLine($"{top}-{y} {first}-{last} {raw} ({score}) / {alt} ({conf}) runes={n}");
#endif
  }
  return rows;
 }
}

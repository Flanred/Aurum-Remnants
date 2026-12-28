using System;using System.IO;using System.Text.Json;
class Check{static void Main(string[] args){
 var a=File.ReadAllBytes("test.rgb");
 using(var o=new Ocr("win/tessdata"))foreach(double scale in new[]{1.0,1.25}){
 int w=(int)Math.Round(466*scale),h=(int)(864*scale*.71);byte[] b=new byte[w*h];
 Func<int,int,int> gray=(x,y)=>{int i=(y*1536+x)*3;return (a[i]+a[i+1]+a[i+2])/3;};
 for(int y=0;y<h;y++)for(int x=0;x<w;x++){
 int u=(int)(x/scale),v=(int)(y/scale);double f=x/scale-u,g=y/scale-v;
 b[y*w+x]=(byte)((1-g)*((1-f)*gray(u,v)+f*gray(u+1,v))+g*((1-f)*gray(u,v+1)+f*gray(u+1,v+1)));
 }
 var rows=o.Read(b,w,h);File.WriteAllText(scale==1?"ocr.json":"ocr1080.json",JsonSerializer.Serialize(rows));
 }
}}

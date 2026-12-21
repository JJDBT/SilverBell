using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Reflection;

// Original cels stay at their native resolution until a single fixed DPI conversion.
// Local exposure sheets replace the eyelids and hands, never the rest of the face.
sealed class Cels {
 const int Cell=627;
 readonly Bitmap half=Load("half.png"),closed=Load("blink.png");
 static Bitmap Load(string name){return new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream(name));}
 readonly Bitmap[] poses=new Bitmap[8];
 readonly Bitmap[,] eyes=new Bitmap[3,2];
 readonly Bitmap[,] hands=new Bitmap[2,KeyRhythm.Steps+1];

 Bitmap output,body;
 readonly System.Collections.Generic.Dictionary<int,Bitmap> workLayers=new System.Collections.Generic.Dictionary<int,Bitmap>();
 public void Warm(Bitmap art,double scale){
   // Render the first cycle before the window opens to avoid a pause at the first keystroke.
   for(int t=0;t<=2200;t+=40)Render(art,1,t,scale);
 }
 int lastHands=-1;
 int previous=-1;
 static Bitmap Canvas(int w,int h){return new Bitmap(w,h,PixelFormat.Format32bppPArgb);}
 static Bitmap Crop(Bitmap src,int k,Rectangle region){
  var b=Canvas(region.Width,region.Height);
  region.Offset(k%2*Cell,k/2*Cell);
  using(var g=Graphics.FromImage(b)){
   g.CompositingMode=CompositingMode.SourceCopy;
   g.DrawImageUnscaled(src,-region.X,-region.Y);
  }
  return b;
 }
 static readonly Rectangle[] EyeRects={new Rectangle(191,253,249,110),new Rectangle(196,303,248,89),new Rectangle(155,244,278,100)};
 static readonly Rectangle[] HandRects={new Rectangle(237,480,84,76),new Rectangle(305,479,101,82)};
 static Bitmap EyePair(Bitmap source,int k){
  var r=EyeRects[k];
  var result=Crop(source,k,r);
  int[,] ellipses={{251,332,57,39,388,301,57,43},{252,361,59,35,386,344,57,38},{212,292,63,41,371,294,65,41}};
  double[,] slopes={{-.22,-.23},{.17,-.25},{-.16,.12}};
  var data=result.LockBits(new Rectangle(0,0,r.Width,r.Height),ImageLockMode.ReadWrite,result.PixelFormat);
  byte[] buf=new byte[data.Stride*r.Height];System.Runtime.InteropServices.Marshal.Copy(data.Scan0,buf,0,buf.Length);
  for(int j=0;j<r.Height;j++)for(int i=0;i<r.Width;i++){
   double a=0;
   for(int eye=0;eye<2;eye++){
    int b=eye*4;
    double dx=i+r.X-ellipses[k,b],dy=j+r.Y-ellipses[k,b+1]-dx*slopes[k,eye];
    double xx=dx/ellipses[k,b+2],yy=dy/ellipses[k,b+3];
    a=Math.Max(a,Math.Min(1,(1-xx*xx-yy*yy)*3.1));
   }
   a*=Math.Min(1,Math.Min(j,r.Height-j-1)/6.0);
   for(int ch=0;ch<4;ch++){int z=j*data.Stride+i*4+ch;buf[z]=(byte)Math.Round(buf[z]*a);}
  }
  System.Runtime.InteropServices.Marshal.Copy(buf,0,data.Scan0,buf.Length);result.UnlockBits(data);return result;
 }
 void Prep(Bitmap art,int k){
  if(poses[k]!=null)return;
  poses[k]=Crop(art,k%4,new Rectangle(0,0,Cell,Cell));
  if(k>=3)return;
  for(int i=0;i<2;i++)eyes[k,i]=EyePair(i==0?half:closed,k);
  if(k!=1)return;
  BuildHands();
 }
 // The outlines below follow the original fingers in 627px cell coordinates.
 // The cloth, jewellery and keyboard never enter the moving sprites.
 static GraphicsPath Palm(int side){
  var p=new GraphicsPath();
  if(side==0){
   p.AddBezier(248,511,258,507,269,501,284,501);
   p.AddBezier(284,501,300,501,313,513,319,522);
   p.AddBezier(319,522,315,527,313,539,305,540);
   p.AddBezier(305,540,298,539,297,535,298,531);
   p.AddLine(298,531,291,529);
   p.AddBezier(291,529,287,540,283,548,276,547);
   p.AddBezier(276,547,271,547,273,542,274,535);
   p.AddBezier(274,535,269,547,262,547,257,540);
   p.AddLine(257,540,248,511);
  }else{
   p.AddBezier(313,545,316,526,320,515,331,510);
   p.AddBezier(331,510,345,502,350,499,362,503);
   p.AddBezier(362,503,382,510,389,514,396,529);
   p.AddBezier(396,529,389,535,391,544,389,549);
   p.AddBezier(389,549,380,551,366,547,358,542);
   p.AddBezier(358,542,353,550,349,554,343,553);
   p.AddBezier(343,553,340,553,340,549,341,545);
   p.AddBezier(341,545,336,553,330,554,326,550);
   p.AddLine(326,550,327,542);
   p.AddBezier(327,542,322,549,316,549,313,545);
  }
  p.CloseFigure();return p;
 }
 static Bitmap FingerLayer(Bitmap src,GraphicsPath p){
  var cel=Canvas(Cell,Cell);
  using(var g=Graphics.FromImage(cel))using(var brush=new TextureBrush(src)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.FillPath(brush,p);
  }
  return cel;
 }
 void BuildHands(){
  // Use the exposed background from the lifted-finger cel only under the fingers.
  using(var plate=Crop(closed,1,new Rectangle(0,0,Cell,Cell)))
  using(var bg=Graphics.FromImage(poses[1])){
   for(int h=0;h<2;h++){
    using(var path=Palm(h))
    using(var layer=FingerLayer(poses[1],path)){
     using(var trim=new Pen(Color.Black,2f))using(var outline=(GraphicsPath)path.Clone()){
      outline.Widen(trim);bg.SetClip(path);bg.SetClip(outline,CombineMode.Union);
     }
     bg.IntersectClip(h==0?new Rectangle(245,516,77,37):new Rectangle(311,520,75,39));
     bg.DrawImageUnscaled(plate,0,0);bg.ResetClip();
     var r=HandRects[h];
     for(int i=0;i<=KeyRhythm.Steps;i++){
      var cel=hands[h,i]=Canvas(r.Width,r.Height);
      using(var g=Graphics.FromImage(cel)){
       g.InterpolationMode=InterpolationMode.HighQualityBilinear;
       g.PixelOffsetMode=PixelOffsetMode.Half;
       int px=h==0?309:391,py=h==0?517:531;
       g.TranslateTransform(px-r.X,py-r.Y);
       g.RotateTransform((h==0?10.5f:7.8f)*i/KeyRhythm.Steps);
       g.TranslateTransform(-px,-py);
       g.DrawImage(layer,new Rectangle(0,0,Cell,Cell),0,0,Cell,Cell,GraphicsUnit.Pixel);
      }
     }
    }
   }
  }
 }
 // One quiet inhale, a short hold and a longer release. Entries are hundredths
 // of a logical pixel, sampled at 10 Hz with subpixel registration between frames.
 static readonly int[] Rise={0,0,1,2,4,7,10,14,18,23,28,33,38,43,47,51,54,56,58,59,60,60,60,59,58,56,54,51,48,45,42,39,36,33,30,27,24,21,18,15,12,10,8,6,4,3,2,1,0,0};
 internal static double Lift(long ms){
  int n=(int)(ms%5000)/100;
  return (Rise[n]+(Rise[(n+1)%Rise.Length]-Rise[n])*(ms%100)/100.0)*.01;
 }
 public Bitmap Render(Bitmap art,int k,long ms,double scale){
  Prep(art,k);
  if(output!=null&&(output.Width!=(int)Math.Round(180*scale)||output.Height!=(int)Math.Round(173*scale))){
   output.Dispose();body.Dispose();output=body=null;
   foreach(var cached in workLayers.Values)cached.Dispose();
   workLayers.Clear();previous=lastHands=-1;
  }
  if(output==null){output=Canvas((int)Math.Round(180*scale),(int)Math.Round(173*scale));body=Canvas(output.Width,output.Height);}
  int blink=0;
  if(k<3){double v=Blink.Closure(ms);blink=v>.77?2:v>.17?1:0;}
  int left=k==1?KeyRhythm.Frame(ms,false):0,right=k==1?KeyRhythm.Frame(ms,true):0;
  int shift=(int)Math.Round(Lift(ms)*scale*24);
  int code=(k*3+blink)*1024+shift;
  int keys=left*64+right;
  if(previous==code && (k!=1||lastHands==keys))return k==1?output:body;
  lastHands=keys;
  float unit=(float)(scale*0.2605);
  float x=(float)(8.1*scale),y=(float)(8.8*scale),dy=shift/24f;
  Bitmap layer;
  if(k==1 && workLayers.TryGetValue(code,out layer)){previous=code;}
  else {
  layer=body;
  if(previous!=code){
  previous=code;
  using(var g=Graphics.FromImage(body)){
   g.Clear(Color.Transparent);
   g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;

   if(k==1){
    int seam=(int)Math.Round(y+unit*434);
    g.SetClip(new Rectangle(0,seam,body.Width,body.Height-seam));
    g.TranslateTransform(x,y);g.ScaleTransform(unit,unit);
    g.DrawImage(poses[k],new Rectangle(0,0,627,627),0,0,627,627,GraphicsUnit.Pixel);
    g.ResetTransform();g.SetClip(new Rectangle(0,0,body.Width,seam));
   }
   g.TranslateTransform(x,y-dy);g.ScaleTransform(unit,unit);
   g.DrawImage(poses[k],new Rectangle(0,0,627,627),0,0,627,627,GraphicsUnit.Pixel);
   if(blink>0){var rect=EyeRects[k];g.DrawImage(eyes[k,blink-1],rect,0,0,rect.Width,rect.Height,GraphicsUnit.Pixel);}
  }
  }
  if(k==1 && workLayers.Count<140){layer=workLayers[code]=(Bitmap)body.Clone();}
  }
  if(k!=1)return body;
  using(var g=Graphics.FromImage(output)){
   g.CompositingMode=CompositingMode.SourceCopy;g.DrawImageUnscaled(layer,0,0);
   g.CompositingMode=CompositingMode.SourceOver;
   g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   if(k==1){
    g.ResetTransform();g.TranslateTransform(x,y);g.ScaleTransform(unit,unit);

    for(int h=0;h<2;h++){
     int f=h==0?left:right;
     var r=HandRects[h];g.DrawImage(hands[h,f],r,0,0,r.Width,r.Height,GraphicsUnit.Pixel);
    }
    using(var fixedLid=new GraphicsPath()){
     fixedLid.AddPolygon(new[]{new Point(0,406),new Point(220,406),new Point(263,554),new Point(376,554),new Point(377,627),new Point(0,627)});
     g.SetClip(fixedLid);g.CompositingMode=CompositingMode.SourceCopy;
     g.DrawImage(poses[k],new Rectangle(0,402,385,225),0,402,385,225,GraphicsUnit.Pixel);
    }
   }
  }
  return output;
 }
}









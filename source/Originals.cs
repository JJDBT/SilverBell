using System;
using System.Drawing;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
// Runtime layers for the unmodified 1024px illustrations. Identify the connected
// paper around the silhouette, never key the white dress or hair by color alone.
partial class Dragon {
 sealed class Layer {
  public Bitmap image,detail; public Rectangle bounds;
 }
 readonly Dictionary<int,List<Layer>> originals=new Dictionary<int,List<Layer>>();
 const int Side=1024;
 static int Walk(int[] queue,int start,byte[] map,byte from,byte to){
  int count=1;queue[0]=start;map[start]=to;
  for(int j=0;j<count;j++){
   int i=queue[j];
   if((i&1023)>0&&map[i-1]==from){map[i-1]=to;queue[count++]=i-1;}
   if((i&1023)<1023&&map[i+1]==from){map[i+1]=to;queue[count++]=i+1;}
   if(i>=Side&&map[i-Side]==from){map[i-Side]=to;queue[count++]=i-Side;}
   if(i<map.Length-Side&&map[i+Side]==from){map[i+Side]=to;queue[count++]=i+Side;}
  }
  return count;
 }
 List<Layer> LoadLayers(int id){
  List<Layer> result;if(originals.TryGetValue(id,out result))return result;
  var rgb=new int[Side*Side];var tag=new byte[rgb.Length];var q=new int[rgb.Length];
  using(var art=Art("orig"+id)){
   var bits=art.LockBits(new Rectangle(0,0,Side,Side),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
   Marshal.Copy(bits.Scan0,rgb,0,rgb.Length);art.UnlockBits(bits);
  }
  for(int i=0;i<rgb.Length;i++){
   int c=rgb[i];tag[i]=(byte)(((c&255)>=246&&((c>>8)&255)>=246&&((c>>16)&255)>=246)?0:1);
  }
  // Close the uninked hem before walking white background pixels.
  if(id!=3&&id!=5){
   int[] hem={0,0,992,0,995,0,0,1000,986,995,1000,985,1001,990,997,1005};
   for(int x=186;x<=838;x++){
    double u=(x-512)/326.0;
    int edge=hem[id]-(int)Math.Round((id==15?2:id==11?8:id==12?1:id==8?18:12)*u*u);
    for(int y=edge-22;y<=edge;y++)tag[y*Side+x]=1;
   }
  }
  Walk(q,0,tag,0,2);
  for(int i=0;i<tag.Length;i++)if(tag[i]==0)tag[i]=1;
  result=new List<Layer>();
  for(int i=0;i<tag.Length;i++){
   if(tag[i]!=1)continue;
   int n=Walk(q,i,tag,1,3);
   if(n<55)continue;
   int l=1024,t=1024,r=0,b=0;
   for(int k=0;k<n;k++){int x=q[k]&1023,y=q[k]>>10;l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);}
   int w=r-l+1,h=b-t+1;
   var buffer=new int[w*h];
   for(int k=0;k<n;k++){
    int p=q[k];buffer[((p>>10)-t)*w+(p&1023)-l]=rgb[p];
   }
   using(var part=new Bitmap(w,h,PixelFormat.Format32bppPArgb)){
    var data=part.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,part.PixelFormat);
    Marshal.Copy(buffer,0,data.Scan0,buffer.Length);part.UnlockBits(data);
    int sw=Math.Max(1,(int)Math.Round(w*.1595*scale)),sh=Math.Max(1,(int)Math.Round(h*.1595*scale));
    var image=new Bitmap(sw,sh,part.PixelFormat);
    using(var g=Graphics.FromImage(image)){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
     g.DrawImage(part,new Rectangle(0,0,sw,sh),0,0,w,h,GraphicsUnit.Pixel);
    }
    Bitmap detail=null;
    if(w>300){
     detail=new Bitmap(sw*2,sh*2,part.PixelFormat);
     using(var g=Graphics.FromImage(detail)){
      g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
      g.DrawImage(part,new Rectangle(0,0,sw*2,sh*2),0,0,w,h,GraphicsUnit.Pixel);
     }
    }
    result.Add(new Layer{image=image,detail=detail,bounds=new Rectangle(l,t,w,h)});
   }
  }
  result.Sort((a,b)=>(b.bounds.Width*b.bounds.Height).CompareTo(a.bounds.Width*a.bounds.Height));
  originals[id]=result;return result;
 }
 double pendulum,velocity;
 int cursorX;long motionTime;
 void Swing(long now){
  double dt=Math.Max(.001,Math.Min(.055,(now-motionTime)/1000d));motionTime=now;
  velocity+=Math.Max(-35,Math.Min(35,(anchor.X-cursorX)*.31/scale));cursorX=anchor.X;
  velocity+=(-86*pendulum-9*velocity)*dt;
  pendulum=Math.Max(-10,Math.Min(10,pendulum+dt*velocity));
 }
 void Original(Graphics g,int id,long age,int action){
  var layers=LoadLayers(id);var save=g.Save();
  double t=age*.001;
  float dy=(float)(.72*Math.Sin(2.45*t)),dx=0,angle=0;
  if(action==13){
   Swing(lifted+age);angle=(float)(pendulum+3.6*Math.Exp(-1.7*t)*Math.Sin(t*10));dy=-6;
  }else if(action==11){
   dx=40+(float)(127*(1-Ease(age/370d)+Ease((age-1240)/340d)));
   if(!flipPeek){g.TranslateTransform(180,0);g.ScaleTransform(-1,1);}
  }else if(action==15)dy+=(float)(2.5*Math.Sin(16*t)*Math.Exp(-4*t));
  else if(action==10)dy=0; // Keep the thinking pose registered to a single pixel grid.
  else {
   float arc=(float)Math.Sin(Math.PI*Ease((t-.03)/.68));
   if(id==11||id==2){angle=1.7f*arc;dy+=arc*2.2f;}
   if(id==12||id==7)dy-=arc*3.4f;
   if(id==4||id==9||id==15)dx=(float)(3.2*Math.Exp(-4*t)*Math.Sin(t*29));
   if(id==10||id==13)angle=-1.4f*arc;
  }
  g.TranslateTransform(90+dx,dy+(action==13?25:152));g.RotateTransform(angle);
  g.TranslateTransform(-90,action==13?-25:-152);
  int j=0;
  foreach(var piece in layers){
   // The original full-body character is the first legacy layer. Rain and splashes are separate.
   if(id==3&&j>0)break;
   var rect=piece.bounds;float y=8.8f+rect.Top*.1595f,x=8.1f+rect.Left*.1595f;
   if(j>0&&rect.Width<220&&rect.Height<240){
    if(id==2||id==13||id==14||id==12||id==8||id==5||id==4||id==9)
      y+=(float)Math.Sin(t*4.7+j*.61)*2.1f;
   }
   if(piece.detail!=null){g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.DrawImage(piece.detail,x,y,piece.image.Width/scale,piece.image.Height/scale);}
   else if(action==10){g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.DrawImage(piece.image,x,y,piece.image.Width/scale,piece.image.Height/scale);}
   else if(Math.Abs(angle)<.02f){
    var state=g.Save();PointF[] pt={new PointF(x,y)};
    using(var m=g.Transform)m.TransformPoints(pt);
    g.ResetTransform();
    if(action==11&&!flipPeek){g.TranslateTransform((float)Math.Round(pt[0].X),(float)Math.Round(pt[0].Y));g.ScaleTransform(-1,1);g.DrawImageUnscaled(piece.image,0,0);}
    else g.DrawImageUnscaled(piece.image,(int)Math.Round(pt[0].X),(int)Math.Round(pt[0].Y));
    g.Restore(state);
   }else g.DrawImage(piece.image,x,y,piece.image.Width/scale,piece.image.Height/scale);j++;
  }
  g.Restore(save);
 }
}


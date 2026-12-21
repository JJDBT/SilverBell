using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Dragon {
 static Bitmap Art(string file){return new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream(file));}
 readonly Bitmap atlas=Art("atlas.png");
 long awake,hover;
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 // Filter brief tool bursts and pauses only. Completion, drag and taps bypass this.
 bool workShown,workPending;
 long workSince;
 DateTime spokeAt;
 int WorkPose(long now,bool requested){
  if(requested!=workPending||now<workSince){workPending=requested;workSince=now;}
  if(now-workSince>=(requested?420:950))workShown=requested;
  return workShown?1:10;
 }
 int State(long now){
  if(sample>=0)return sample;
  if(drag&&moved)return 13;
  if(reaction!=null&&now-reactAt<reaction.Duration)return 14;
  if(now-landed<settle.Duration)return 15;
  if(follow&&attached&&now>=entry&&now-entry<1580)return 11;
  if(Special)return bonusFace;
  if(limits.Low&&(!Busy||now<lowUntil))return 2;
  if(Busy){
   double elapsed=(DateTime.UtcNow-spokeAt).TotalSeconds;
   return WorkPose(now,executing||waitingTool||(elapsed>=0&&elapsed<2.3));
  }
  workPending=workShown=false;
  if(DateTime.UtcNow<celebrate)return 3;
  if(now-awake>360000)return 12;

  return Late?5:0;
 }
 void Scene(Graphics g,long ms){
  int f=State(ms);
  if(f<8){g.DrawImageUnscaled(cels.Render(f>=4?bonus:sheet,f,ms,scale),0,0);return;}
  var save=g.Save();g.ScaleTransform(scale,scale);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.SmoothingMode=SmoothingMode.AntiAlias;
  double t=ms*.001;float bob=(float)Math.Sin(t*2.1)*.85f;
  if(f==13)Original(g,3,ms-lifted,f);
  else if(f==14)Original(g,reaction.At(ms-reactAt),ms-reactAt,f);
  else if(f==15)Original(g,7,ms-landed,f);
  else if(f==10)Original(g,14,ms,f);
  else if(f==11)Original(g,5,ms-entry,f);
  else{
   g.DrawImage(atlas,new RectangleF(7,18+bob,167,148),new RectangleF(813,845,439,382),GraphicsUnit.Pixel);
   for(int i=0;i<2;i++){float u=(float)((t*.42+i*.5)%1);TextAt(g,"z",139+(int)(10*u),55-(int)(36*u),20,24,11+(int)(7*u),"8F83C3",true);}
  }
  g.Restore(save);
 }
}


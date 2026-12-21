using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;

partial class Dragon {
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly Random rng=new Random();
 string nickname="",custom="",speech="";
 string NameForYou{get{return nickname.Length>0?nickname+"，":"";}}
 string SpeechFile{get{return Path.Combine(Path.GetDirectoryName(settings),"speech.txt");}}
 Form prefs;
 string lastSaid="";
 long began=-10000,life,lastTap=-10000;
 int taps;
 readonly string[] normal={"再摸一下嘛，就一下。","你来啦！我给你留了个位置。","嘿嘿，刚刚偷偷看你来着。","今天也想贴着你。","小声点，我在收藏这次摸摸。","你手心好暖呀。"};
 void LoadProfile(){
  try{
   var old=Path.Combine(Path.GetDirectoryName(settings),"persona.txt");
   if(File.Exists(SpeechFile)){
    var lines=File.ReadAllLines(SpeechFile);
    nickname=lines.FirstOrDefault()??"";custom=string.Join(Environment.NewLine,lines.Skip(1));
   }else if(File.Exists(old))nickname=File.ReadLines(old).FirstOrDefault()??"";
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void Say(string s){
  speech=s;began=clock.ElapsedMilliseconds;life=Math.Max(3000,Math.Min(6100,1600+s.Length*125));
  if(visibleBubble!=null){visibleBubble.Dispose();visibleBubble=null;}
  pulse.Interval=16;Display();
 }
 // A separate click-through surface keeps the speech balloon out of the pet's hit area.
 sealed class Balloon:Form {
  internal Balloon(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-3000,-3000,1,1);}
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x080800A0;return p;}}
 }
 readonly Balloon balloon=new Balloon();
 Bitmap visibleBubble;
 int bw,bh;
 bool above;
 float tailX;
 static GraphicsPath Round(float x,float y,float w,float h,float r){
  var p=new GraphicsPath();float d=2*r;
  p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 static void Heart(Graphics g,float x,float y,float size,Color c){
  var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/20,size/20);
  using(var p=new GraphicsPath())using(var brush=new SolidBrush(c)){
   p.AddBezier(0,-5,-7,-14,-18,-2,0,10);p.AddBezier(0,10,18,-2,7,-14,0,-5);p.CloseFigure();g.FillPath(brush,p);
  }g.Restore(s);
 }
 Bitmap MakeBubble(Rectangle area){
  using(var f=new Font("Microsoft YaHei UI",14,FontStyle.Bold,GraphicsUnit.Pixel)){
   using(var temp=new Bitmap(1,1))using(var g=Graphics.FromImage(temp)){
    var measure=g.MeasureString(speech,f,192);
    bw=(int)Math.Max(118,Math.Ceiling(measure.Width)+49);bh=(int)Math.Ceiling(measure.Height)+23;
   }
   above=anchor.Y-area.Top>Px(bh+24);
   int x=BubbleX(area);
   tailX=Math.Max(42,Math.Min(bw-12,(anchor.X+Px(90)-x)/scale));
   var image=new Bitmap(Px(bw+32),Px(bh+40),PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(image)){
    g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    float y=above?10:24;
    for(int i=6;i>=1;i--)using(var path=Round(16-i,y+3-i,bw+2*i,bh+2*i,17+i))using(var shadow=new SolidBrush(Color.FromArgb(6,81,45,118)))g.FillPath(shadow,path);
    using(var p=Round(16,y,bw,bh,18))using(var fill=new LinearGradientBrush(new RectangleF(16,y,bw,bh),Col("FFFAFE"),Col("F2EDFF"),80f))
    using(var edge=new Pen(Col("CEBEE7"),1.2f)){g.FillPath(fill,p);g.DrawPath(edge,p);}
    var edgeY=above?y+bh:y;
    var triangle=new[]{new PointF(tailX-8,edgeY),new PointF(tailX,edgeY+(above?9:-9)),new PointF(tailX+8,edgeY)};
    using(var fill=new SolidBrush(Col(above?"F2EDFF":"FFFAFE")))using(var line=new Pen(Col("CEBEE7"),1.2f)){
     g.FillPolygon(fill,triangle);g.DrawLines(line,triangle);}
    Heart(g,36,y+bh/2,15,Col("E585AA"));
    using(var brush=new SolidBrush(Col("4D396B")))using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=StringAlignment.Center})
    g.DrawString(speech,f,brush,new RectangleF(49,y,bw-44,bh),fmt);
   }return image;
  }
 }
 int BubbleX(Rectangle area){return Math.Max(area.Left,Math.Min(area.Right-Px(bw+32),anchor.X+Px(90)-Px(bw+32)/2));}
 void SpeechTick(){
  long age=clock.ElapsedMilliseconds-began;
  if(age>=life||drag||!Visible){if(balloon.Visible)balloon.Hide();return;}
  var area=Screen.FromPoint(anchor).WorkingArea;
  if(visibleBubble==null)visibleBubble=MakeBubble(area);
  float k=BubbleEase.Scale(age);
  float alpha=BubbleEase.Alpha(age,life);
  var dest=new Point(BubbleX(area),above?anchor.Y-Px(bh+26):anchor.Y+PetSize.Height-Px(12));
  dest.Y+=Px((int)Math.Round((above?1:-1)*(1-k)*40));
  if(!balloon.Visible)balloon.Show();
  using(var b=new Bitmap(visibleBubble.Width,visibleBubble.Height,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(b)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.TranslateTransform((1-k)*tailX*scale,(1-k)*(above?b.Height-12*scale:12*scale));g.ScaleTransform(k,k);g.DrawImage(visibleBubble,new Rectangle(0,0,b.Width,b.Height));}
   Blit(balloon.Handle,b,dest,(int)(alpha*255));
  }
 }
}



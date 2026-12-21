using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
partial class Dragon{
 void CheckThinking(){
  sample=10;
  foreach(float dpi in new[]{1f,1.5f,2f}){
   scale=dpi;originals.Clear();surfaceKey="";
   int w=Px(180),h=Px(174),peak=0,at=0;
   byte[] prev=new byte[w*h*4],curr=new byte[prev.Length];
   using(var b=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
   using(var g=Graphics.FromImage(b)){
    for(int i=0;i<251;i++){
     g.Clear(Color.Transparent);Scene(g,i*16);
     var bits=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,b.PixelFormat);
     Marshal.Copy(bits.Scan0,curr,0,curr.Length);b.UnlockBits(bits);
     if(i>0){
      int delta=0;for(int j=3;j<curr.Length;j+=4)delta+=Math.Abs(prev[j]-curr[j]);
      if(delta>peak){peak=delta;at=i*16;}
     }
     var swap=prev;prev=curr;curr=swap;
     if(dpi==1.5f&&(i==121||i==122||i==123||i==124||i==125))using(var show=Effects(i*16,5000))show.Save("thought"+i+".png",ImageFormat.Png);
    }
   }
   Require(peak<15000*dpi*dpi,"thinking frame jump");
   Console.WriteLine("Thinking DPI "+dpi+" peak alpha delta "+peak+" at "+at);
  }
  sample=-1;scale=1;originals.Clear();surfaceKey="";
 }
}

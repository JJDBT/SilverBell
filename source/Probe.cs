using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
partial class Dragon{
 internal static void Probe(){
  SetProcessDPIAware();Application.EnableVisualStyles();
  var a=new Dragon();a.sample=1;a.scale=1.5f;a.cels.Warm(a.sheet,a.scale);
  var diffs=new List<double>();var times=new List<double>();
  byte[] old=null;int jumps=0;
  var stillAreas=new[]{new Rectangle(139,186,20,19),new Rectangle(173,221,9,11),new Rectangle(51,194,37,24)};
  var baseline=new int[3][];var watch=Stopwatch.StartNew();
  for(int i=0;i<361;i++){
    int ms=(int)Math.Round(i*1000d/60);
    watch.Restart();
    using(var frame=a.Effects(ms,9000)){
      times.Add(watch.Elapsed.TotalMilliseconds);
      for(int u=0;u<3;u++){
       var rect=stillAreas[u];var check=frame.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
       var pix=new int[rect.Width*rect.Height];
       for(int j=0;j<rect.Height;j++)Marshal.Copy(IntPtr.Add(check.Scan0,j*check.Stride),pix,j*rect.Width,rect.Width);
       frame.UnlockBits(check);
       if(i==0)baseline[u]=pix;else for(int q=0;q<pix.Length;q++)if(pix[q]!=baseline[u][q])throw new Exception("Changed area "+u+" at "+ms);
      }
      var data=frame.LockBits(new Rectangle(109,200,63,30),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
      byte[] row=new byte[63*30*4];
      for(int j=0;j<30;j++)Marshal.Copy(IntPtr.Add(data.Scan0,j*data.Stride),row,j*252,252);
      frame.UnlockBits(data);
      if(old!=null){
       long sum=0;for(int z=0;z<row.Length;z+=4)sum+=Math.Abs(row[z+1]-old[z+1]);
       diffs.Add(sum/1890.0);if(sum==0)jumps++;
      }
      old=row;
    }
  }
  diffs.Sort();times.Sort();Console.WriteLine("hands delta max="+diffs[359]+" p95="+diffs[341]+" still="+jumps+"/360 draw p95="+times[342]+"ms");
 }}
class TestAnim{[STAThread]static void Main(){Dragon.Probe();}}



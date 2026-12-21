using System;
using System.Drawing;
using System.Windows.Forms;
partial class Dragon{
 sealed class TestHost:Form{protected override bool ShowWithoutActivation{get{return true;}}}
 internal static void ScreenCheck(){
  SetProcessDPIAware();Application.EnableVisualStyles();
  using(var pet=new Dragon())using(var target=new TestHost()){
   target.ShowInTaskbar=false;target.StartPosition=FormStartPosition.Manual;
   target.FormBorderStyle=FormBorderStyle.None;target.Opacity=0;target.Show();
   pet.fullCheck=pet.scan=long.MaxValue;pet.host=target.Handle;pet.follow=true;
   int count=0;
   for(int i=0;i<6;i++)foreach(var monitor in Screen.AllScreens){
    var area=monitor.WorkingArea;
    int w=pet.PetSize.Width;
    if(area.Width<2*w+100||area.Height<pet.PetSize.Height)continue;
    int mode=i%3;
    target.Bounds=new Rectangle(area.Left+(mode==1?w+40:0),area.Top,area.Width-(mode==2?0:w+40),area.Height);
    Application.DoEvents();System.Threading.Thread.Sleep(50);
    if(!pet.Home(2000+count*100)||!pet.attached||!area.Contains(new Rectangle(pet.anchor,pet.PetSize))||
     (mode!=2&&pet.leftSide!=(mode==1))||pet.inside!=(mode==2))throw new Exception("Placement "+count+" "+pet.bounds+" "+pet.anchor);
    Console.WriteLine(monitor.DeviceName+" "+pet.anchor+" inside="+pet.inside);count++;
   }
   target.Bounds=Screen.PrimaryScreen.Bounds;Application.DoEvents();
   pet.host=IntPtr.Zero;
   if(!pet.IsMovie(target.Handle,target.Bounds))throw new Exception("movie detection");
   pet.movieScreen=target.Bounds;pet.fullscreen=pet.away=true;pet.only=false;
   if(!pet.Home(9500)||!pet.parked||!target.Bounds.Contains(new Rectangle(pet.anchor,pet.PetSize)))throw new Exception("fullscreen");
   pet.Show();pet.KeepAbove(9900);Application.DoEvents();
   if(!pet.TopMost||!IsWindowVisible(pet.Handle))throw new Exception("topmost");
   pet.Hide();pet.fullscreen=false;pet.host=target.Handle;pet.only=true;
   target.Hide();if(pet.Home(9999))throw new Exception("hide");
   Console.WriteLine("PASS "+count+" placements and host hidden, monitors="+Screen.AllScreens.Length);
  }
 }
}
class ScreenTest{[STAThread]static int Main(){try{Dragon.ScreenCheck();return 0;}catch(Exception e){Console.WriteLine(e.Message);return 1;}}}

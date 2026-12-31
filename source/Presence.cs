using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Dragon{
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,uint flags);
 bool away,unread;
 Rectangle movieScreen;
 Point returnPoint;
 bool parked;
 long raiseAt;
 string Strip{
  get{
   if(typingPreview)return "试播中";
   if(unread)return aborted?"已中止":"已完成";
   if(selected==""&&!Busy)return "会话未知";
   string value=Rate;
   if(away&&Busy&&value.StartsWith("—"))return executing||waitingTool?"执行中":"思考中";
   return value;
  }
 }
 bool IsMovie(IntPtr window,Rectangle screen){
  RECT rect;
  return window!=IntPtr.Zero&&window!=host&&window!=GetShellWindow()&&!DesktopWindow(window)&&
   GetWindowRect(window,out rect)&&rect.l<=screen.Left+1&&rect.t<=screen.Top+1&&rect.r>=screen.Right-1&&rect.b>=screen.Bottom-1;
 }
 void KeepAbove(long now){
  if(!Visible||only||!away||now<raiseAt||menu.Visible||details.DropDown.Visible||
   (prefs!=null&&prefs.Visible)||(journal!=null&&journal.Visible))return;
  raiseAt=now+1200;
  // Do not activate the overlay or interrupt keyboard focus in the player.
  SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);
  if(balloon.Visible)SetWindowPos(balloon.Handle,new IntPtr(-1),0,0,0,0,0x13);
 }
 void Park(Rectangle area){
  if(!parked){returnPoint=anchor;parked=true;}
  anchor=global::Dock.Snap(new Point(area.Right-PetSize.Width-Px(12),area.Top+Px(48)),PetSize,area,0);
 }
 void Unpark(){
  if(parked){anchor=returnPoint;parked=false;track=0;}
 }
}

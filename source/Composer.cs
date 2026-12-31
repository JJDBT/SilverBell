using System;
using System.Drawing;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Automation;

partial class Dragon {
 // UI Automation calls stay on a single outstanding MTA worker. Only geometry
 // crosses back to the form. Never query Name, Value or text patterns.
 sealed class ComposerProbe {
  AutomationElement edit,body;
  IntPtr owner;
  static Rectangle Bounds(System.Windows.Rect r){
   return r.IsEmpty?Rectangle.Empty:Rectangle.FromLTRB((int)r.Left,(int)r.Top,(int)r.Right,(int)r.Bottom);
  }
  public Rectangle Read(IntPtr h,Rectangle win,int size){
   try{
    if(owner!=h){edit=body=null;owner=h;}
    if(body==null){
     var root=AutomationElement.FromHandle(h);
     var edits=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
     int bottom=int.MinValue;
     foreach(AutomationElement e in edits){
      if(e.Current.ClassName!="ProseMirror"||e.Current.IsOffscreen)continue;
      var parent=TreeWalker.RawViewWalker.GetParent(e);
      if(parent==null||!parent.Current.ClassName.Contains("ComposerLayoutBody"))continue;
      var r=Bounds(parent.Current.BoundingRectangle);
      if(r.Bottom>bottom&&win.IntersectsWith(r)){body=parent;edit=e;bottom=r.Bottom;}
     }
    }
    if(body==null)return Rectangle.Empty;
    var b=Bounds(body.Current.BoundingRectangle);
    var input=Bounds(edit.Current.BoundingRectangle);
    if(!win.IntersectsWith(b)||!input.IntersectsWith(b)||edit.Current.IsOffscreen){body=edit=null;return Rectangle.Empty;}
    var controls=new List<Rectangle>();
    var request=new CacheRequest{AutomationElementMode=AutomationElementMode.None};
    request.Add(AutomationElement.BoundingRectangleProperty);
    var condition=new OrCondition(
     new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
     new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Image),
     new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text),
     new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ComboBox));
    using(request.Activate()){
     foreach(AutomationElement child in body.FindAll(TreeScope.Descendants,condition)){
      var rect=Bounds(child.Cached.BoundingRectangle);
      if(rect.Height>0&&rect.Width>0&&rect.Bottom>input.Bottom)controls.Add(rect);
     }
    }
    return BellLayout.Place(win,b,input,controls,size);
   }catch(Exception){body=edit=null;return Rectangle.Empty;}
  }
 }
 // A cold Electron window may still be painting its splash screen. Only check
 // input class, visibility, enabled state and bounds. No text or UI actions.
 static bool CanCompose(IntPtr window){
  try{
   var root=AutomationElement.FromHandle(window);
   var match=new AndCondition(
    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
    new PropertyCondition(AutomationElement.IsOffscreenProperty,false),
    new PropertyCondition(AutomationElement.IsEnabledProperty,true));
   var request=new CacheRequest{AutomationElementMode=AutomationElementMode.None};
   request.Add(AutomationElement.ClassNameProperty);
   request.Add(AutomationElement.BoundingRectangleProperty);
   using(request.Activate()){
    foreach(AutomationElement e in root.FindAll(TreeScope.Descendants,match)){
     var rect=e.Cached.BoundingRectangle;
     if(rect.Width>0&&rect.Height>0&&e.Cached.ClassName.Contains("ProseMirror"))return true;
    }
   }
  }catch(Exception){}
  return false;
 }
 // Only one outstanding probe. Ignore late results for an old window.
 Task<bool> launchProbe;
 IntPtr launchWindow;
 long readySince=-1,waitingSince=-1,nextProbe;
 int launchEpoch,probeEpoch;
 bool waitForInput;
 void PrepareEntrance(){
  waitForInput=true;readySince=waitingSince=-1;nextProbe=0;launchEpoch++;
  revealPending=true;
 }
 bool ReadyToShow(IntPtr window,long now){
  if(!waitForInput)return true;
#if SILVER_HOST_TEST
  if(window==IntPtr.Zero){
   if(System.IO.File.Exists(System.IO.Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME"),"loading")))return false;
   waitForInput=false;return true;
  }
#endif
  if(window==IntPtr.Zero||IsIconic(window)){readySince=waitingSince=-1;return false;}
  if(launchWindow!=window||waitingSince<0){
   launchWindow=window;launchEpoch++;readySince=-1;waitingSince=now;nextProbe=now;
  }
  // Some pages have no composer and users may have accessibility disabled.
  if(now-waitingSince>=18000){waitForInput=false;return true;}
  if(launchProbe!=null&&launchProbe.IsCompleted){
   if(probeEpoch==launchEpoch){
    if(!launchProbe.Result)readySince=-1;
    else if(readySince<0)readySince=now;
    else if(now-readySince>=520){waitForInput=false;launchProbe=null;return true;}
   }
   launchProbe=null;
  }
  if(launchProbe==null&&now>=nextProbe){
   probeEpoch=launchEpoch;
   launchProbe=Task.Run(()=>CanCompose(window));
   nextProbe=now+(readySince<0?440:280);
  }
  return false;
 }
 readonly ComposerProbe probeBell=new ComposerProbe();
 Task<Rectangle> bellRead;
 IntPtr anchorHost,readHost;
 Rectangle readWindow,lastWindow;
 Point anchorOffset;
 long nextRead,validUntil,waitUntil;
 bool AnchorBell(Rectangle win,out Point location){
  long now=clock.ElapsedMilliseconds;
  location=new Point(win.Right-bell.Width-Px(18),win.Bottom-bell.Height-Px(104));
  if(anchorHost!=host){
   anchorHost=host;validUntil=nextRead=0;waitUntil=now+350;
  }
  if(bellRead!=null&&bellRead.IsCompleted){
   var slot=bellRead.Result;bellRead=null;
   if(readHost==host&&readWindow==win&&!slot.IsEmpty){
    anchorOffset=new Point(slot.X-win.X,slot.Y-win.Y);
    lastWindow=win;validUntil=now+900;
   }else if(readWindow!=win||readHost!=host){nextRead=0;if(validUntil>now)validUntil=now+500;}
   else nextRead=now+400;
  }
  if(bellRead==null&&(now>=nextRead||(lastWindow.Size!=win.Size&&now<validUntil))){
   var h=readHost=host;readWindow=win;int size=bell.Width;
   bellRead=Task.Run(()=>probeBell.Read(h,win,size));nextRead=now+130;
  }
  if(now<validUntil){
   location=new Point(win.X+anchorOffset.X+(win.Width-lastWindow.Width)/2,win.Bottom+anchorOffset.Y-lastWindow.Height);
   if(win.Contains(new Rectangle(location,bell.Size)))return true;
  }
  return now>=waitUntil;
 }
}

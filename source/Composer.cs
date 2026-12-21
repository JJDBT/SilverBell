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

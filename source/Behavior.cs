using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Text;
using System.Linq;
partial class Dragon{
 void Behavior(){
  const string id="01234567-89ab-cdef-0123-456789abcdef";
  foreach(string route in new[]{"/local/"+id,"\"/local/"+id+"\"","{\"route\":\"/local/"+id+"?tab=1\"}"})
   Require(SelectedChat.Id(route)==id,"route "+route);
  Require(SelectedChat.Id("\"/settings\"")==""&&SelectedChat.Id("{\"other\":\"/local/"+id+"\"}")=="","reject unrelated");
  sample=-1;ClearSpeed();reactAt=entry=landed=-10000;awake=0;start=DateTime.UtcNow.AddHours(-3);activity=DateTime.UtcNow;active=true;executing=false;
  Require(State(420000)==10,"busy after six minutes");active=false;activity=DateTime.MinValue;

  Require(ChooseSide(false,280,150,270)&&!ChooseSide(true,230,300,270),"swap sides");
  Require(ChooseSide(true,0,0,270)&&!ChooseSide(false,300,300,270),"stable sides");
  Require(global::Dock.Snap(new Point(-17,901),new Size(270,297),new Rectangle(-1920,0,1920,1080),20)==new Point(-270,783),"negative screen");
  settings=Path.GetFullPath("test-only/behavior/position.txt");Directory.CreateDirectory(Path.GetDirectoryName(settings));
  mood=0;frequency=3;volume=0;follow=false;habits="";
  for(int i=0;i<4;i++){
   for(int j=0;j<24;j++)Learn(new[]{Hit.Head,Hit.Hand,Hit.Curl,Hit.Horn}[i]);
   Require(Style==i+1&&habits.Length==24,"auto personality");
  }
  Remember(-1);habits="";Restore();Require(Style==4&&habits.Length==24,"restore");
  mood=2;Require(Style==2,"manual");
  Require(CanTalk(420000,true)&&!CanTalk(420000,false),"proactive");
  active=true;start=DateTime.UtcNow;Require(!CanTalk(420000,true),"busy");active=false;
  string fileName=Path.Combine(Path.GetDirectoryName(settings),"sample.jsonl");
  string input="{\"timestamp\":\"2026-12-21T01:05:20.000Z\",\"type\":\"response_item\",\"payload\":{\"type\":\"message\",\"role\":\"assistant\",\"phase\":\"commentary\",\"content\":[{\"type\":\"output_text\",\"text\":\"正在核对中文进度\"}]}}\n";
  var bytes=Encoding.UTF8.GetBytes(input);
  using(var fs=new FileStream(fileName,FileMode.Create,FileAccess.Write,FileShare.ReadWrite)){
   int cut=Encoding.UTF8.GetByteCount(input.Split('中')[0])+1;
   fs.Write(bytes,0,cut);fs.Flush();ReadLog(fileName);Require(note=="","incomplete");
   fs.Write(bytes,cut,bytes.Length-cut);fs.Flush();ReadLog(fileName);Require(note=="正在核对中文进度","utf8");
  }
  selected="test";used=81;cap=100;Snapshot();Require(readings[5].Text.Contains("81%"),"panel");
  used=92;Snapshot();Require(readings[5].Text.Contains("92%"),"live");
  Follow("");Snapshot();Require(note==""&&cap==0&&rates.Count==0&&!readings[5].Text.Contains("92%"),"chat reset");
  Require(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceNames().Contains("orig3"),"full body present");
  foreach(float dpi in new[]{1f,1.5f}){
   scale=dpi;originals.Clear();surfaceKey="";
   using(var sheetTest=new Bitmap(Px(180)*4,Px(198)*2))using(var g=Graphics.FromImage(sheetTest)){
    g.Clear(dpi==1?Color.White:Color.FromArgb(41,36,56));
    int i=0;
    foreach(int state in new[]{0,1,10,14}){
     reaction=new CelTiming(new[]{13},new[]{90});reactAt=0;
     if(state<2)Require(cels.Render(sheet,state,750,scale).Width==Px(180),"DPI canvas");
     sample=state;entry=-10000;SetDragTest(513,80,90);SetDragTest(512,102,90);
     Require(moved&&drag&&pressedFace==state,"drag start");
     sample=-1;Require(State(750)==13,"drag mode");
     using(var after=Effects(lifted+125,9000)){
      sample=state;
      using(var before=Effects(750,9000)){
       g.DrawImageUnscaled(before,i*Px(180),0);g.DrawImageUnscaled(after,i*Px(180),Px(198));
       Require(originals.ContainsKey(3)&&originals[3][0].bounds.Height>950,"full character");
       int feet=0;
       for(int x=Px(74);x<Px(104);x++)for(int y=Px(152);y<Px(164);y++)if(after.GetPixel(x,y).A>150)feet++;
       Require(feet>35,"feet visible");
       for(int x=Px(28);x<Px(37);x++)for(int y=Px(50);y<Px(110);y++)
        Require(after.GetPixel(x,y).A<10,"no rain on left");
      }
     }
     sample=-1;SetDragTest(514,80,90);Require(!drag&&State(clock.ElapsedMilliseconds)==15,"land");i++;
    }
    sheetTest.Save(dpi==1?"drag.png":"drag150.png");
   }
  }
  Console.WriteLine("PASS habits, chatter, UTF8, live panel, chat reset, no rain, 8 drag pairs & landings");
 }
 void SetDragTest(int code,int x,int y){
  var msg=Message.Create(Handle,code,new IntPtr(code==514?0:1),new IntPtr((Px(y)<<16)|Px(x)));WndProc(ref msg);
 }
}


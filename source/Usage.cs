using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Linq;
using System.Globalization;
partial class Dragon:Form {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08080080;return p;}}
 string root=Path.Combine(Path.GetDirectoryName(Config),"sessions");
 string file="",pending="";
 long pos,used,cap;
 DateTime start,last,activity,finish;
 bool executing;
 double speed;
 bool active,drag;
 static long Num(string line,string key){
 var m=Regex.Match(line,"\""+key+"\":(\\d+)");return m.Success?long.Parse(m.Groups[1].Value):0;
 }
 void Parse(string s){
 if(s.Length<36 || !s.StartsWith("{\"timestamp\":\""))return;
 if(s.IndexOf('"',14)<15)return; DateTime t;
 if(!DateTime.TryParse(s.Substring(14,s.IndexOf('"',14)-14),CultureInfo.InvariantCulture,DateTimeStyles.AdjustToUniversal,out t))return;
 string h=s.Substring(0,Math.Min(160,s.Length));
 if(h.Contains("\"type\":\"response_item\"")&&(h.Contains("\"type\":\"reasoning\"")||h.Contains("\"type\":\"custom_tool_call\"")||h.Contains("\"type\":\"function_call\"")||h.Contains("\"type\":\"custom_tool_call_output\"")||h.Contains("\"type\":\"function_call_output\""))){
  active=true;aborted=false;activity=t;
 }
 if(h.Contains("\"type\":\"response_item\"") && h.Contains("\"type\":\"message\"") && s.Length<80000 && s.Contains("\"phase\":\"commentary\"") && s.Contains("\"role\":\"assistant\"")){spokeAt=t;ReadNote(s,t);}
 if(h.Contains("\"type\":\"task_started\"")){ClearSpeed();executing=false;activity=start=t;active=true;aborted=false;eventTime=t;note="";}
 if(h.Contains("\"type\":\"task_complete\"")||h.Contains("\"type\":\"turn_aborted\"")){finish=t;active=false;aborted=h.Contains("turn_aborted");if(aborted)ClearSpeed();eventTime=t;}
 if(h.Contains("\"type\":\"token_count\"")){
 waitingTool=false;limits.Read(s,t); int i=s.IndexOf("\"last_token_usage\":{");if(i>=0){long c=Num(s,"model_context_window");if(c>0){cap=c;used=Num(s.Substring(i),"total_tokens");countedAt=t;}}
 start=t;
 }
 if(h.Contains("\"type\":\"token_usage_record\"")){
 int scope=s.IndexOf("\"usage\":{",StringComparison.Ordinal);
 if(scope<0)return;
 int stop=s.IndexOf('}',scope);if(stop<scope)return;
 activity=t;if(!aborted&&eventTime==DateTime.MinValue)active=true;
 bool tool=waitingTool;
 string usage=s.Substring(scope,stop-scope);
 Record(Num(usage,"output_tokens"),Num(usage,"reasoning_output_tokens"),t);
 waitingTool=tool;start=t;
 }
 if(h.Contains("\"type\":\"custom_tool_call\"")||h.Contains("\"type\":\"function_call\""))executing=waitingTool=true;
 if(h.Contains("\"type\":\"custom_tool_call_output\"")||h.Contains("\"type\":\"function_call_output\""))executing=waitingTool=false;
 }
 void ReadLog(string path){
 using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 if(path!=file || fs.Length<pos){ClearSpeed();executing=false;file=path;pos=0;used=cap=0;speed=0;activity=start=last=DateTime.MinValue;note="";eventTime=DateTime.MinValue;aborted=false;active=false;pending="";}
 if(fs.Length==pos)return;
 if(fs.Length-pos>2097152){pos=fs.Length-2097152;pending="";ClearSpeed();start=DateTime.MinValue;executing=false;}
 fs.Position=pos;
 // Advance only through complete UTF-8 records. A writer may split a character.
 long end=fs.Length;
 fs.Position=end-1;
 if(fs.ReadByte()!=10){
  long cursor=end;
  byte[] chunk=new byte[8192];
  while(cursor>pos){
   int size=(int)Math.Min(cursor-pos,chunk.Length);cursor-=size;fs.Position=cursor;
   if(fs.Read(chunk,0,size)!=size)return;
   int sep=Array.LastIndexOf(chunk,(byte)10,size-1,size);
   if(sep>=0){end=cursor+sep+1;break;}
   if(cursor==pos)return;
  }
 }
 fs.Position=pos;
 using(var sr=new BinaryReader(fs)){
 var block=sr.ReadBytes((int)(end-pos));if(block.Length!=end-pos)return;string[] parts=System.Text.Encoding.UTF8.GetString(block).Split('\n');pos=end;
 pending=parts.Last();
 for(int i=0;i<parts.Length-1;i++)Parse(parts[i]);
 }}
 }
 string ContextPct {get{return cap>0?(100d*used/cap).ToString("0.#")+"%":"—";}}
}







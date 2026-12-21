using System;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Collections.Generic;
class Limits {
 internal class Window {
  internal double pct=-1;
  internal long reset;
  internal DateTime stamp;
  internal bool Valid {get{return pct>=0&&(reset==0||reset>DateTimeOffset.UtcNow.ToUnixTimeSeconds());}}
  public override string ToString(){return Valid?pct.ToString("0.#",CultureInfo.InvariantCulture)+"%":"—";}
 }
 internal Window shortTerm=new Window(),weekly=new Window();
 internal bool Low {get {return (shortTerm.Valid&&shortTerm.pct<=15)||(weekly.Valid&&weekly.pct<=15);}}
 internal void Read(string line,DateTime t){
  int idx=line.IndexOf("\"rate_limits\":{",StringComparison.Ordinal);
  if(idx<0)return;
  string text=line.Substring(idx,Math.Min(2700,line.Length-idx));
  foreach(Match match in Regex.Matches(text,"\"(?:primary|secondary)\":\\{([^{}]{1,500})\\}")){
   string v=match.Groups[1].Value;
   double spent;long reset=0;
   if(!double.TryParse(Regex.Match(v,"\"used_percent\":([0-9.]+)").Groups[1].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out spent)||spent<0||spent>100)continue;
   long.TryParse(Regex.Match(v,"\"resets_at\":(\\d+)").Groups[1].Value,out reset);
   string minutes=Regex.Match(v,"\"window_minutes\":(\\d+)").Groups[1].Value;
   Window w=minutes=="300"?shortTerm:minutes=="10080"?weekly:null;
   if(w==null||t<w.stamp)continue;
   w.pct=Math.Round(100-spent,2);w.reset=reset;w.stamp=t;
  }
 }
}
partial class Dragon {
 Limits limits=new Limits();
 string five{get{return limits.shortTerm.ToString();}}
 string week{get{return limits.weekly.ToString();}}
 string note="";
 DateTime eventTime;
 bool aborted;
 void ReadNote(string s, DateTime t){
  try{
   var o=(Dictionary<string,object>)new JavaScriptSerializer().DeserializeObject(s);
   var p=(Dictionary<string,object>)o["payload"];
   if((string)p["role"]!="assistant"||(string)p["phase"]!="commentary")return;
   foreach(Dictionary<string,object> c in (object[])p["content"]){
    if((string)c["type"]!="output_text")continue;
    string value=Regex.Replace((string)c["text"],@"\s+"," ").Trim();
    if(value.Length<2||value.StartsWith("::"))continue;
    value=Regex.Replace(value,@"\[([^\]]+)\]\([^)]+\)","$1").Replace("**","").Replace("★","☆");
    if(value.Length>240)value=value.Substring(0,239)+"…";
    note=value;activity=eventTime=t;active=true;
   }
  }catch(ArgumentException){}catch(InvalidOperationException){}catch(InvalidCastException){}catch(KeyNotFoundException){}catch(NullReferenceException){}
 }
}

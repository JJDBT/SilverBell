using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
public sealed class BondDay {
 public int Points,Touches,Turns,Minutes,Parts;
}
public sealed class BondBook {
 public static readonly int[] Goals={0,20,60,180,400,900,1800,3600,7200};
 public int Points,Days,Turns,Minutes;
 public string Last="",First="",Greeting="",Memo="",MemoDate="",Yesterday="",LastLine="";
 public int Melody;
 public bool LocalOnly;
 public long LastGreetingSlot;
 public Dictionary<string,BondDay> History=new Dictionary<string,BondDay>();
 public static string Key(DateTime now){return now.ToString("yyyyMMdd",CultureInfo.InvariantCulture);}
 public int Level(){return Array.FindLastIndex(Goals,x=>x<=Points);}
 public BondDay Day(DateTime now){
  BondDay d;return History.TryGetValue(Key(now),out d)?d:new BondDay();
 }
 public int Visit(DateTime now){
  string key=Key(now);
  if(String.CompareOrdinal(key,Last)<=0)return 0;
  Yesterday=Last;Last=key;if(First=="")First=key;Days++;
  History[key]=new BondDay{Points=2};Points+=2;
  if(History.Count>90)History.Remove(History.Keys.OrderBy(k=>k,StringComparer.Ordinal).First());
  return 2;
 }
 // Returns points earned by the action alone. The visit is recorded separately.
 public int Add(DateTime now,string action,int part=0){
  Visit(now);if(Key(now)!=Last)return 0;
  var d=History[Last];int n=0;
  if(action=="touch"&&part>=0&&part<16){
   d.Touches++;int mask=1<<part;
   if((d.Parts&mask)==0&&CountParts(d.Parts)<5){d.Parts|=mask;n=1;}
  }else if(action=="turn"){
   Turns++;if(++d.Turns<=3)n=2;
  }else if(action=="minute"){
   Minutes++;d.Minutes++;if(d.Minutes==15||d.Minutes==30)n=2;
  }
  d.Points+=n;Points+=n;return n;
 }
 public static int CountParts(int mask){int n=0;for(int i=0;i<16;i++)n+=(mask>>i)&1;return n;}
}

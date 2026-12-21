using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
internal sealed class Capsule{
 internal static readonly string[] Kinds={"head","horn","ear","cheek","hand","idle","finish","return"};
 internal readonly Dictionary<string,string[]> Lines=new Dictionary<string,string[]>();
 internal int Count{get{return Lines.Values.Sum(a=>a.Length);}}
 internal static Capsule Parse(string json){
  if(String.IsNullOrWhiteSpace(json)||json.Length>12000)throw new InvalidDataException();
  var raw=new JavaScriptSerializer{RecursionLimit=5,MaxJsonLength=12000}.DeserializeObject(json) as Dictionary<string,object>;
  if(raw==null||raw.Count!=Kinds.Length)throw new InvalidDataException();
  var c=new Capsule();var distinct=new HashSet<string>();
  foreach(var k in Kinds){
   object v;if(!raw.TryGetValue(k,out v))throw new InvalidDataException();
   object[] a=v as object[];
   if(a==null||a.Length!=3)throw new InvalidDataException();
   var lines=new List<string>();
   foreach(var o in a){
    var t=(o as string??"").Trim();
    if(t.Length<3||t.Length>36||!distinct.Add(t)||Regex.IsMatch(t,@"[\p{C}<>\\/@]|https?:|www\.|\d{6}|sk-|[A-Za-z]:",RegexOptions.IgnoreCase))throw new InvalidDataException();
    lines.Add(t);
   }
   c.Lines[k]=lines.ToArray();
  }
  return c;
 }
 internal static string Schema(){
  var props=Kinds.ToDictionary(k=>k,k=>new{type="array",items=new{type="string"},minItems=3,maxItems=3});
  return new JavaScriptSerializer().Serialize(new{type="object",properties=props,required=Kinds,additionalProperties=false});
 }
}

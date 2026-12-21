using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
partial class Dragon {
 Bitmap bonus=new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("extra.png"));
 DateTime bonusEnd;
 int bonusFace;
 string bonusText="";
 string medalFile{get{return Path.Combine(Path.GetDirectoryName(settings),"day.txt");}}
 bool Special{get{return DateTime.UtcNow<bonusEnd;}}
 bool Late{get{return DateTime.Now.Hour>=23||DateTime.Now.Hour<6;}}
 void Treat(int face,string text,int seconds){
  bonusFace=face;bonusText=text;bonusEnd=DateTime.UtcNow.AddSeconds(seconds);
 }
 void Reward(){
  celebrate=DateTime.UtcNow.AddSeconds(5);
  try{
   string day=DateTime.Now.ToString("yyyyMMdd");
   if(File.Exists(medalFile)&&File.ReadAllText(medalFile)==day)return;
   Directory.CreateDirectory(Path.GetDirectoryName(settings));
   File.WriteAllText(medalFile,day);
   Treat(7,NameForYou+"今天的第一枚小勋章，收好啦！",7);
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
}
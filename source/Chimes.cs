using System;
using System.IO;
using System.Media;
partial class Dragon{
 static readonly int[][] Tunes={
  new[]{0,4,7},new[]{7,3},new[]{0,7,12},new[]{0,3},new[]{0,7,12,16},
  new[]{7,12,7},new[]{12,9},new[]{4,0,-5},new[]{4,7,12},new[]{0,-5,0},
  new[]{0,12},new[]{7,4,9},new[]{12,7,9,16}};
 static byte[] Notes(int k,int style,int loudness){
  int[] mel=Tunes[k];double delay=k==4?.136:style==1?.112:.081;
  int count=(int)(22050*((mel.Length-1)*delay+.42));
  using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)){
   w.Write(0x46464952);w.Write(36+count*2);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(22050);w.Write(44100);w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(count*2);
   for(int i=0;i<count;i++){
    double t=i/22050d,v=0;
    for(int j=0;j<mel.Length;j++){
     double u=t-j*delay;if(u<0)continue;
     double hz=(style==1?329.63:style==2?440:523.25)*Math.Pow(2,mel[j]/12d);
     double p=2*Math.PI*hz*u;
     double overtone=style==0?.24*Math.Sin(2.71*p):style==1?.1*Math.Sin(2*p):.19*Math.Sin(3*p);
     v+=(Math.Sin(p)+overtone*Math.Exp(-15*u))*Math.Exp(-(style==2?21:10)*u)*(1-Math.Exp(-280*u));
    }
    w.Write((short)Math.Max(-31000,Math.Min(31000,v*loudness*1750*Math.Min(1,(count-i)/800d))));
   }
   return ms.ToArray();
  }
 }
 long sounded=-1000;
 SoundPlayer player;
 void Sound(int k){
  if(volume==0||(k!=4&&clock.ElapsedMilliseconds-sounded<190))return;
  sounded=clock.ElapsedMilliseconds;PlayChime(k,book.Melody,volume);
 }
 void PlayChime(int k,int style,int loudness){
  if(loudness==0)return;
  try{
   if(player!=null){player.Stop();player.Dispose();}
   player=new SoundPlayer(new MemoryStream(Notes(k,style,loudness)));player.Play();
  }catch(Exception){}
 }
}

using System;
using System.Drawing;
using System.Collections.Generic;
internal static class BellLayout {
 // Physical screen coordinates, including monitors left of the primary screen.
 public static Rectangle Place(Rectangle window, Rectangle body, Rectangle edit, IList<Rectangle> controls, int size){
  if(size<=0||body.IsEmpty||!body.IntersectsWith(window))return Rectangle.Empty;
  int gap=Math.Max(3,size/5), mid=body.Bottom-size*4/5;
  int right=int.MinValue;
  foreach(var c in controls){
   if(c.Right>right && c.Top>=edit.Bottom && c.Bottom<=body.Bottom && c.Height>=size/2 && c.Width<=size*2){
    mid=c.Top+c.Height/2;right=c.Right;
   }
  }
  var slot=new Rectangle(body.Right-gap-size,mid-size/2,size,size);
  if(right!=int.MinValue && slot.Top>=edit.Bottom+gap/2){
   bool moved;
   do{
    moved=false;
    foreach(var c in controls){
     if(Rectangle.Inflate(slot,gap,gap/2).IntersectsWith(c)){
      slot.X=c.Left-gap-size;moved=true;
     }
    }
   }while(moved&&slot.X>=body.Left);
   if(slot.X>=body.Left+body.Width/2 && body.Contains(slot) && window.Contains(slot))return slot;
  }
  slot.X=body.Right+gap;
  if(window.Contains(slot))return slot;
  slot.Location=new Point(body.Right-size-gap,body.Top-size-gap);
  return window.Contains(slot)?slot:Rectangle.Empty;
 }
}

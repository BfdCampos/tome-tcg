using System;
using System.Collections.Generic;
using System.Linq;
using static Tome.Card;
namespace Tome {
public abstract partial class GameScreen {
 protected abstract void Box(float x,float y,float w,float h,string colour,float radius=10);
 protected abstract void Text(float x,float y,float w,float h,string text,int size,string colour,bool title=false);
 protected abstract void Picture(string asset,float x,float y,float w,float h);
 protected abstract void Save(Library data);
 protected abstract void Rename(string value,Action<string> apply);
 protected abstract void Sound(int note);
 protected Library lib=new Library();
 protected float time;
 const string Ink="171829",Panel="292942",Gold="FFD487",Paper="FFF2D7",Dim="BBBBD4",Light="41415E",Mint="8CE2BB";
 static string[] hue={"FF9278",Mint,"87CAFF"}, tone={"823E40","245749","274E78"};
 string page="home",back;
 float tx,ty,started;
 Action action;
 Match game;
 public bool Finished=>game!=null&&game.Over&&page=="result";
 Mage me=>game.player;
 Mage pip=>game.bot;
 Move play,enemy;
 int quest,offset,book,delta,botDelta;
 bool rival;
 HashSet<Spell> swap=new HashSet<Spell>();
 void T(float x,float y,float w,float h,string s,int size=14,string colour=Paper,bool title=false)=>Text(x,y,w,h,s,size,colour,title);
 void Tap(float x,float y,float w,float h,Action f){
  if(tx>=x&&tx<x+w&&ty>=y&&ty<y+h)action=f;
 }
 void Button(float x,float y,float w,float h,string s,Action f,bool gold=false,int size=15){
  Picture("shadow",x,y+h*.25f,w,h);
  Picture(gold&&f!=null?"gold":"dark",x,y,w,h);
  T(x+w*.12f,y,w*.76f,h,s,size,f==null?Dim:gold?Ink:Paper,true);
  Tap(x,y,w,h,f);
 }
 void Bottom(string s,Action f)=>Button(18,730,364,54,s,f,true,18);
 void Go(string next){page=next;offset=0;started=time;}
 void Header(string title,string dest="home"){
  Button(14,14,65,43,"Back",()=>Go(dest));
  T(84,10,300,50,title,26,Gold,true);
 }
 public void Frame(float x,float y,float clock){
  tx=x;ty=y;time=clock;action=null;
  Box(0,0,400,800,Ink,0);
  switch(page){
   case "home":Home();break;
   case "open":Opening();break;
   case "field":Field();HoverBook();break;
   case "clash":Arena(true);action=null;if(time-started>2.2f)Go("result");break;
   case "book":Book();break;
   case "result":Result();break;
   case "quests":Quests();break;
   case "help":Help();break;
   case "deck":case "admin":Collection();break;
   case "edit":Edit();break;
  }
  if(action!=null){Sound(0);action();}
 }
 void Start(){
  game=new Match(lib,Environment.TickCount);swap.Clear();quest=0;Go("open");
 }
 void Next(){
  play=new Move();enemy=game.Think(pip,me);Go("field");
 }
 static string Plus(int n)=>n<0?n.ToString():"+"+n;
 protected virtual void Rotate(float degrees,float x,float y){}
 protected virtual void Wizard(bool hero,float x,float y,float w,float h,float charge,float release,float hurt,int colour,out float tipX,out float tipY){
  tipX=x;tipY=y;
 }
 void Tile(Card d,int x,int y,int w,int h,bool selected){
  Picture("shadow",x-w*.14f,y+h*.6f,w*1.38f,h*.56f);
  if(selected)Picture("glow",x-w*.45f,y-h*.34f,w*1.9f,h*1.8f);
  Picture("page"+d.colour,x,y,w,h);
  float ax=x+.12f*w,ay=y+.19f*h,aw=.76f*w,ah=h*.39f;
  Box(ax-1,ay-1,aw+2,ah+2,"906332",4);
  Picture(d.art,ax,ay,aw,ah);
  T(x+w*.085f,y+h*.595f,w*.83f,h*.18f,d.name,w<96?14:17,"492515",true);
  string v=Colours[d.colour]+" "+Plus(d.potency);
  if(d.alt>=0)v=v.Substring(0,1)+Plus(d.potency)+" / "+Colours[d.alt][0]+Plus(d.altPower);
  T(x+w*.07f,y+h*.765f,w*.86f,h*.16f,v,w<96?12:15,tone[d.colour]);
 }
}
}

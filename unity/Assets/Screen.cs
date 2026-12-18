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
 protected bool pointerDown;
 protected const string Ink="171829",Panel="292942",Gold="FFD487",Paper="FFF2D7",Dim="BBBBD4",Light="41415E",Mint="8CE2BB";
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
 // Key on the resting slot, never the caption (which can change during a click).
 readonly Dictionary<(string,float,float),(float hover,float press,float last)> buttonMotion=
  new Dictionary<(string,float,float),(float,float,float)>();
 void Button(float x,float y,float w,float h,string s,Action f,bool gold=false,int size=15){
  // Draw the moving surface independently of the fixed touch target.
  Tap(x,y,w,h,f);
  bool over=f!=null&&mouseX>=x&&mouseX<x+w&&mouseY>=y&&mouseY<y+h;
  var slot=(page,x,y);
  bool known=buttonMotion.TryGetValue(slot,out var motion);
  float dt=time-motion.last;
  if(!known||motion.last<started||dt>.25f){
   motion=default;
   dt=1f/60;
  }
  float hover=motion.hover+((over?1:0)-motion.hover)*(1-(float)Math.Exp(-18*dt));
  float press=motion.press+((over&&pointerDown?1:0)-motion.press)*(1-(float)Math.Exp(-38*dt));
  buttonMotion[slot]=(hover,press,time);

  bool gilded=gold&&f!=null;
  float light=hover*(1-press);
  float cx=x+w*.5f,cy=y+h*.5f;
  float scale=1+light*(page=="open"&&y==81?.014f:.034f)-.046f*press;
  float bw=w*scale,bh=h*scale,bx=cx-bw*.5f,by=cy-bh*.5f;
  float depth=1+.16f*light-.31f*press;
  Picture("shadow",cx-w*depth*.5f,cy-h*.25f,w*depth,h*depth);
  if(gilded||light>.01f){
   float halo=(gilded?1.36f:1)+light*.42f-.36f*press;
   Picture("glow",cx-bw*halo*.5f,cy-bh*halo*.5f,bw*halo,bh*halo);
  }
  Picture(gilded?"gold":"dark",bx,by,bw,bh);
  // Catch light on the two brass end caps as the face lifts.
  if(light>.02f){
   float r=bh*.35f*light;
   for(int side=-1;side<=1;side+=2)
    Picture("glow",cx+side*bw*.42f-r,cy-r,r*2,r*2);
  }
  T(bx+bw*.12f,by+press*1.2f,bw*.76f,bh,s,(int)Math.Round(size*scale),
    f==null?Dim:gilded?Ink:Paper,true);
 }
 public const float CanvasHeight=400f*852/393;
 protected string Background=>page=="home"?"arena":page=="field"||page=="book"||page=="clash"||page=="result"||page=="help"||page=="quests"?"sky":"playmat";
 protected float Inset=>page=="field"||page=="book"||page=="quests"||page=="result"||page=="clash"||(page=="help"&&back=="field")?14:(CanvasHeight-800)/2;
 void Bottom(string s,Action f)=>Button(18,page=="field"?760:730,364,60,s,f,true,18);
 void Go(string next){page=next;offset=0;started=time;}
 void Header(string title,string dest="home"){
  Button(14,14,65,43,"Back",()=>Go(dest));
  T(84,10,300,50,title,26,Gold,true);
 }
 public void Frame(float x,float y,float clock){
  tx=x;ty=y;time=clock;action=null;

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
  ResetHand();play=new Move();enemy=game.Think(pip,me);Go("field");
 }
 static string Plus(int n)=>n<0?n.ToString():"+"+n;
 protected virtual void TomeLeaf(float x,float y,float size,float angle,float tilt){}
 protected virtual void Rotate(float degrees,float x,float y){}
 protected virtual void Wizard(bool hero,float x,float y,float w,float h,float charge,float release,float hurt,int colour,out float tipX,out float tipY){
  tipX=x;tipY=y;
 }
 protected const string NeutralTone="535966";
 protected abstract void SpellPage(string art,int colour,int mask,float x,float y,float w,float h);
 // Keep the third line short enough for the potency on an open page.
 static readonly string[][] faceRules={
  new[]{"Win to deal","power plus","potency."},
  new[]{"Win or tie to","deal 3 extra","damage."},
  new[]{"If you win,","gain 7 points","of shield."},
  new[]{"Each win adds","2 potency to","this spell."},
  new[]{"Win to dampen","their top spell","next turn."},
  new[]{"If you win,","deal 2 extra","damage."},
  new[]{"Top aura adds","2 damage to","red spells."},
  new[]{"If you lose,","gain 2 points","of shield."},
  new[]{"At 10 HP or","less, add 20","potency."},
  new[]{"Win to return","their top spell","to hand."},
  new[]{"Win to draw 1,","then bury 1","at random."},
  new[]{"Top aura adds","3 to hits with","no spell."},
  new[]{"Add 1 potency","per red spell","in play."},
  new[]{"Win to seal","their strongest","for 1 turn."},
  new[]{"On a win, lock","their red tome","next turn."},
  new[]{"If you win,","bury their","top spell."},
  new[]{"Win to destroy","this and their","top blue."},
  new[]{"If you lose","the clash,","heal 3 HP."},
  new[]{"Prepare to draw","1, then bury 1","at random."}
 };
 void Tile(Card d,int x,int y,int w,int h,bool selected,int variant=-1){
  int c=variant<0?d.FirstColour:variant;
  Picture("shadow",x-w*.14f,y+h*.6f,w*1.38f,h*.56f);
  if(selected)Picture("glow",x-w*.45f,y-h*.34f,w*1.9f,h*1.8f);
  int mask=d.BookmarkMask;
  SpellPage(d.art,d.FirstColour,mask,x,y,w,h);
  var rules=faceRules[d.Skill(c)];
  // In the fan the next leaf covers 26px plus a little more near the foot.
  // Keep the rules inside the revealed strip and move both values above it.
  bool fanned=w<=102;
  float left=x+w*.077f;
  float width=w*(fanned?.60f:.838f);
  int size=(int)Math.Round(w*(fanned?.082f:.09f));
  int titleSize=(int)Math.Round(w*(fanned?.107f:.119f));
  PageLine(left,y+h*.555f,width,h*.103f,d.name,titleSize,"422116",true);
  Box(left,y+h*.658f,width,.7f,"7B845528",0);
  PageLine(left,y+h*.667f,width,h*.092f,rules[0],size,"39221A");
  PageLine(left,y+h*.759f,width,h*.092f,rules[1],size,"39221A");
  PageLine(left,y+h*.851f,fanned?width:w*.565f,h*.092f,rules[2],size,"39221A");
  // Potency follows the same colour order as the fabric tabs, even while
  // learning an alternate profile. Stack three badges clear of the ribbons.
  float badgeW=w*.215f,badgeH=h*.121f;
  int badge=0;
  for(int i=0;i<3;i++){
   if(mask==0?i!=0:(mask&(1<<i))==0)continue;
   float bx=left+(mask==7?0:badge*(badgeW+3));
   float by=y+h*.05f+(mask==7?badge*(badgeH+2):0);
   Box(bx-1,by-1,badgeW+2,badgeH+2,"FFDA89",badgeH*.29f);
   Box(bx,by,badgeW,badgeH,mask==0?NeutralTone:tone[i],badgeH*.25f);
   T(bx,by,badgeW,badgeH,Plus(d.Value(i)),(int)Math.Round(w*.112f),Paper,true);
   badge++;
  }
 }
 protected virtual void PageLine(float x,float y,float w,float h,string text,int size,string colour,bool title=false){
  Text(x,y,w,h,text,size,colour,title);
 }
}
}

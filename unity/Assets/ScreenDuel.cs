using System;
using System.Linq;
using static Tome.Card;
namespace Tome {
public abstract partial class GameScreen {
 public const int PlayerDrop=30,HeroDrop=46;
 const int HeroTargetY=376+HeroDrop;
 protected bool muted;
 static float Wave(float angle)=>(float)Math.Sin(angle);
 static float Unit(float t)=>Math.Max(0,Math.Min(1,t));
 void Prepare(Spell s,int c){
  // Learning never chooses an attack, even if the player previously chose a tome.
  if(play.prepare!=null&&play.prepare!=s)FlyToHand(play.prepare,play.into);
  play=new Move{prepare=s,into=c};
 }

 Mage shownPile;
 float pileTapped;
 protected virtual void PageStack(PageFinish finish,float x,float y,float w,float h)=>Picture("stack",x,y,w,h);
 void Pile(int x,int y,Mage owner){
  int count=owner.deck.Count;
  bool mine=owner==me;
  if(count>0){
   Picture("shadow",x-8,y+(mine?10:24),62,mine?44:54);
   PageStack(owner.deck[0].finish,x+(mine?4:0),y-(mine?9:0),mine?38:46,mine?54:65);
  }
  Tap(x-3,y-(mine?11:3),52,mine?59:71,()=>{shownPile=owner;pileTapped=time;});
  if(owner!=shownPile)return;
  float fade=Unit((pileTapped+2.4f-time)/.6f);
  if(fade>0)PileNumber(x,y,count,fade);
 }
 protected virtual void PileNumber(int x,int y,int count,float alpha){
  T(x,y,46,65,count.ToString(),23,Ink,true);
 }
 struct BeforeClash {
  public int hp,power,shield,lost,absorbed;
  public BeforeClash(Mage p){
   hp=p.hp;power=p.power;shield=p.shield;lost=p.lost;absorbed=p.absorbed;
  }
 }
 BeforeClash mineBefore,pipBefore;
 static int Meter(int before,int after,float t)=>(int)Math.Round(before+(after-before)*Unit(t));
 void Health(Mage p,int x,int y){
  bool own=p==me;
  BeforeClash before=own?mineBefore:pipBefore;
  float since=page=="clash"?time-started-StrikeAt:1;
  int hp=p.hp,shield=p.shield,power=p.power;
  // Keep the starting values through the reveal. The field pays out each
  // meter only after its signed change has had time to register.
  float powerLight=0,shieldLight=0;
  if(game.history.Count!=0){
   var record=game.history[game.history.Count-1];
   var changes=own?record.player:record.bot;
   float age=reward==record?time-rewardAt:-1;
   if(age<1.55f&&(reward==record||page=="clash"||page=="result")){
    int low=changes.shieldBefore-changes.blocked;
    bool refill=changes.blocked>0&&changes.shieldAfter>low;
    float pay=RollEase((age-.45f)/.84f);
    float spend=refill?RollEase((age-.36f)/.40f):pay;
    float gain=refill?RollEase((age-.84f)/.56f):pay;
    power=Meter(changes.powerBefore,changes.powerAfter,pay);
    shield=Meter(changes.shieldBefore,low,spend)+Meter(0,changes.shieldAfter-low,gain);
    if(changes.powerBefore!=changes.powerAfter)powerLight=4*pay*(1-pay);
    if(changes.blocked>0)shieldLight=4*spend*(1-spend);
    if(changes.shieldAfter!=low)shieldLight=Math.Max(shieldLight,4*gain*(1-gain));
   }
  }
  if(since<.65f){
   int lowHp=before.hp-(p.lost-before.lost);
   hp=since<.39f?Meter(before.hp,lowHp,since/.30f):Meter(lowHp,p.hp,(since-.39f)/.2f);
  }
  string side=own?"0":"1";
  int trail=since>0&&since<.39f&&before.hp>hp?before.hp:0;
  LifeBar(own,x,y,hp,trail);
  Picture("heart"+side,x-1,y-1,34,34);
  T(x+39,y+5,98,22,hp+" / 80",14,own&&hp>57?"35190C":Paper);
  MeterGlow(x+68,y+36,powerLight);
  MeterGlow(x+111,y+36,shieldLight);
  Picture("bolt0",x+45,y+27,15,19);
  T(x+60,y+25,23,22,power.ToString(),15+(int)(3*powerLight),Paper,true);
  Picture("shield"+side,x+88,y+27,17,19);
  T(x+104,y+25,23,22,shield.ToString(),15+(int)(3*shieldLight),Paper,true);
 }
 void MeterGlow(float x,float y,float intensity){
  if(intensity<=.01f)return;
  AwardOpacity(.65f*intensity);
  Picture("glow",x-25,y-15,50,30);
  AwardOpacity(1);
 }
 protected virtual void LifeBar(bool own,float x,float y,int health,int trail){}
 protected virtual void TitleSlip(float x,float y,float w,float h)=>Picture("slip",x,y,w,h);
 protected virtual void EngravedTome(int colour,float cx,float cy,float w,float h,float tilt,int count){
  TiltedTome(colour,cx,cy,w,h,tilt);
 }
 protected virtual void TomeSocket(bool own,float cx,float cy,float w,float h,bool selected){}
 protected virtual void ScrollPaper(int slot,float cx,float cy,float width,float reveal,float facing,
                                    int quest,int step,bool abandoning,float extension,float strike=0){}
 const float LaunchAt=.72f,CollideAt=.90f,PushAt=1.32f,StrikeAt=1.60f;
 static readonly string[] spellEdge={"E12B0A","035642","1246CE"};
 static readonly string[] spellBody={"FF8115","24D780","00BCFF"};
 static readonly string[] spellLight={"FFF69A","E1FF63","A9FFFF"};
 static readonly string[] spellHalo={"55FF480C","553BFF87","555487FF"};

 void BattleScene(bool clash){
  float age=time-started;
  float charge=clash?Unit(age/.56f)*Unit((LaunchAt-age)/.16f):0;
  float release=clash?Unit((age-.56f)/.16f)*Unit((1.90f-age)/.30f):0;
  float hurt=clash?Unit((age-StrikeAt)*11)*Unit((2.04f-age)*3):0;
  if(clash)Box(0,-Inset,400,CanvasHeight,"15163453",0);
  bool launched=clash&&age>=LaunchAt;
  int us=launched?play.colour:-1,them=launched?enemy.colour:-1;
  Picture("shadow",219,258,144,42);
  Picture("shadow",33,422+HeroDrop,161,46);
  Wizard(false,214,155,154,129,charge,release,game.result>=0?hurt:0,them,out float px,out float py);
  Wizard(true,22,304+HeroDrop,175,146,charge,release,game.result<=0?hurt:0,us,out float hx,out float hy);
  if(clash){
   if(!launched){
    Gather(hx,hy,age);
    Gather(px,py,age);
   }else{
    BeamClash(age,hx,hy,px,py,us,them);
    if(game.result>=0)Impact(us,290,225,age-StrikeAt,game.result==0?.72f:1);
    if(game.result<=0)Impact(them,109,HeroTargetY,age-StrikeAt,game.result==0?.72f:1);
    if(game.result>=0)ShieldFlash(pip,pipBefore,290,225,age-StrikeAt);
    if(game.result<=0)ShieldFlash(me,mineBefore,109,HeroTargetY,age-StrikeAt);
   }
  }
  int room=Finished?(int)(8*RollEase(FinaleAge/.3f)):0;
  Health(pip,209,107-room);Health(me,24,253+HeroDrop-room);
 }
 void ShieldFlash(Mage p,BeforeClash before,float x,float y,float t){
  int blocked=p.absorbed-before.absorbed;
  if(blocked>0&&t>=0&&t<.40f){
   float r=57*Unit(1+t/.17f)*Unit((.40f-t)/.18f);
   Sphere(x,y,r,"69107CE4");
   Sphere(x,y,r*.85f,"5127DEFF");
   for(int i=0;i<24;i++){
    float degrees=i*15+time*50,a=degrees*.0174533f;
    float sx=x+r*Wave(a+1.57f),sy=y+r*Wave(a);
    Rotate(degrees,sx,sy);
    Box(sx-1.5f,sy-r*.116f,3,r*.232f,i%3==0?"FFFFFF":"92FAFF",1);
    Rotate(-degrees,sx,sy);
   }
  }

 }
 void Sphere(float x,float y,float r,string colour){
  if(r>.2f)Box(x-r,y-r,2*r,2*r,colour,r);
 }
 // Fire sheds cinders, green spins veined leaves, and water throws off droplets.
 void Fragment(int c,float x,float y,float radius,float angle){
  if(radius<.6f)return;
  if(c==2){
   Sphere(x,y,radius,spellEdge[c]);
   Sphere(x,y,radius*.82f,spellBody[c]);
   Sphere(x-radius*.3f,y-radius*.3f,radius*.34f,"FFFFFF");
   return;
  }
  Rotate(angle,x,y);
  if(c==1){
   Box(x-1.6f*radius,y-.73f*radius,3.2f*radius,1.46f*radius,spellEdge[c],radius);
   Box(x-1.35f*radius,y-.6f*radius,2.7f*radius,radius,spellBody[c],radius);
   Box(x-1.25f*radius,y-.18f*radius,2.6f*radius,.35f*radius,spellLight[c],radius);
  }else{
   Box(x-2*radius,y-.55f*radius,4*radius,1.1f*radius,spellEdge[c],radius);
   Box(x-radius,y-.35f*radius,2.8f*radius,.7f*radius,spellLight[c],radius);
  }
  Rotate(-angle,x,y);
 }
 void SpellCore(int c,float x,float y,float r){
  if(r<1)return;
  Picture("glow",x-2*r,y-2*r,4*r,4*r);
  Sphere(x,y,1.45f*r,spellHalo[c]);
  Sphere(x,y,r,spellEdge[c]);
  Sphere(x,y,.89f*r,spellBody[c]);
  if(c==0){
   for(int i=0;i<4;i++){
    float ct=(time*3+i*.25f)%1;
    Sphere(x+.42f*r*Wave(i*5+time*11),y-ct*r*1.6f,(1-ct)*r*.68f,spellBody[c]);
   }
  }else if(c==1){
   Rotate(time*135,x,y);
   Box(x-.56f*r,y-.56f*r,1.12f*r,1.12f*r,spellLight[c],1);
   Rotate(-time*135,x,y);
  }else{
   Sphere(x-.34f*r,y-.42f*r,.26f*r,"FFFFFF");
  }
  Sphere(x,y,r*.56f,spellLight[c]);
  Sphere(x,y,r*.32f,"FFFFFF");
 }
 void Impact(int c,float x,float y,float elapsed,float scale){
  if(elapsed<0||elapsed>.63f)return;
  float t=elapsed/.63f;
  float flash=scale*Unit(1-4*t);
  if(flash>0){
   Picture("glow",x-98*flash,y-98*flash,196*flash,196*flash);
   Sphere(x,y,43*flash,spellHalo[c]);
   Sphere(x,y,24*flash,"FFFFFF");
  }
  for(int i=0;i<17;i++){
   float a=i*2.4f;
   float d=(float)Math.Sqrt(t)*(32+i%7*8)*scale;
   float fall=t*t*(c==0?-29:51);
   Fragment(c,x+Wave(a+1.57f)*d,y+Wave(a)*d+fall,6*(1-t)*scale,a*57.3f+(c==1?t*270:0));
  }
 }
 float fanHover,fanTime,handPeekUntil;
 void RivalHand(){
  int count=pip.hand.Count;
  bool over=page=="field"&&dragged==null&&Math.Abs(mouseX-200)<80&&mouseY>=-Inset&&mouseY<27;
  if(page=="field")Tap(120,-Inset,160,Inset+27,()=>handPeekUntil=time+1.65f);
  bool show=over||page=="field"&&handPeekUntil>time;
  float dt=Math.Min(.06f,Math.Max(0,time-fanTime));
  fanTime=time;
  fanHover=Unit(fanHover+(show?1:-1)*dt/.15f);
  float k=EaseBook(fanHover),zoom=1+.105f*k;
  float width=33*zoom,height=46*zoom;
  float stride=Math.Min(28*zoom,(145*zoom-width)/Math.Max(1,count-1));
  for(int i=0;i<count;i++){
   float offset=(i-(count-1)*.5f)*stride;
   float arc=offset/56;
   float cx=200+offset,cy=-Inset+14+2*k-5*arc*arc;
   float angle=-13*arc;
   Rotate(angle,cx,cy);
   Picture("shadow",cx-width*.64f,cy+5,width*1.28f,25);
   SpellPage(null,i%3,0,cx-width*.5f,cy-height*.5f,width,height);
   Rotate(-angle,cx,cy);
  }
  if(k>0){
   float x=200+Math.Max(0,count-1)*stride*.5f+width*.5f+12;
   AwardOpacity(k);
   Sphere(x,4,14,"DCA655");
   Sphere(x,4,12.5f,"401A55");
   T(x-12,-8,24,24,count.ToString(),15,Paper,true);
   AwardOpacity(1);
  }
 }
 void Arena(bool clash){
  BattleScene(clash);
  if(clash){
   BindPage(time-started);
   if(time-started>=StrikeAt){
    string turnLabel=game.result==0?"Tie":game.result>0?"Clash won":"Clash lost";
    T(25,20,350,64,turnLabel,37,RecapInk,true);
   }
   if(time-started>=LaunchAt)RecapSpells();
   CombatChanges(time-impactTime);
   return;
  }
  RivalHand();
  Pile(18,12,pip);
  Row(pip);
  Box(334,22,41,41,"986D522E",21);
  Box(335,23,39,39,"EE122130",20);
  for(int i=-1;i<=1;i++)Box(345,41+i*6,19,2,Paper,1);
  Tap(330,17,50,51,()=>{back="field";Go("help");});
  Scroll(pip,23,132,127,83);
  Scroll(me,247,329+PlayerDrop,131,86);
  if(page=="field"&&reward!=null){
   if(reward.player.Awarded&&time-rewardAt<1.8f)
    Ascension(time-rewardAt,reward.player.Completed);
   RewardChanges(reward.player,true,time-rewardAt,false);
   RewardChanges(reward.bot,false,time-rewardAt,false);
  }
  Row(me);
  Pile(336,431+PlayerDrop,me);
 }
 protected virtual void TiltedTome(int colour,float cx,float cy,float w,float h,float tilt){
  Picture("tome"+colour,cx-w*.5f,cy-h*.5f,w,h);
 }
 void DrawBoard(){
  Arena(false);
  Hand();
 }
 void AttackSeal(float x,float y,int amount,float scale){
  float w=46*scale,h=25*scale;
  Box(x-w*.5f-1,y-h*.5f-1,w+2,h+2,"FFDB84",h*.48f);
  Box(x-w*.5f,y-h*.5f,w,h,"492315",h*.48f);
  Picture("bolt0",x-20*scale,y-10*scale,15*scale,20*scale);
  T(x-6*scale,y-h*.5f,25*scale,h,amount.ToString(),16,Paper,true);
 }
 void Field(){
  DrawBoard();
  if(play.prepare!=null&&play.prepare.card.NextColour(play.into)!=play.into){
   var d=play.prepare.card;
   int other=d.NextColour(play.into);
   // Cycle only through the tomes that can learn this page.
   Box(279,766+PlayerDrop,46,46,"BDDCAB56",23);
   Box(281,768+PlayerDrop,42,42,tone[other],21);
   Box(283,770+PlayerDrop,38,16,"28FFFFFF",9);
   for(int j=0;j<2;j++){
    Rotate(180*j,302,789+PlayerDrop);
    Box(291,784+PlayerDrop,22,2,Paper,1);
    Rotate(45,313,785+PlayerDrop);
    Box(304,784+PlayerDrop,10,2,Paper,1);
    Rotate(-45,313,785+PlayerDrop);
    Rotate(-180*j,302,789+PlayerDrop);
   }
   Tap(277,764+PlayerDrop,51,51,()=>Prepare(play.prepare,other));
  }
  if(!me.Legal(play,game.turn))castSchool=-1;
  else{
   CastBounds(out int left,out int width);
   int total=game.PreviewAttack(me,play.cast,play.colour,play);
   CastButton(left,width,total);
   if(dragged==null){
    float x=SlotX(play.colour)-25;
    Picture("glow",x-21,448+PlayerDrop,42,42);
    Picture("bolt0",x-10,456+PlayerDrop,20,26);
   }
  }
  FloatingPage();
 }
 void CastBounds(out int left,out int width){
  bool switchable=play.prepare!=null&&play.prepare.card.NextColour(play.into)!=play.into;
  left=switchable?19:56;
  width=switchable?256:288;
 }
 protected bool OnCast(float x,float y){
  if(page!="field"||!me.Legal(play,game.turn))return false;
  CastBounds(out int left,out int width);
  return x>=left&&x<left+width&&y>=762+PlayerDrop&&y<815+PlayerDrop;
 }
 int castSchool=-1;
 float castBegan,castLast,castOver,castPress;
 protected virtual void CastMagic(int school,float cx,float cy,float width,float height,float strength,float age){}
 protected virtual void CastFace(int school,float cx,float cy,float w,float h,float strength,float age)=>
  Picture("dark",cx-w*.5f,cy-h*.5f,w,h);
 void CastButton(float left,float width,int attack){
  const int y=762+PlayerDrop,h=53;
  bool over=dragged==null&&mouseX>=left&&mouseX<left+width&&mouseY>=y&&mouseY<y+h;
  Tap(left,y,width,h,Clash);
  if(castSchool!=play.colour||castLast<started){
   castSchool=play.colour;
   castLast=time;
   castOver=castPress=0;
  }
  float dt=Math.Max(0,time-castLast);
  castLast=time;
  if(over&&castOver<=0)castBegan=time;
  castOver=Unit(castOver+dt*(over?4:-5.6f));
  castPress=Unit(castPress+dt*(over&&pointerDown?12:-9));
  float strength=EaseBook(castOver),press=EaseBook(castPress);
  float age=Math.Max(0,time-castBegan);
  float k=1+.032f*strength-.054f*press;
  float cx=left+width*.5f,cy=y+h*.5f-2*strength+3*press,w=width*k,height=h*k;
  Picture("shadow",cx-w*.52f,cy-height*.23f,w*1.04f,height*.94f);
  if(strength>0){
   CastMagic(castSchool,cx,cy,w,height,strength,age);
   if(castSchool==1)CastVines(cx,cy,w,height,strength,age,false);
  }
  CastFace(castSchool,cx,cy,w,height,strength,age);
  if(strength>0&&castSchool==1)CastVines(cx,cy,w,height,strength,age,true);
  float start=cx-(width*.5f-35)*k;
  T(start,cy-15,44*k,30,"Cast",18,Paper,true);
  Box(start+49*k,cy-10,1.3f,20,"B3FAE5BF",1);
  T(start+54*k,cy-15,(width-173)*k,30,play.cast?.card.name??NoSpell,17,Paper,true);
  AttackSeal(cx+(width*.5f-57)*k,cy,attack,k);
 }
 protected virtual void PlayClash(int outcome,int colour,bool blocked){}
 void Clash(){
  if(play.prepare!=null)beforeBinding=BoundCount(play.into);
  mineBefore=new BeforeClash(me);pipBefore=new BeforeClash(pip);
  delta=me.hp;botDelta=pip.hp;
  game.BeginClash(play,enemy);delta=me.hp-delta;botDelta=pip.hp-botDelta;
  impactTime=time+StrikeAt;
  Go("clash");PlayClash(game.result,game.result<0?enemy.colour:play.colour,me.absorbed>mineBefore.absorbed||pip.absorbed>pipBefore.absorbed);
 }
 protected float mouseX=-1,mouseY=-1;
 void Cast(Spell s){play.cast=s;play.colour=book;Go("field");}
}
}

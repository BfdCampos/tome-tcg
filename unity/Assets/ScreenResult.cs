using System;

namespace Tome {
public abstract partial class GameScreen {
 const string RecapInk="10243B",PlayerInk="50260E",PipInk="411B50";
 const float ClashSeconds=2.2f,RecapSeconds=2.4f;
 protected float FinaleAge=>Finished?time-rewardAt:-1;
 protected int MatchOutcome=>game==null?0:Math.Sign(me.hp-pip.hp);
 protected virtual void SkipClashAudio(){}
 void ShowClash(){
  Arena(true);
  action=null;
  SkipButton(ClashSeconds+RecapSeconds-(time-started));
  if(action==null&&time-started>=ClashSeconds)Go("result");
 }
 void SkipButton(float remaining){
  // This is the Cast slot, below the hand. It is inert on a fresh turn.
  int y=762+PlayerDrop;
  Button(131,y,138,53,"Skip",SkipTurn,false,19);
  float width=104*Unit(remaining/(ClashSeconds+RecapSeconds));
  Box(146,y-10,108,7,"553221",4);
  Box(148,y-9,104,5,"241524",3);
  if(width>0){
   Box(148,y-9,width,5,"D5902D",3);
   Box(148,y-9,width,2,"FFE598",1);
   Picture("glow",140+width,y-15,16,16);
  }
 }
 void SkipTurn(){
  // Damage is already committed. Awards wait until the recap is gone.
  if(page=="clash")SkipClashAudio();
  if(game.Over)Go("result");
  else Next();
 }
 void Result(){
  bool over=game.Over;
  string title=over ? (me.hp==pip.hp?"Draw":me.hp>0?"Victory":"Defeat")
                    : (game.result==0?"Tie":game.result>0?"Clash won":"Clash lost");
  if(over){
   if(game.AwaitingRewards)game.FinishClash();
   BeginAwards();
  }
  if(over&&MatchOutcome>0)Fireworks(FinaleAge);
  BattleScene(false);
  float bounce=over?Wave(Unit(FinaleAge/.48f)*(float)Math.PI):0;
  T(25,20-7*bounce,350,64,title,37+(int)(5*bounce),RecapInk,true);
  RecapSpells();
  CombatChanges(Math.Max(.61f,time-impactTime));
  var turn=game.history[game.history.Count-1];
  // Two simultaneous quest scrolls use this line for their celebration first.
  bool captions=over&&turn.player.Awarded&&turn.bot.Awarded&&(turn.player.Completed||turn.bot.Completed);
  if(!captions||FinaleAge>=1.46f)
   PageReturn(turn,over?675:613,captions?FinaleAge-1.46f:time-started);
  if(!over&&time-started>=.3f)Tap(0,-Inset,400,CanvasHeight,Next);
  Button(146,688,108,44,"Log",OpenJournal);
  if(over){
   FinalAward();
   // Keep both final choices clear of the entire Skip touch target.
   Button(48,738,140,50,"Home",()=>Go("home"),false,18);
   Button(212,738,140,50,"Rematch",Start,true,18);
  }else{
   SkipButton(RecapSeconds-(time-started));
   if(time-started>=RecapSeconds&&!pointerDown&&action==null)Next();
  }
 }

 void PageReturn(ClashRecord turn,float y,float age){
  var source=turn.player.returnedPage!=null?turn.player:turn.bot;
  if(source.returnedPage==null)return;
  // Explain a return only when it happened, on the same turn as the hit.
  var destination=source==turn.bot?"your hand":"Pip’s hand";
  float reveal=RollEase(age/.22f);
  y+=8*(1-reveal);
  AwardOpacity(reveal);
  if(y<660){
   Picture("journal",47,y-42,306,84);
   Picture(source.cast.art,77,y-18,36,36);
   T(120,y-21,197,22,source.cast.name,17,GuideInk,true);
   T(120,y,197,22,source.returnedPage.name+" to "+destination,15,GuideInk);
  }else T(22,y-12,356,24,source.cast.name+" returned "+source.returnedPage.name+" to "+destination,14,RecapInk);
  AwardOpacity(1);
 }
 static readonly string[] ribbons={"C83057","078FA4","F99A10","8649C6","368652","F16B32"};
 void Fireworks(float age){
  if(age>=4.5f)return;
  Burst(74,50,.16f,0);
  Burst(321,46,.52f,1);
  Burst(186,205,.94f,2);
  Burst(45,63,1.32f,3);
  Burst(354,95,1.63f,4);
  Burst(193,67,2.05f,5);

  // Two little paper cannons above the controls. Each strip tumbles
  // independently, then slows and flutters as it falls.
  for(int i=0;i<66;i++){
   float t=age-.24f-(i%8)*.054f;
   if(t<=0||t>=3.7f)continue;
   float seed=i*2.39996f;
   float side=i%2==0?1:-1;
   float x=200+side*(214-(225+174*Wave(seed))*(1-(float)Math.Exp(-1.4f*t)))+12*Wave(t*6+seed);
   float y=655-(1130+245*Wave(seed*7))*t+640*t*t;
   float peak=(1130+245*Wave(seed*7))/1280;
   if(t>peak){
    float fall=t-peak;
    y=655-640*peak*peak+198*fall-38*(1-(float)Math.Exp(-5.2f*fall))+7*Wave(seed+t*5);
   }
   if(x<0||x>400||y>676||y<0)continue;
   float angle=seed*75+t*(190+100*Wave(seed*3));
   float w=1+3*Math.Abs(Wave(seed+9*t));
   Rotate(angle,x,y);
   Box(x-w*.5f,y-4,w,8,ribbons[i%6],.4f);
   Box(x-w*.5f,y-4,w,2,"80FFFFD1",.4f);
   Rotate(-angle,x,y);
  }

  void Burst(float x,float y,float at,int colour){
   float t=(age-at)/.91f;
   if(t<=0||t>=1)return;
   float d=1-(1-t)*(1-t)*(1-t);
   Flare(x,y,19*Unit(1-4*t));
   for(int i=0;i<26;i++){
    float a=i*2.4f+colour;
    float r=(31+5*(i%7))*d;
    float px=x+r*Wave(a+1.571f),py=y+r*Wave(a)+t*t*25;
    float len=(14-3*d)*(1-t*t);
    float angle=a*57.296f;
    Rotate(angle,px,py);
    Box(px-len,py-1.45f*(1-t*t),len*1.25f,2.9f*(1-t*t),ribbons[i%4==0?2:colour],1);
    Rotate(-angle,px,py);
    if(i%6==0)Flare(px,py,len*.79f);
   }
  }
 }

 static readonly string[] PowerArt={"red-orb","green-orb","blue-orb"};
 const string NoSpell="No spell";
 static readonly string[] PowerRules={"Win to deal","the damage","shown."};
 readonly Card myPowerPage=new Card(),pipPowerPage=new Card();
 void PowerPage(bool mine,SideRecord side,int x,int y,int w,int h){
  // This display page uses the attack after auras, before shields or quest rewards.
  var d=mine?myPowerPage:pipPowerPage;
  d.name=NoSpell;
  d.art=PowerArt[side.colour];
  d.colour=side.colour;
  d.potency=side.attack;
  Picture("shadow",x-w*.14f,y+h*.6f,w*1.38f,h*.56f);
  PrintedPage(d,-2,PowerRules,x,y,w,h);
 }
 void RecapSpells(){
  float emphasis=page=="clash"?Unit((time-started-StrikeAt)/.18f):1;
  var last=game.history[game.history.Count-1];
  void Face(SideRecord side,int cx,int cy,bool mine){
   float growth=game.result==(mine?1:-1)?emphasis:0;
   int w=120+2*(int)Math.Round(6*growth),h=160+2*(int)Math.Round(8*growth);
   int x=cx-w/2,y=cy-h/2;
   if(side.cast!=null)Tile(side.cast,x,y,w,h,false,side.colour);
   else PowerPage(mine,side,x,y,w,h);
   T(cx-75,cy+89,150,27,mine?"You":"Pip",18,mine?PlayerInk:PipInk,true);
  }
  Face(last.player,106,174,true);
  Face(last.bot,297,435,false);
 }

}
}

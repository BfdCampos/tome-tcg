using System;

namespace Tome {
public abstract partial class GameScreen {
 const string RecapInk="10243B",PlayerInk="50260E",PipInk="411B50";
 const float ClashSeconds=2.2f,RecapSeconds=2.4f;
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
  // Resolve ran when Cast was committed. Never resolve or draw twice.
  if(page=="clash")SkipClashAudio();
  if(game.Over)Go("result");
  else Next();
 }
 void Result(){
  bool over=game.Over;
  string title=over ? (me.hp==pip.hp?"Draw":me.hp>0?"Victory":"Defeat")
                    : (game.result==0?"Tie":game.result>0?"Clash won":"Clash lost");
  if(over)BeginAwards();
  BattleScene(false);
  T(25,20,350,64,title,37,RecapInk,true);
  RecapSpells();
  CombatChanges(Math.Max(.61f,time-impactTime));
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

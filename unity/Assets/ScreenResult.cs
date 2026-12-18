using System;

namespace Tome {
public abstract partial class GameScreen {
 const string RecapInk="10243B",PlayerInk="50260E",PipInk="411B50";
 void Result(){
  bool over=game.Over;
  string title=over ? (me.hp==pip.hp?"Draw":me.hp>0?"Victory":"Defeat")
                    : (game.result==0?"Tie":game.result>0?"Clash won":"Clash lost");
  BattleScene(false);
  T(25,20,350,64,title,37,RecapInk,true);
  RecapHit(pip,pipBefore,104,178);
  RecapHit(me,mineBefore,294,364+HeroDrop);

  // Go() resets offset to zero. Positive offsets are one-based log pages.
  if(offset==0){
   RecapSpells();
   // Allow the impact to settle. The log button below takes priority over a skip.
   if(!over&&time-started>=.3f)Tap(0,-Inset,400,CanvasHeight,Next);
  }else RecapLog();
  Button(146,688,108,44,offset==0?"Log":"Close",()=>{
   if(offset==0)offset=1;
   else Go("result"); // Give the recap its full reading time again after closing.
  });
  if(over){
   Button(48,762,140,54,"Home",()=>Go("home"),false,18);
   Button(212,762,140,54,"Rematch",Start,true,18);
  }else if(offset==0&&time-started>=2.4f&&!pointerDown&&action==null)Next();
 }

 void RecapHit(Mage side,BeforeClash before,int x,int y){
  int lost=side.lost-before.lost,blocked=side.absorbed-before.absorbed;
  if(lost+blocked==0)return;
  if(lost>0)T(x-84,y-24,168,48,"-"+lost+" HP",31,RecapInk,true);
  if(blocked>0)T(x-84,y+(lost>0?21:-16),168,32,"Blocked "+blocked,20,RecapInk,true);
 }

 void RecapSpells(){
  void Face(Move move,int x,string owner){
   T(x-75,490,150,29,owner,18,move==play?PlayerInk:PipInk,true);
   if(move.cast!=null)Tile(move.cast.card,x-63,520,122,165,false,move.colour);
   else{
    Picture("shadow",x-70,570,140,85);
    TiltedTome(move.colour,x,574,102,117,.24f);
    T(x-72,626,144,32,"Power",18,RecapInk,true);
   }
  }
  Face(play,110,"You");
  Face(enemy,290,"Pip");
 }

 void RecapLog(){
  int first=(offset-1)*5, pages=(game.events.Count+4)/5;
  int count=Math.Min(5,game.events.Count-first);
  for(int i=0;i<count;i++)
   T(21,493+i*31,358,30,game.events[first+i],16,RecapInk);
  if(pages<=1)return;
  if(offset>1)Button(32,634,120,44,"Previous",()=>offset--);
  T(152,634,96,44,offset+" / "+pages,16,RecapInk);
  if(offset<pages)Button(248,634,120,44,"More",()=>offset++);
 }
}
}

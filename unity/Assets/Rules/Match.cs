using System;
using System.Collections.Generic;
using System.Linq;
namespace Tome {
public partial class Match {
 public Mage player=new Mage(),bot=new Mage();
 public int turn=1,seed,result;
 public bool Over=>player.hp==0||bot.hp==0;
 public List<string> events=new List<string>();
 uint state;
 int Roll(int n){
  state^=state<<13;state^=state>>17;state^=state<<5;
  return (int)(state%(uint)n);
 }
 void Shuffle<T>(List<T> list){
  for(int i=list.Count-1;i>0;i--){
   int j=Roll(i+1);T temp=list[i];list[i]=list[j];list[j]=temp;
  }
 }
 public Match(Library lib,int seed){
  this.seed=seed;state=seed==0?1u:(uint)seed;
  foreach(var p in new[]{player,bot}){
   foreach(int i in p==player?lib.deck:Enumerable.Range(0,13).ToList())
    p.deck.Add(new Spell{card=lib.cards[i].Copy()});
   Shuffle(p.deck);Shuffle(p.quests);
   for(int i=0;i<3;i++)p.Draw();
  }
 }
 public void Open(Mage p,int slot,IEnumerable<Spell> swap){
  int q=p.quests[slot];p.quests.RemoveAt(slot);Shuffle(p.quests);p.quests.Insert(0,q);
  var old=swap.ToList();
  foreach(var s in old)if(!p.hand.Remove(s))throw new ArgumentException();
  foreach(var s in old)p.Draw();
  p.deck.AddRange(old);Shuffle(p.deck);p.Draw();
 }
 public Move Think(Mage p,Mage other){
  var m=new Move();
  if(p.hand.Count>0){
   var options=p.hand.Where(s=>p.Top(s.card.FirstColour)==null).ToList();
   if(options.Count==0)options=p.hand;
   m.prepare=options[Roll(options.Count)];
   var d=m.prepare.card;
   // Preserve seeded decisions for existing one- and two-colour pages.
   if(d.colourless||d.BookmarkMask==7)m.into=Roll(3);
   else {
    int first=d.FirstColour,next=d.NextColour(first);
    m.into=next!=first&&Roll(2)==0?next:first;
   }
  }
  int high=int.MinValue;
  for(int c=0;c<3;c++){
   if(c==0&&p.redLock==turn)continue;
   var choices=p.books[c].Where(s=>s.seal!=turn).ToList();
   if(m.prepare!=null&&m.into==c)choices.Add(m.prepare);
   var best=choices.OrderByDescending(s=>s.card.Value(c)+s.growth+Roll(5)).FirstOrDefault();
   int score=Roll(16)+(best==null?0:3+best.card.Value(c))+(other.Top((c+1)%3)!=null?3:0);
   if(score>high){high=score;m.colour=c;m.cast=best;}
  }
  return m;
 }
 void Filter(Mage p){
  if(p.deck.Count==0)return;
  p.Draw();var s=p.hand[Roll(p.hand.Count)];p.hand.Remove(s);p.deck.Add(s);Shuffle(p.deck);
 }
 void Reveal(Mage p,Move m){
  if(m.abandon)p.Advance();
  if(m.prepare!=null){
   p.hand.Remove(m.prepare);m.prepare.colour=m.into;p.books[m.into].Add(m.prepare);
   if(m.prepare.Effect==18)Filter(p);
  }
  if(m.cast!=null){var b=p.books[m.colour];b.Remove(m.cast);b.Add(m.cast);}
 }
 public int Value(Mage p,Spell s){
  if(s.dampen==turn)return 0;
  int extra=s.Effect==8&&p.hp<=10?20:s.Effect==12?player.books[0].Count+bot.books[0].Count:0;
  return s.card.Value(s.colour)+s.growth+extra;
 }
 Spell Strongest(Mage p,IEnumerable<Spell> list)=>list.Where(s=>s!=null).OrderByDescending(s=>Value(p,s)).FirstOrDefault();
 void Remove(Mage p,Spell s,int kind){
  if(s==null||s.colour<0||!p.books[s.colour].Remove(s))return;
  s.colour=-1;s.seal=s.dampen=s.growth=0;
  if(kind==9)p.hand.Add(s);
  if(kind==15){p.deck.Add(s);Shuffle(p.deck);}
  events.Add(s.card.name+(kind==9?" returned":kind==15?" buried":" destroyed"));
 }
 void Attack(Mage target,int amount,string source){
  int before=target.hp,block=target.absorbed;
  target.Hit(amount);
  string name=target==player?"You":"Pip";
  int stopped=target.absorbed-block;
  if(stopped>0)events.Add(name+" blocked "+stopped+" with shield");
  events.Add(source+"  ·  "+name+" lost "+(before-target.hp)+" HP");
 }
 void Win(Mage p,Move a,Mage o,Move b){
  p.wins++;if(a.colour==2)p.blueWins++;
  var s=a.cast;var target=o.Top(b.colour);
  int loss=b.cast?.Effect??0;
  int aura=p.books.Count(t=>t.LastOrDefault()?.Effect==(s==null?11:6));
  int hit=p.power+(s==null?3*aura:Value(p,s)+(a.colour==0?2*aura:0));
  Attack(o,Math.Max(0,hit),s?.card.name??"Power");
  if(s!=null&&s.Effect!=0&&s.Effect!=7&&s.Effect!=17)events.Add(Card.Effects[s.Effect]);
  switch(s?.Effect){
   case 1:Attack(o,3,s.card.name);break;
   case 2:p.Gain(7);break;
   case 3:s.growth+=2;break;
   case 4:if(target!=null)target.dampen=turn+1;break;
   case 5:Attack(o,2,s.card.name);break;
   case 9:case 15:Remove(o,target,s.Effect);break;
   case 10:Filter(p);break;
   case 13:var best=Strongest(o,o.All);if(best!=null)best.seal=turn+1;break;
   case 14:o.redLock=turn+1;break;
   case 16:Remove(o,o.Top(2),16);Remove(p,s,16);break;
  }
  if(loss==7){o.Gain(2);events.Add("Defender gained 2 shield");}
  if(loss==17){o.hp=Math.Min(80,o.hp+3);events.Add("Defender healed 3");}
 }
 public void Resolve(Move a,Move b){
  if(Over||!player.Legal(a,turn)||!bot.Legal(b,turn))throw new ArgumentException("Illegal commitment");
  events.Clear();
  Reveal(player,a);Reveal(bot,b);
  result=a.colour==b.colour?0:(a.colour+1)%3==b.colour?1:-1;
  if(result==0){
   Attack(player,bot.power/10,"Tie");Attack(bot,player.power/10,"Tie");
   if(a.cast?.Effect==1)Attack(bot,3,a.cast.card.name);
   if(b.cast?.Effect==1)Attack(player,3,b.cast.card.name);
  }else if(result==1)Win(player,a,bot,b);else Win(bot,b,player,a);
  bool x=Check(player,a,result),y=Check(bot,b,-result);
  var t=Strongest(bot,bot.books.Select(l=>l.LastOrDefault()));
  var u=Strongest(player,player.books.Select(l=>l.LastOrDefault()));
  if(x)Remove(bot,t,16);
  if(y)Remove(player,u,16);
  if(!Over){turn++;player.Draw();bot.Draw();}
 }
}
}

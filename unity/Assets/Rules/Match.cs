using System;
using System.Collections.Generic;
using System.Linq;
namespace Tome {
public partial class Match {
 public Mage player=new Mage(),bot=new Mage();
 public int turn=1,seed,result;
 public bool Over=>player.hp==0||bot.hp==0;
 public List<string> events=new List<string>();
 public readonly List<ClashRecord> history=new List<ClashRecord>();
 Move pendingPlayer,pendingBot;
 internal Spell ReturnedToPlayer {get;private set;}
 public bool AwaitingRewards=>pendingPlayer!=null;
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
    p.deck.Add(new Spell{card=lib.cards[i].Copy(),finish=p==player?lib.finish:PageFinish.Plain});
   Shuffle(p.deck);Shuffle(p.quests);
   for(int i=0;i<3;i++)p.Draw();
  }
 }
 public void Open(Mage p,int slot,IEnumerable<Spell> swap){
  p.draws.Clear();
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
   var choices=p.books[c].CombatOrder.Where(s=>s.seal!=turn).ToList();
   if(m.prepare!=null&&m.into==c)choices.Add(m.prepare);
   var best=choices.OrderByDescending(s=>s.card.Value(c)+s.growth+Roll(5)).FirstOrDefault();
   int score=Roll(16)+(best==null?0:3+best.card.Value(c))+(other.Top((c+1)%3)!=null?3:0);
   if(score>high){high=score;m.colour=c;m.cast=best;}
  }
  return m;
 }
 string Who(Mage p)=>p==player?"You":"Pip";
 void Filter(Mage p){
  if(p.deck.Count==0)return;
  p.Draw();var s=p.hand[Roll(p.hand.Count)];p.hand.Remove(s);p.deck.Add(s);Shuffle(p.deck);
  events.Add(Who(p)+" drew a page and buried one");
 }
 void Reveal(Mage p,Move m){
  if(m.abandon){p.Advance(turn+1);events.Add(Who(p)+" abandoned a quest");}
  if(m.prepare!=null){
   p.hand.Remove(m.prepare);m.prepare.colour=m.into;p.books[m.into].Add(m.prepare);
   if(m.prepare.Effect==18)Filter(p);
  }
  if(m.cast!=null)p.books[m.colour].Activate(m.cast);
 }
 public int Value(Mage p,Spell s)=>Potency(p,s,s.colour,false);
 int Potency(Mage p,Spell s,int colour,bool addingRed){
  if(s.dampen==turn)return 0;
  int effect=s.card.Skill(colour);
  int extra=effect==8&&p.hp<=10?20:
            effect==12?player.books[0].Count+bot.books[0].Count+(addingRed?1:0):0;
  return s.card.Value(colour)+s.growth+extra;
 }
 Spell Strongest(Mage p,IEnumerable<Spell> list)=>list.Where(s=>s!=null).OrderByDescending(s=>Value(p,s)).FirstOrDefault();
 void Remove(Mage p,Spell s,int kind,SideRecord source=null){
  if(kind==9&&source?.cast==null)throw new ArgumentException("A return needs a source spell.");
  if(s==null||s.colour<0||!p.books[s.colour].Remove(s))return;
  s.colour=-1;s.seal=s.dampen=s.growth=0;
  if(kind==9){
   p.hand.Add(s);
   if(p==player)ReturnedToPlayer=s;
   source.returnedPage=s.card.Copy();
   events.Add(source.cast.name+" returned "+s.card.name+" to hand");
   return;
  }
  if(kind==15){p.deck.Add(s);Shuffle(p.deck);}
  events.Add(Who(p)+" · "+s.card.name+(kind==15?" buried":" destroyed"));
 }
 void Attack(Mage target,int amount,string source){
  int before=target.hp,block=target.absorbed;
  target.Hit(amount);
  string name=Who(target);
  int stopped=target.absorbed-block;
  if(stopped>0)events.Add((before==target.hp?source+"  ·  ":"")+name+" blocked "+stopped+" with shield");
  if(before>target.hp)events.Add(source+"  ·  "+name+" lost "+(before-target.hp)+" HP");
  else if(stopped==0&&before>0)events.Add(source+"  ·  No damage");
 }
 void Shield(Mage p,int amount){
  int before=p.shield;
  p.Gain(amount);
  if(p.shield>before)events.Add(Who(p)+" gained "+(p.shield-before)+" shield");
 }
 // Project only this mage's choice. The rival's hidden learn can still
 // affect Star Chart when both moves are revealed.
 public int PreviewAttack(Mage p,Spell cast,int colour,Move plan)=>
  AttackTotal(p,cast,colour,plan,out _);
 int AttackTotal(Mage p,Spell cast,int colour,Move plan,out int potency){
  int into=plan?.prepare==null?-1:plan.into;
  potency=cast==null?0:Potency(p,cast,colour,into==0);
  int strength=p.power+potency;
  if(cast==null||colour==0){
   for(int c=0;c<p.books.Length;c++){
    // Reveal learns first, then brings the chosen spell to the top.
    var top=cast!=null&&colour==c?cast:into==c?plan.prepare:p.Top(c);
    if(top!=null&&top.card.Skill(c)==(cast==null?11:6))strength+=cast==null?3:2;
   }
  }
  return Math.Max(0,strength);
 }
 SideRecord Snapshot(Mage p,Move move){
  // Both learns are already present in the books.
  int attack=AttackTotal(p,move.cast,move.colour,null,out int potency);
  return new SideRecord(p,move,potency,attack);
 }
 void Win(Mage p,Move a,Mage o,Move b,SideRecord strike){
  p.wins++;if(a.colour==2)p.blueWins++;
  var s=a.cast;var target=o.Top(b.colour);
  int loss=b.cast?.Effect??0;
  // Report only bonuses that contributed to this hit, before damage caps
  // and shields. A passive card may be on top without boosting its own cast.
  int aura=strike.attack-Math.Max(0,p.power+strike.value);
  if(aura>0)events.Add(Who(p)+" · Aura added "+aura+" attack");
  if(s!=null&&s.dampen!=turn&&(s.Effect==8||s.Effect==12)){
   int bonus=strike.value-s.card.Value(a.colour)-s.growth;
   if(bonus>0)events.Add(s.card.name+" gained "+bonus+" potency");
  }
  Attack(o,strike.attack,s?.card.name??"No spell");
  switch(s?.Effect){
   case 1:Attack(o,3,s.card.name+" bonus");break;
   case 2:Shield(p,7);break;
   case 3:s.growth+=2;events.Add(s.card.name+" grew by 2 potency");break;
   case 4:
    if(target!=null){target.dampen=turn+1;events.Add(target.card.name+" dampened next turn");}
    break;
   case 5:Attack(o,2,s.card.name+" bonus");break;
   case 9:case 15:Remove(o,target,s.Effect,strike);break;
   case 10:Filter(p);break;
   case 13:
    var best=Strongest(o,o.All);
    if(best!=null){best.seal=turn+1;events.Add(best.card.name+" sealed next turn");}
    break;
   case 14:o.redLock=turn+1;events.Add(Who(o)+" · Red locked next turn");break;
   case 16:Remove(o,o.Top(2),16);Remove(p,s,16);break;
  }
  if(loss==7)Shield(o,2);
  if(loss==17){
   int before=o.hp;
   o.hp=Math.Min(80,o.hp+3);
   if(o.hp>before)events.Add(Who(o)+" healed "+(o.hp-before)+" HP");
  }
 }
 public void Resolve(Move a,Move b){
  BeginClash(a,b);
  FinishClash();
 }
 // Preserve both commitments even if the caller reuses its move objects
 // while inspecting the recap. The spells themselves stay in this match.
 static Move Committed(Move m)=>new Move{
  prepare=m.prepare,into=m.into,cast=m.cast,colour=m.colour,abandon=m.abandon
 };
 public void BeginClash(Move a,Move b){
  if(AwaitingRewards)throw new InvalidOperationException("The previous clash is still pending.");
  if(Over||!player.Legal(a,turn)||!bot.Legal(b,turn))throw new ArgumentException("Illegal commitment");
  events.Clear();
  player.draws.Clear();bot.draws.Clear();
  ReturnedToPlayer=null;
  Reveal(player,a);Reveal(bot,b);
  var mine=Snapshot(player,a);
  var theirs=Snapshot(bot,b);
  result=a.colour==b.colour?0:(a.colour+1)%3==b.colour?1:-1;
  if(result==0){
   Attack(player,bot.power/10,"Tie");Attack(bot,player.power/10,"Tie");
   if(a.cast?.Effect==1)Attack(bot,3,a.cast.card.name+" bonus");
   if(b.cast?.Effect==1)Attack(player,3,b.cast.card.name+" bonus");
  }else if(result==1)Win(player,a,bot,b,mine);else Win(bot,b,player,a,theirs);
  mine.BeforeQuest(player);
  theirs.BeforeQuest(bot);
  history.Add(new ClashRecord(this,mine,theirs));
  pendingPlayer=Committed(a);
  pendingBot=Committed(b);
 }
 public void FinishClash(){
  if(!AwaitingRewards)return;
  bool x=Check(player,pendingPlayer,result),y=Check(bot,pendingBot,-result);
  if(!Over){
   x|=Check(player,pendingPlayer,result,true);
   y|=Check(bot,pendingBot,-result,true);
  }
  var t=Strongest(bot,bot.books.Select(l=>l.Top));
  var u=Strongest(player,player.books.Select(l=>l.Top));
  if(x)Remove(bot,t,16);
  if(y)Remove(player,u,16);
  history[history.Count-1].Update(this);
  pendingPlayer=pendingBot=null;
  if(!Over){turn++;player.Draw();bot.Draw();}
 }
}
}

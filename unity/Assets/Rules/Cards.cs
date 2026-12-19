using System;
using System.Collections.Generic;
using System.Linq;
namespace Tome {
[Serializable] public class Card {
 public string name,art,school;
 public int colour,potency,effect,alt=-1,altPower,altEffect;
 public bool colourless;
 public int third=-1,thirdPower,thirdEffect;
 public Card(){}
 public Card(string n,string a,int c,int p,int e=0,string s="",int b=-1,int v=0,int f=0){
  name=n;art=a;colour=c;potency=p;effect=e;school=s;alt=b;altPower=v;altEffect=f;
 }
 // A colourless page has no bookmarks and carries the same profile into
 // any tome. An RGB page has three bookmarks and three separate profiles.
 static int Mark(int c)=>c>=0&&c<3?1<<c:0;
 public int BookmarkMask=>colourless?0:Mark(colour)|Mark(alt)|Mark(third);
 public int FirstColour=>colourless?0:colour;
 public bool CanLearn(int c)=>c>=0&&c<3&&(colourless||(BookmarkMask&Mark(c))!=0);
 public int NextColour(int current){
  if(current<0||current>=3)return FirstColour;
  for(int n=1;n<=3;n++){
   int c=(current+n)%3;
   if(CanLearn(c))return c;
  }
  return FirstColour;
 }
 public int Value(int c)=>colourless||c<0||c==colour?potency:c==alt?altPower:c==third?thirdPower:potency;
 public int Skill(int c)=>colourless||c<0||c==colour?effect:c==alt?altEffect:c==third?thirdEffect:effect;
 public Card Copy()=>(Card)MemberwiseClone();
 public static readonly string[] Colours={"Red","Green","Blue"};
 public static readonly string[] Effects={
 "Basic spell","Win or tie · Deal 3 more","Win · Gain 7 shield","Win · Grow by 2 potency",
 "Win · Dampen their top for 1 turn","Win · Deal 2 more","Aura · Red spells deal 2 more",
 "Lose · Gain 2 shield","At 10 HP or less · Add 20 potency","Win · Return their top to hand",
 "Win · Draw 1, bury a random card","Aura · Power-only hits deal 3 more","+1 per red spell in play",
 "Win · Seal strongest spell for 1 turn","Win · Lock red for 1 turn","Win · Bury their top",
 "Win · Destroy their top blue and this","Lose · Heal 3","Prepare · Draw 1, bury a random card"};
 public static List<Card> Starter()=>new List<Card>{
 new Card("Fireball","meteor-shower",0,5),
 new Card("Ember Bite","spreading-fire",0,0,1,"Pyromancer"),
 new Card("Flame Ward","prevent-harm",0,0,2),
 new Card("Rising Flame","syphon-fire",0,0,3),
 new Card("Frostbind","hailstorm",2,2,4,"Cryomancer"),
 new Card("Frostfire Bolt","frostfire-bolt",0,3,5,"",2,4),
 new Card("Kindling","burning-branch",1,2,6),
 new Card("Stoneskin","stomp",1,3,7,"Geomancer"),
 new Card("Last Stand","natures-wrath",1,3,8),
 new Card("Gale","windy-valley",2,3,9,"Airomancer"),
 new Card("Tidecaller","sacred-water",2,3,10,"Hydromancer"),
 new Card("Iron Stance","great-sword",1,0,11,"Somomancer"),
 new Card("Star Chart","purple-orb",2,0,12,"Astromancer"),
 new Card("Silence Rune","hex",2,2,13,"Cryomancer"),
 new Card("Eclipse","void-space",2,0,14,"Cryomancer"),
 new Card("Deep Bury","unstable-ground",1,2,15,"Geomancer"),
 new Card("Immolating Page","boiling-temperature",0,0,16),
 new Card("Soothing Rain","sacred-pool",2,3,17,"Hydromancer"),
 new Card("Scout's Omen","lucky-clover-wand",1,3,18),
 new Card("Frost-Ember Twin","frost-burn",0,3,5,"Pyro / Cryo",1,2,4)};
}
public enum PageFinish { Plain, Sun, Moon }
[Serializable] public class Library {
 public PageFinish finish;
 public List<Card> cards=Card.Starter();
 public List<int> deck=Enumerable.Range(0,13).ToList();
 public void RestoreLegacyColours(string json){
  // Older JsonUtility saves have no third field. Some deserializers leave
  // absent integers at zero, which would otherwise add a red bookmark.
  if(json.IndexOf("\"third\":",StringComparison.Ordinal)>=0)return;
  foreach(var card in cards)card.third=-1;
 }
}
public class Spell {
 public Card card;
 public PageFinish finish;
 public int colour=-1,growth,seal,dampen;
 public int Effect=>card.Skill(colour);
}
public sealed class SpellTome : IReadOnlyList<Spell> {
 // A cast changes the active spell, never the binding. Retain the combat
 // order too, so removing the active spell uncovers its predecessor.
 readonly List<Spell> pages=new List<Spell>(),active=new List<Spell>();
 public int School {get;}
 public SpellTome(int school){School=school;}
 public int Count=>pages.Count;
 public Spell this[int index]=>pages[index];
 public IEnumerator<Spell> GetEnumerator()=>pages.GetEnumerator();
 System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()=>GetEnumerator();
 internal IEnumerable<Spell> CombatOrder=>active;
 public Spell Top=>active.Count==0?null:active[active.Count-1];
 public void Add(Spell spell){pages.Add(spell);active.Add(spell);}
 public bool Remove(Spell spell){
  if(!pages.Remove(spell))return false;
  active.Remove(spell);
  return true;
 }
 internal void Activate(Spell spell){
  if(Top==spell)return;
  if(!active.Remove(spell))throw new ArgumentException("Spell is not in this tome.");
  active.Add(spell);
 }
}
public class Move {
 public Spell prepare,cast;
 public int into,colour=-1;
 public bool abandon;
}
public class Mage {
 public int hp=80,power=10,shield,absorbed,lost,wins,redLock,step,blueWins;
 public int objectiveTurn=1;
 public List<Spell> deck=new List<Spell>(),hand=new List<Spell>();
 public readonly SpellTome[] books={new SpellTome(0),new SpellTome(1),new SpellTome(2)};
 public IEnumerable<Spell> All=>books.SelectMany(b=>b.CombatOrder);
 public List<int> quests=Enumerable.Range(0,QuestBook.Count).ToList();
 public int Quest=>quests.Count==0?-1:quests[0];
 public Spell Top(int c)=>books[c].Top;
 // The view replays only actual draws, never a returned page or an empty deck.
 internal readonly List<(Spell page,int before)> draws=new List<(Spell,int)>();
 public void Draw(){
  if(deck.Count==0)return;
  draws.Add((deck[0],deck.Count));
  hand.Add(deck[0]);deck.RemoveAt(0);
 }
 public void Hit(int n){
  int absorb=Math.Min(shield,n);shield-=absorb;absorbed+=absorb;
  int damage=Math.Min(hp,n-absorb);hp-=damage;lost+=damage;
 }
 public void Gain(int n)=>shield=Math.Min(20,shield+n);
 public void Advance(int enteringTurn){quests.RemoveAt(0);step=0;objectiveTurn=enteringTurn;}
 public bool Legal(Move m,int turn){
  if(m.colour<0||m.colour>2||(m.colour==0&&redLock==turn))return false;
  if(m.abandon&&(Quest<0||m.prepare!=null))return false;
  if(m.prepare!=null&&(!hand.Contains(m.prepare)||!m.prepare.card.CanLearn(m.into)))return false;
  return m.cast==null||(m.cast.seal!=turn&&(books[m.colour].Contains(m.cast)||
   (m.cast==m.prepare&&m.into==m.colour)));
 }
}
}

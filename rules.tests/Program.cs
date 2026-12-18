using Tome;
using System;
using System.Linq;
using System.Text.Json;
using System.Runtime.CompilerServices;
static void Test(bool ok,[CallerArgumentExpression("ok")]string expression=null){
 if(!ok)throw new Exception("Assertion failed: "+expression);
}
static Match Duel(){
 var m=new Match(new Library(),17);
 foreach(var side in new[]{m.player,m.bot})side.quests.Clear();
 return m;
}
static Move Prepare(Mage side,string name,int colour=-1){
 var card=Card.Starter().Single(d=>d.name==name);
 var spell=new Spell{card=card};
 side.hand.Add(spell);
 if(colour<0)colour=card.colour;
 return new Move{prepare=spell,cast=spell,colour=colour,into=colour};
}
var lib=new Library();
var g=new Match(lib,1);
var p=g.player;
var saved=p.hand.ToList();
g.Open(p,1,saved);
Test(p.hand.Count==4&&!p.hand.Take(3).Intersect(saved).Any());
g.bot.quests.Clear();p.quests.Clear();
var hit=new Move{colour=0};
var miss=new Move{colour=1};
p.Gain(25);Test(p.shield==20);
g.Resolve(miss,hit);Test(p.hp==80&&p.shield==10);
Test(p.absorbed==10&&p.lost==0&&g.events.Contains("You blocked 10 with shield"));
g.Resolve(hit,hit);Test(p.shield==9&&g.bot.hp==79);
Test(g.result==0&&p.absorbed==11&&g.bot.lost==1&&g.events.Count(e=>e.StartsWith("Tie"))==2);
var grow=new Spell{card=lib.cards[3]};
p.hand.Add(grow);hit.prepare=hit.cast=grow;
g.Resolve(hit,miss);Test(g.bot.hp==69&&grow.growth==2);
hit.prepare=null;g.Resolve(hit,miss);Test(g.bot.hp==57);
p.quests.AddRange(new[]{0,1});
g.Resolve(hit,miss);Test(p.power==20&&p.Quest==1&&p.step==0);
p.hp=g.bot.hp=1;p.shield=0;g.Resolve(hit,new Move{colour=0});Test(g.Over&&p.hp==g.bot.hp);

// A loss shield is awarded after damage and cannot absorb that same hit.
var clash=Duel();
clash.player.Gain(6);
clash.Resolve(Prepare(clash.player,"Stoneskin"),Prepare(clash.bot,"Fireball"));
Test(clash.player.hp==71&&clash.player.absorbed==6&&clash.player.shield==2);
Test(clash.events.Any(e=>e.Contains("You lost 9 HP")));
clash.Resolve(Prepare(clash.player,"Ember Bite"),Prepare(clash.bot,"Ember Bite"));
Test(clash.result==0&&clash.player.hp==69&&clash.player.shield==0&&clash.bot.hp==76);

// Resolve both profiles, a single-turn debuff and expiry.
var blue=new Move{colour=2};
hit=new Move{colour=0};
clash=Duel();
var dual=Prepare(clash.player,"Frostfire Bolt",2);
clash.Resolve(dual,hit);
Test(clash.bot.hp==66&&clash.player.Top(2)==dual.cast);
var red=Prepare(clash.player,"Frostfire Bolt",0);
clash.Resolve(red,Prepare(clash.bot,"Frostbind"));
Test(clash.Value(clash.player,red.cast)==0);
red.prepare=null;
clash.Resolve(red,miss);
Test(clash.bot.hp==54&&clash.Value(clash.player,red.cast)==3);
clash.Resolve(red,miss);
Test(clash.bot.hp==39);

// Removal resets growth, and re-casting a covered aura makes it active again.
clash=Duel();
var rising=Prepare(clash.player,"Rising Flame");
clash.Resolve(rising,miss);
rising.prepare=null;
clash.Resolve(rising,Prepare(clash.bot,"Gale"));
Test(clash.player.hand.Contains(rising.cast)&&rising.cast.growth==0&&rising.cast.colour==-1);
var kindling=Prepare(clash.player,"Kindling");
clash.Resolve(kindling,blue);
clash.Resolve(Prepare(clash.player,"Stoneskin"),blue);
var fire=Prepare(clash.player,"Fireball");
int initial=clash.bot.hp;
clash.Resolve(fire,miss);
Test(clash.bot.hp==initial-15);
kindling.prepare=null;fire.prepare=null;
clash.Resolve(kindling,hit);
clash.Resolve(fire,miss);
Test(clash.bot.hp==initial-32);

clash=Duel();
var sealedSpell=Prepare(clash.player,"Fireball");
clash.Resolve(sealedSpell,Prepare(clash.bot,"Silence Rune"));
sealedSpell.prepare=null;
Test(!clash.player.Legal(sealedSpell,clash.turn)&&clash.player.Legal(hit,clash.turn));
clash.Resolve(hit,Prepare(clash.bot,"Eclipse"));
Test(!clash.player.Legal(hit,clash.turn)&&clash.player.Legal(blue,clash.turn));
clash.Resolve(blue,hit);
Test(clash.player.Legal(sealedSpell,clash.turn));
Console.WriteLine("Shield, ties, elemental profiles, dampen, bounce, aura, seal and lock passed.");
int max=0,wins=0;
for(int i=1;i<=1000;i++){
 lib.deck=Enumerable.Range(i%8,13).ToList();
 var m=new Match(lib,i);
 foreach(var side in new[]{m.player,m.bot})m.Open(side,i%3,side.hand.Take(i%4));
 while(!m.Over){
  m.Resolve(m.Think(m.player,m.bot),m.Think(m.bot,m.player));
  Test(m.turn<500);
  foreach(var side in new[]{m.player,m.bot}){
   Test(side.All.Concat(side.deck).Concat(side.hand).Distinct().Count()<=13);
   Test(side.shield<=20&&side.hp<=80);
  }
 }
 if(m.player.hp>0)wins++;
 max=Math.Max(max,m.turn);
}
Console.WriteLine($"1000 duels finished. Longest {max} turns. Player wins {wins}.");
var screen=new TestScreen();
screen.Run();

class TestScreen:GameScreen {
 float clock;
 static readonly JsonSerializerOptions Json=new(){IncludeFields=true};
 string saved;
 protected override void Save(Library data){saved=JsonSerializer.Serialize(data,Json);}
 void Reload(){lib=JsonSerializer.Deserialize<Library>(saved,Json);}
 protected override void Rename(string value,Action<string> apply)=>apply("Moonlight");
 protected override void Sound(int note){}
 protected override void Box(float x,float y,float w,float h,string c,float radius){}
 protected override void Picture(string asset,float x,float y,float w,float h){}
 protected override void Text(float x,float y,float w,float h,string s,int size,string colour,bool title){}
 void Press(int x,int y)=>Frame(x,y,clock+=2);
 public void Run(){
  artwork=new[]{"hex","fire"};
  Press(281,635); Press(200,754); Press(179,254); Press(200,753);
  Reload();
  if(lib.cards.Count!=21||lib.cards[20].name!="Moonlight")throw new Exception("Create");
  Press(320,166);Press(330,411);Press(330,451);Press(330,504);Press(200,753);
  Reload();
  var custom=lib.cards[20];
  if(custom.potency!=6||custom.effect!=1||custom.alt!=1)throw new Exception("Edit variant");
  Press(38,32);Press(89,640);Press(86,145);
  for(int i=0;i<3;i++)Press(330,690);
  Press(320,166); Press(183,754);
  Reload();
  if(!lib.deck.Contains(20)||lib.deck.Contains(0)||lib.deck.Count!=13)throw new Exception("Deck");
  var loaded=new Match(lib,23).player;
  var spell=loaded.deck.Concat(loaded.hand).Single(s=>s.card.name=="Moonlight");
  if(spell.card.Value(0)!=6||spell.card.Skill(0)!=1)throw new Exception("Saved spell in match");
  Press(173,567);Press(154,756);
  for(int i=0;i<100&&!Finished;i++){
   Press(42,571);Press(323,470);Press(201,751);Press(201,751);Press(-1,-1);Press(-1,-1);
   if(!Finished)Press(201,751);
  }
  if(!Finished)throw new Exception("Duel");
  Console.WriteLine("Create, deck swap, and duel via screen controls passed.");
 }
}

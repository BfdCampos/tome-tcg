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
var tomes=p.books.Concat(g.bot.books).ToArray();
Test(tomes.Distinct().Count()==6&&tomes.All(t=>t.Top==null));
Test(tomes.Select(t=>t.School).SequenceEqual(new[]{0,1,2,0,1,2}));
var saved=p.hand.ToList();
g.Open(p,1,saved);
Test(p.hand.Count==4&&!p.hand.Take(3).Intersect(saved).Any());
g.bot.quests.Clear();p.quests.Clear();
var hit=new Move{colour=0};
var miss=new Move{colour=1};
static void CheckQuestRecord(SideRecord side,int before,int step,int after,int next,bool awarded,bool completed){
 Test((side.questBefore,side.stepBefore,side.questAfter,side.stepAfter)==(before,step,after,next));
 Test(side.Awarded==awarded&&side.Completed==completed);
}
var quests=Duel();
quests.player.quests.AddRange(new[]{0,1}); // First Blood, then Trial by Fire.
quests.bot.quests.AddRange(new[]{5,3}); // Even Exchange, then Tide Mastery.
quests.Resolve(hit,miss);
quests.Resolve(hit,hit);
quests.Resolve(hit,new Move{colour=1,abandon=true});
quests.Resolve(hit,miss);
CheckQuestRecord(quests.history[0].player,0,0,0,1,true,false);
CheckQuestRecord(quests.history[0].bot,5,0,5,0,false,false);
CheckQuestRecord(quests.history[1].player,0,1,0,1,false,false);
CheckQuestRecord(quests.history[1].bot,5,0,5,1,true,false);
// Reveal handles abandonment before the clash snapshot. The new quest
// starts at step zero and earns nothing from the abandoned turn.
CheckQuestRecord(quests.history[2].bot,3,0,3,0,false,false);
Test(quests.history[2].events.Contains("Pip abandoned a quest"));
CheckQuestRecord(quests.history[3].player,0,1,1,0,true,true);
Test(quests.history[0].player.questPower==2&&quests.history[1].bot.questPower==2);
Test(quests.history[2].bot.questPower==0&&quests.history[2].bot.questShield==0);
// The third red win pays for both "Win 3 total" and "Win with red".
Test((quests.history[3].player.questPower,quests.history[3].player.questShield)==(8,0));
// Trial by Fire pays after Flame Ward. The quest receives credit only
// for shield that actually fits after the spell, including a full cap.
foreach(var (initialShield,reward) in new[]{(0,5),(11,2),(16,0)}){
 var trial=Duel();
 trial.bot.quests.Add(1);
 trial.bot.step=2;
 trial.bot.hp=10;
 trial.bot.Gain(initialShield);
 trial.Resolve(miss,Prepare(trial.bot,"Flame Ward"));
 var turn=trial.history.Single();
 CheckQuestRecord(turn.bot,1,2,-1,0,true,true);
 Test((turn.bot.questPower,turn.bot.questShield)==(5,reward));
 Test(turn.bot.shieldAfter==Math.Min(20,initialShield+7+reward));
 Test((turn.player.questPower,turn.player.questShield)==(0,0));
}
// Deep Study's last task destroys a spell without increasing power.
var study=Duel();
study.player.quests.Add(2);
study.player.step=2;
for(int i=0;i<5;i++)
 study.player.books[0].Add(new Spell{card=lib.cards[0],colour=0});
study.Resolve(hit,Prepare(study.bot,"Kindling"));
CheckQuestRecord(study.history.Single().player,2,2,-1,0,true,true);
Test((study.history.Single().player.questPower,study.history.Single().player.questShield)==(0,0));
Test(study.player.power==10&&study.bot.Top(1)==null);
CheckQuestRecord(study.history.Single().bot,-1,0,-1,0,false,false);
Console.WriteLine("Quest history tracks task progress, completion, abandonment and non-power rewards.");
// A global turn milestone pays out before anyone chooses the move for that
// turn. A duration objective starts its own clock when the objective appears.
var survive=QuestTask.SurviveTurns(3,4);
Test(survive.atTurnStart&&survive.power==4);
var milestone=Duel();
foreach(var side in new[]{milestone.player,milestone.bot}){
 side.quests.Add(4);
 Test(side.objectiveTurn==1&&!survive.completed(side,hit,0,3)&&survive.completed(side,hit,0,4));
}
milestone.Resolve(hit,hit);
milestone.BeginClash(hit,hit);
Test(milestone.turn==2&&milestone.player.power==10&&milestone.bot.power==10);
Test(milestone.history.All(r=>!r.player.Awarded&&!r.bot.Awarded));
milestone.FinishClash();
milestone.FinishClash();
Test(milestone.turn==3&&milestone.history.Count==2);
foreach(var side in new[]{milestone.player,milestone.bot}){
 Test(side.step==1&&side.power==12&&side.objectiveTurn==3);
 Test(!survive.completed(side,hit,0,5)&&survive.completed(side,hit,0,6));
}
var reached=milestone.history.Last();
foreach(var record in new[]{reached.player,reached.bot}){
 CheckQuestRecord(record,4,0,4,1,true,false);
 Test(record.questPower==2&&record.powerAfter==12);
}
Test(reached.turn==2&&reached.events.Count(e=>e.Contains("Reach turn 3"))==2);
milestone.Resolve(hit,hit);
Test(milestone.history.Last().player.attack==12&&milestone.history.Last().bot.attack==12);
Test(milestone.history.Last().player.questPower==0&&milestone.history.Last().bot.questPower==0);
Test(milestone.history.SelectMany(r=>r.events).Count(e=>e.Contains("Reach turn 3"))==2);

foreach(bool abandon in new[]{false,true}){
 var late=Duel();
 foreach(var side in new[]{late.player,late.bot}){
  side.quests.AddRange(new[]{abandon?0:1,4});
  // The seventh tie reduces 17 HP to 10, finishing Trial by Fire for both.
  if(!abandon){side.hp=17;side.step=2;}
 }
 for(int i=1;i<7;i++)late.Resolve(hit,hit);
 Test(late.turn==7&&late.player.power==10&&late.bot.power==10);
 var choice=new Move{colour=0,abandon=abandon};
 late.BeginClash(choice,choice);
 Test(late.player.power==10&&late.bot.power==10);
 late.FinishClash();
 late.FinishClash();
 int expected=abandon?12:17;
 Test(late.turn==8&&late.history.Count==7);
 foreach(var side in new[]{late.player,late.bot}){
  Test(side.Quest==4&&side.step==1&&side.power==expected&&side.objectiveTurn==8);
  Test(!survive.completed(side,hit,0,10)&&survive.completed(side,hit,0,11));
 }
 var seventh=late.history.Last();
 foreach(var record in new[]{seventh.player,seventh.bot}){
  CheckQuestRecord(record,abandon?4:1,abandon?0:2,4,1,true,!abandon);
  Test(record.powerAfter==expected&&record.questPower==expected-10);
 }
 Test(seventh.turn==7&&seventh.events.SequenceEqual(late.events));
 foreach(string name in new[]{"You","Pip"})
  Test(seventh.events.Count(e=>e.StartsWith(name)&&e.Contains("Reach turn 3"))==1);
 late.Resolve(hit,hit);
 Test(late.history.Last().player.attack==expected&&late.history.Last().bot.attack==expected);
 Test(late.player.power==expected&&late.bot.power==expected);
 Test(late.history.SelectMany(r=>r.events).Count(e=>e.Contains("Reach turn 3"))==2);
}
Console.WriteLine("Turn milestones pay before move selection, including late quest completion and abandonment.");
p.Gain(25);Test(p.shield==20);
g.Resolve(miss,hit);Test(p.hp==80&&p.shield==10);
Test(p.absorbed==10&&p.lost==0&&g.events.Single().EndsWith("You blocked 10 with shield"));
g.Resolve(hit,hit);Test(p.shield==9&&g.bot.hp==79);
Test(g.result==0&&p.absorbed==11&&g.bot.lost==1&&g.events.Count(e=>e.StartsWith("Tie"))==2);
var grow=new Spell{card=lib.cards[3]};
p.hand.Add(grow);hit.prepare=hit.cast=grow;
g.Resolve(hit,miss);Test(g.bot.hp==69&&grow.growth==2);
hit.prepare=null;g.Resolve(hit,miss);Test(g.bot.hp==57);
Test(p.books[0]==tomes[0]&&tomes[0].Top==grow&&p.Top(0)==grow&&tomes[3].Top==null);
Test(g.history[2].player.value==0&&g.history[2].player.attack==10);
Test(g.history[3].player.value==2&&g.history[3].player.attack==12);
Test(g.history[3].player.learned==null&&g.history[3].player.into==-1);
p.quests.AddRange(new[]{0,1});
g.Resolve(hit,miss);Test(p.power==20&&p.Quest==1&&p.step==0);
Test(g.history.Last().player.powerBefore==10&&g.history.Last().player.powerAfter==20);
Test(g.history.Last().player.questPower==10);
CheckQuestRecord(g.history.Last().player,0,0,1,0,true,true);
p.hp=g.bot.hp=1;p.shield=0;g.Resolve(hit,new Move{colour=0});Test(g.Over&&p.hp==g.bot.hp);

// A loss shield is awarded after damage and cannot absorb that same hit.
var clash=Duel();
clash.player.Gain(6);
clash.Resolve(Prepare(clash.player,"Stoneskin"),Prepare(clash.bot,"Fireball"));
Test(clash.player.hp==71&&clash.player.absorbed==6&&clash.player.shield==2);
Test(clash.events.Any(e=>e.Contains("You lost 9 HP")));
var first=clash.history.Single();
Test(first.turn==1&&first.result==-1&&first.events.SequenceEqual(clash.events));
Test(first.player.hpBefore==80&&first.player.hpAfter==71&&first.player.lost==9);
Test(first.player.shieldBefore==6&&first.player.blocked==6&&first.player.shieldAfter==2);
Test(first.player.questShield==0);
Test(first.player.learned.name=="Stoneskin"&&first.player.into==1&&first.player.cast.name=="Stoneskin");
Test(first.bot.cast.name=="Fireball"&&first.bot.value==5&&first.bot.attack==15);
clash.Resolve(Prepare(clash.player,"Ember Bite"),Prepare(clash.bot,"Ember Bite"));
Test(clash.result==0&&clash.player.hp==69&&clash.player.shield==0&&clash.bot.hp==76);
Test(clash.history.Count==2&&clash.history[0].events.Any(e=>e.Contains("You lost 9 HP")));
var tied=clash.history[1];
Test(tied.turn==2&&tied.result==0&&tied.player.blocked==2&&tied.player.lost==2&&tied.bot.lost==4);
Test(tied.events.SequenceEqual(clash.events));

// Healing is separate from incoming damage, even if the heal hits the HP cap.
var healing=Duel();
healing.player.Gain(8);
var rain=Prepare(healing.player,"Soothing Rain");
healing.Resolve(rain,miss);
var healed=healing.history.Single();
Test(healed.player.lost==2&&healed.player.healed==2&&healed.player.blocked==8);
Test(healed.player.hpAfter==80&&healed.bot.cast==null&&healed.bot.attack==10);
Test(healed.events.Contains("You healed 2 HP")&&!healed.events.Any(e=>e.Contains("healed 3")));
var cross=Prepare(healing.player,"Fireball");
cross.colour=2;cross.cast=rain.cast;
healing.Resolve(cross,miss);
var second=healing.history.Last().player;
Test(second.learned.name=="Fireball"&&second.into==0&&second.cast.name=="Soothing Rain"&&second.colour==2);
Test(second.lost==10&&second.healed==3&&second.hpAfter==73);
Test(healing.events.Contains("You healed 3 HP"));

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
Test(clash.history[0].player.value==4&&clash.history[2].player.value==0);
Test(clash.history[2].player.attack==10&&clash.history[2].bot.lost==12);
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
Test(clash.events.Count==1&&!clash.events.Any(e=>e.Contains("Aura")));
clash.Resolve(Prepare(clash.player,"Stoneskin"),blue);
var fire=Prepare(clash.player,"Fireball");
int initial=clash.bot.hp;
clash.Resolve(fire,miss);
Test(clash.bot.hp==initial-15);
Test(!clash.events.Any(e=>e.Contains("Aura")));
kindling.prepare=null;fire.prepare=null;
clash.Resolve(kindling,hit);
clash.Resolve(fire,miss);
Test(clash.bot.hp==initial-32);
Test(clash.history.Last().player.attack==17);
Test(clash.events.Count(e=>e.Contains("Aura added 2 attack"))==1);

// Conditional bonuses, capped shield, absent targets and empty decks should
// describe only changes that actually took place.
var log=Duel();
var lastStand=Prepare(log.player,"Last Stand");
log.Resolve(lastStand,blue);
Test(log.events.Count==1);
lastStand.prepare=null;
log.player.hp=10;
log.Resolve(lastStand,blue);
Test(log.events.Contains("Last Stand gained 20 potency"));
log.player.Gain(19);
log.Resolve(Prepare(log.player,"Flame Ward"),miss);
Test(log.events.Contains("You gained 1 shield"));
log=Duel();
log.Resolve(Prepare(log.player,"Frostbind"),hit);
Test(log.events.Count==1);
log.Resolve(Prepare(log.player,"Silence Rune"),hit);
Test(log.events.Count==1);
log.player.deck.Clear();
log.Resolve(Prepare(log.player,"Tidecaller"),hit);
Test(log.events.Count==1);
log.Resolve(Prepare(log.player,"Ember Bite"),miss);
Test(log.events.Count==2&&log.events.Last().Contains("bonus"));
log=Duel();
var scout=Prepare(log.player,"Scout's Omen");
log.Resolve(scout,blue);
Test(log.events.Count(e=>e.Contains("buried"))==1);
scout.prepare=null;
log.Resolve(scout,blue);
Test(!log.events.Any(e=>e.Contains("buried")));
Console.WriteLine("Turn history preserves attacks, learning, growth, shields, healing, effects and events.");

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
  var entry=m.history.Last();
  Test(entry.turn==m.history.Count&&entry.result==m.result);
  Test(entry.player.hpAfter==m.player.hp&&entry.bot.hpAfter==m.bot.hp);
  Test(entry.player.hpBefore-entry.player.lost+entry.player.healed==entry.player.hpAfter);
  Test(entry.bot.hpBefore-entry.bot.lost+entry.bot.healed==entry.bot.hpAfter);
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
new TestScreen().CheckBookmarks();
new TestScreen().CheckSleeves();

class TestScreen:GameScreen {
 const int TomeY=530+PlayerDrop, HandY=710+PlayerDrop, CastY=790+PlayerDrop;
 float clock;
 float bookFocus;
 readonly System.Collections.Generic.List<(bool own,float cx)> litSockets=new();
 protected override void TomeSocket(bool own,float cx,float cy,float w,float h,bool selected){
  if(selected)litSockets.Add((own,cx));
 }
 void RequireAttackSocket(int colour){
  if(litSockets.Count!=1||litSockets[0]!=(true,80+120*colour))
   throw new Exception($"Expected only attack tome {colour} lit, saw {string.Join(", ",litSockets)}");
 }
 protected override void BookFocus(float amount){
  if(!float.IsFinite(amount)||amount<0)throw new Exception("Invalid tome focus");
  bookFocus=amount;
 }
 readonly System.Collections.Generic.List<(float cx,float y,string text)> labels=new();
 readonly System.Collections.Generic.List<(float x,float y,float w,float h)> pages=new();
 readonly System.Collections.Generic.List<(string art,int colour,int mask)> ribbons=new();
 readonly System.Collections.Generic.List<(string art,int element,float strength)> infusions=new();
 readonly System.Collections.Generic.List<(int page,float x,float y,float w,float h,string tone,int value)> badges=new();
 readonly System.Collections.Generic.List<(int x,int count,float alpha)> counters=new();
 readonly System.Collections.Generic.List<(int effect,string[] lines)> pageRules=new();
 readonly System.Collections.Generic.List<string> cardTitles=new();
 readonly System.Collections.Generic.List<Card> printedCards=new();
 readonly System.Collections.Generic.List<(string front,string back,float progress,int direction)> turns=new();
 protected override void TurningPage(Card front,int frontColour,Card back,int backColour,
    float spineX,float y,float width,float h,float progress,int direction){
  if(!float.IsFinite(progress)||progress<0||progress>1||Math.Abs(direction)!=1||
     !float.IsFinite(spineX+y+width+h)||width<=0||h<=0||
     front!=null&&!front.CanLearn(frontColour)||back!=null&&!back.CanLearn(backColour))
   throw new Exception("Invalid page turn geometry or spell profile");
  turns.Add((front?.name,back?.name,progress,direction));
 }
 readonly System.Collections.Generic.List<(int slot,float cx,float cy,float width,float reveal,float facing,float extension,bool abandoning,int quest,int step,float strike)> scrolls=new();
 readonly System.Collections.Generic.List<bool> questCues=new();
 readonly System.Collections.Generic.List<(int slot,int quest,int step,float progress)> burns=new();
 protected override void BurnScroll(int slot,float cx,float cy,float width,int quest,int step,float progress){
  if(slot is <0 or >1||!float.IsFinite(cx+cy+width+progress)||width<=0||progress<0||progress>1)
   throw new Exception("Invalid burning quest pose");
  burns.Add((slot,quest,step,progress));
 }
 protected override void QuestCue(bool complete)=>questCues.Add(complete);
 readonly System.Collections.Generic.List<(bool rival,bool complete)> celebrations=new();
 protected override void Ascension(float age,bool complete)=>celebrations.Add((false,complete));
 protected override void RivalAscension(float age,bool complete)=>celebrations.Add((true,complete));
 readonly System.Collections.Generic.List<(float x,float y,float size,float angle,float tilt,bool rival,int printed)> leaves=new();
 readonly System.Collections.Generic.List<(int colour,bool rival)> magic=new();
 float castStrength;
 protected override void CastMagic(int school,float cx,float cy,float width,float height,float strength,float age){
  if(!ReadyToCast||school!=TestMove.colour||school is <0 or >2||castStrength>0||
     !float.IsFinite(cx+cy+width+height+strength+age)||strength<=0||strength>1||age<0||
     width<=0||height<=0||Math.Abs(cx-200)>width/2||Math.Abs(cy-CastY)>height/2)
   throw new Exception("Invalid or duplicate elemental Cast preview");
  castStrength=strength;
 }
 protected override void OpeningMagic(int colour,float x,float y,float size,float progress,float spread,float angle){
  if(size<=0||!float.IsFinite(size)||!float.IsFinite(x)||!float.IsFinite(y))
   throw new Exception("Invalid tome opening effect");
  magic.Add((colour,rivalBook));
 }
 protected override void TomeLeaf(float x,float y,float size,float angle,float tilt){
  if(!float.IsFinite(x)||!float.IsFinite(y)||!float.IsFinite(angle)||
     !float.IsFinite(size)||size<=0||!float.IsFinite(tilt)||Math.Abs(tilt)>1)
   throw new Exception("Invalid tome leaf geometry");
  leaves.Add((x,y,size,angle,tilt,rivalBook,infusions.Count));
 }
 readonly System.Collections.Generic.List<(bool hero,int colour,float charge,float hurt)> wizards=new();
 readonly System.Collections.Generic.List<(float x,float y,float endX,float endY,int colour,float intensity)> beams=new();
 protected override void Wizard(bool hero,float x,float y,float w,float h,float charge,float release,float hurt,
   int colour,out float tipX,out float tipY){
  wizards.Add((hero,colour,charge,hurt));
  tipX=x+(hero?115:31);
  tipY=y+(hero?29:96);
 }
 protected override void Beam(float x1,float y1,float x2,float y2,int colour,float intensity){
  if(intensity>0)beams.Add((x1,y1,x2,y2,colour,intensity));
 }
 readonly System.Collections.Generic.List<(int c,float cx,float cy,float w,float h,int count,bool rival)> engravings=new();
 protected override void EngravedTome(int colour,float cx,float cy,float w,float h,float tilt,int count){
  engravings.Add((colour,cx,cy,w,h,count,rivalBook));
  base.EngravedTome(colour,cx,cy,w,h,tilt,count);
 }
 protected override void ScrollPaper(int slot,float cx,float cy,float width,float reveal,float facing,
                                     int quest,int step,bool abandoning,float extension,float strike=0){
  if(slot<0||slot>(TestScreenName=="open"?4:1)||!float.IsFinite(facing)||!float.IsFinite(reveal)||reveal< -1||reveal>1||
     !float.IsFinite(strike)||strike<0||strike>1||
     !float.IsFinite(extension)||extension<0||extension>1)
   throw new Exception("Invalid scroll pose");
  if(slot>=2){
   if(TestMatch.player.quests[slot-2]!=quest||step!=0)
    throw new Exception("Opening scroll shows the wrong quest");
  }else if(TestQuest(slot)!=(quest,step)){
   var last=TestHistory.LastOrDefault();
   var prior=slot==0?last?.player:last?.bot;
   if(prior==null||!prior.Awarded||prior.questBefore!=quest||step<prior.stepBefore||
      step>=QuestBook.Get(quest).tasks.Count)
    throw new Exception("Parchment ink uses the wrong objective");
  }
  scrolls.Add((slot,cx,cy,width,reveal,facing,extension,abandoning,quest,step,strike));
  base.ScrollPaper(slot,cx,cy,width,reveal,facing,quest,step,abandoning,extension,strike);
 }
 readonly System.Collections.Generic.List<(string asset,float w,bool rival,float cx,float cy)> pictures=new();
 readonly System.Collections.Generic.List<PageFinish> stacks=new();
 bool clippingLibrary;
 protected override void LibraryClip(bool active,float y,float h){
  if(clippingLibrary==active||y<90||h<370||y+h>550)
   throw new Exception("Invalid card collection viewport");
  clippingLibrary=active;
 }
 protected override void PageStack(PageFinish finish,float x,float y,float w,float h)=>stacks.Add(finish);
 static readonly JsonSerializerOptions Json=new(){IncludeFields=true};
 string saved;
 protected override void Save(Library data){saved=JsonSerializer.Serialize(data,Json);}
 void Reload(){lib=JsonSerializer.Deserialize<Library>(saved,Json);}
 protected override void Rename(string value,Action<string> apply)=>apply("Moonlight");
 protected override void Sound(int note){}
 float timerWidth;
 protected override void Box(float x,float y,float w,float h,string c,float radius){
  if(y==753+PlayerDrop&&h==5&&c=="D5902D")timerWidth=w;
  if(c=="95100919"||((TestScreenName is "field" or "book")&&w>=400&&h>=CanvasHeight))
   throw new Exception("Full-screen tint obscured the tome backdrop");
 }
 int rivalBacks,drawBacks;
 float rivalBackWidth;
 protected override void SpellPage(string art,int colour,int mask,float x,float y,float w,float h){
  if(art==null){
   if(y>400&&TestScreenName is "open" or "field"){
    drawBacks++;
    return;
   }
   if(y>=100||mask!=0||colour<0||colour>2)throw new Exception("Opponent card back disclosed a spell profile");
   rivalBackWidth=w;
   rivalBacks++;
   return;
  }
  if(colour<0||colour>2||mask<0||mask>7||string.IsNullOrEmpty(art))throw new Exception("Invalid blank page");
  if(TestScreenName=="field"){
   if(w>102)throw new Exception("Missing printed details on enlarged page");
   pages.Add((x,y,w,h));
  }
 }
 protected override void PrintedPage(Card card,int effect,string[] rules,float x,float y,float w,float h){
  if(string.IsNullOrWhiteSpace(card.name)||string.IsNullOrEmpty(card.art))throw new Exception("Invalid spell page");
  if(rules.Length!=3||rules.Any(string.IsNullOrWhiteSpace)||effect!=-2&&!rules.SequenceEqual(TestRuleLines(effect)))
   throw new Exception($"Wrong printed rules for {card.name}, effect {effect}");
  if(effect==-2){
   var side=x<200?DisplayedRecord.player:DisplayedRecord.bot;
   if(side.cast!=null||card.name!="No spell"||card.potency!=side.attack||
      card.art!=Card.Colours[side.colour].ToLowerInvariant()+"-orb"||card.BookmarkMask!=(1<<side.colour))
    throw new Exception("No-spell page had the wrong element, art or attack total");
  }
  int index=pageRules.Count;
  ForBadges(card,(bx,by,bw,bh,tone,value)=>{
   if(!(bx>=0&&by>=0&&bw>0&&bh>0&&bx+bw<=1&&by+bh<=.5f))
    throw new Exception("Potency outside the top half of "+card.name);
   if(badges.Any(b=>b.page==index&&bx<b.x+b.w&&bx+bw>b.x&&by<b.y+b.h&&by+bh>b.y))
    throw new Exception("Overlapping badges on "+card.name);
   badges.Add((index,bx,by,bw,bh,tone,value));
  });
  cardTitles.Add(card.name);
  printedCards.Add(card);
  pageRules.Add((effect,rules));
  ribbons.Add((card.art,card.FirstColour,card.BookmarkMask));
  infusions.Add((card.art,infusion,infusionStrength));
  pages.Add((x,y,w,h));
 }
 protected override void Picture(string asset,float x,float y,float w,float h){
  pictures.Add((asset,w,rivalBook,x+w*.5f,y+h*.5f));
 }
 protected override void Text(float x,float y,float w,float h,string s,int size,string colour,bool title){
  labels.Add((x+w*.5f,y,s));
 }
 protected override void PileNumber(int x,int y,int count,float alpha){
  counters.Add((x,count,alpha));
  base.PileNumber(x,y,count,alpha);
 }
 void Press(float x,float y,float elapsed=2){
  rivalBacks=drawBacks=0;
  celebrations.Clear();
  burns.Clear();
  printedCards.Clear();
  timerWidth=0;
  castStrength=0;
  bookFocus=0;
  litSockets.Clear();
  badges.Clear();ribbons.Clear();infusions.Clear();
  leaves.Clear();magic.Clear();turns.Clear();
  wizards.Clear();beams.Clear();stacks.Clear();
  labels.Clear();pages.Clear();counters.Clear();pageRules.Clear();pictures.Clear();cardTitles.Clear();scrolls.Clear();engravings.Clear();
  Frame(x,y,clock+=elapsed);
  if(clippingLibrary)throw new Exception("The collection clip leaked into the next frame");
  if(rivalBook)throw new Exception("Rival tome rendering leaked beyond the frame");
 }
 // Headless tests start at the Unity adapter boundary, after scaling and
 // subtracting the active screen's inset. Real pointer coordinates are fractional.
 void Point(float x,float y,float elapsed,bool click=false){
  mouseX=x; mouseY=y;
  Press(click?x:-1,click?y:-1,elapsed);
 }
 void CheckHover(){
  bool HandCount()=>labels.Any(l=>l.y<15&&l.cx>200&&l.text==RivalHandCount.ToString());
  Point(-1,-1,.2f);
  float normal=rivalBackWidth;
  if(HandCount())throw new Exception("Rival hand count shown at rest");
  for(int i=0;i<4;i++)Point(200,8,.05f);
  if(!HandCount()||rivalBackWidth<=normal||rivalBacks!=RivalHandCount)
   throw new Exception("Hover did not enlarge and count the hidden opponent hand");
  for(int i=0;i<4;i++)Point(-1,-1,.05f);
  if(HandCount()||rivalBackWidth!=normal)throw new Exception("Opponent hand stayed enlarged after hover");
  Point(200,8,.04f,true);
  Point(-1,-1,.3f);
  if(!HandCount()||TestScreenName!="field")throw new Exception("Tapping the hidden hand did not hold its count");
  Point(-1,-1,1.5f);
  for(int i=0;i<4;i++)Point(-1,-1,.05f);
  if(HandCount()||rivalBackWidth!=normal)throw new Exception("Opponent hand count did not expire");
  bool Lifted()=>pages.Any(p=>p.w>110);
  bool TomePopup()=>pictures.Any(p=>p.asset.StartsWith("open"));
  foreach(var side in new[]{
   (bookX:320.25f,bookY:TomeY+.75f,deckX:359.38f,deckY:463.12f+PlayerDrop,deckLeft:336,cardX:308.25f),
   (bookX:111.4f,bookY:61.5f,deckX:40.87f,deckY:44.13f,deckLeft:18,cardX:75.75f)
  }){
   Point(side.cardX,HandY+.6f,.01f);
   Point(side.cardX,HandY+.6f,.09f);
   float growing=pages.Max(p=>p.w);
   if(growing<=98||growing>=132)throw new Exception("Expected a progressive hand lift");
   Point(side.cardX,HandY+.6f,.12f);
   var raised=pages.Single(p=>p.w>110);
   if(raised.y<TomeY+64)throw new Exception("Lifted card obscures a tome title slip");
   if(pages.Count!=4||raised.w!=132||raised.h!=166||raised.y>=pages.Where(p=>p.w<=110).Min(p=>p.y)||
      side.cardX<raised.x||side.cardX>raised.x+raised.w)
    throw new Exception("Hover should lift one card in place");
   Point(side.bookX,side.bookY,.01f);
   Point(side.bookX,side.bookY,.035f);
   bool mine=side.bookY>100;
   var covers=engravings.Where(p=>p.c==(mine?2:0)).Select(p=>p.w).OrderBy(w=>w).ToArray();
   if(covers.Length!=2||(mine?covers[1]<=95:covers[0]<=56))
    throw new Exception("Tome did not start lifting immediately");
   Point(side.bookX,side.bookY,.16f);
   if(!pictures.Any(p=>p.asset==(mine?"leafR2":"leafR0")))
    throw new Exception("Tome did not unfold after lifting");
   Point(side.bookX,side.bookY,.20f);
   if(!TomePopup()||Lifted())throw new Exception("Tome hover did not replace hand lift");
   Point(side.deckX,side.deckY,.01f,true);
   Point(side.deckX,side.deckY,.3f);
   if(TomePopup()||Lifted()||counters.Single().x!=side.deckLeft)
    throw new Exception("Tome popup obscured the deck tap");
   Point(side.cardX,HandY+.6f,.01f);
   Point(side.cardX,HandY+.6f,.3f);
   if(!Lifted()||counters.Single().x!=side.deckLeft)
    throw new Exception("Deck counter prevented hand inspection");
   Point(side.deckX,side.deckY,.01f,true);
   Point(side.deckX,side.deckY,1.7f);
   if(Lifted()||counters.Single().alpha!=1)
    throw new Exception("Deck tap during card inspection did not restart visibility");
  }
  Point(-1,-1,3);
  if(counters.Count!=0||Lifted()||TomePopup())throw new Exception("Lingering field overlay");
  foreach(bool mine in new[]{true,false}){
   for(int c=0;c<3;c++){
    int x=mine?80+120*c:111+89*c,y=mine?TomeY:61;
    Point(x,y,.01f);
    void SampleLeaves(float elapsed,string phase){
     Point(x,y,elapsed);
     if(bookFocus<=0)throw new Exception($"Missing tome focus during {phase}");
     if(leaves.Any(l=>l.rival==mine))throw new Exception("Wrong side for green leaf effect");
     if(magic.Any(m=>m.colour!=c||m.rival==mine)||c==1&&magic.Count!=0)
      throw new Exception("Unexpected opening magic on "+Card.Colours[c]);
     if(c!=1){
      if(magic.Count==0)throw new Exception($"Missing {Card.Colours[c]} opening magic during {phase}");
      if(leaves.Count!=0)throw new Exception($"Unexpected leaves on {Card.Colours[c]} tome during {phase}");
      return;
     }
     var visible=leaves.Where(l=>l.x>0&&l.x<400&&l.y>0&&l.y<CanvasHeight&&l.size>1).ToList();
     if(visible.Select(l=>(l.x,l.y)).Distinct().Count()<2||
        visible.Select(l=>l.angle).Distinct().Count()<2)
      throw new Exception($"Missing distinct green leaves during {phase}");
    }
    SampleLeaves(.08f,"lift");
    if(!engravings.Any(t=>t.c==c&&t.rival!=mine&&t.w>(mine?95:56)))
     throw new Exception("Moving tome did not retain its owner's rendering");
    var liftPositions=leaves.Select(l=>(l.x,l.y)).ToArray();
    SampleLeaves(.26f,"unfold");
    foreach(var half in new[]{"leafL","leafR"})
     if(pictures.Single(p=>p.asset==half+c).rival==mine)
      throw new Exception("Unfolding pages lost their owner's rendering");
    SampleLeaves(.13f,"dispersal");
    if(c==1&&liftPositions.SequenceEqual(leaves.Select(l=>(l.x,l.y))))
     throw new Exception("Green leaves remained static throughout the opening");
    if(pictures.Single(p=>p.asset=="open"+c).rival==mine)throw new Exception("Wrong tome on hover");
    Point(x,y,.36f);
    if(bookFocus<=0)throw new Exception("Settled hover lost tome focus");
    if(leaves.Count!=0)throw new Exception("Leaves remained after the tome settled");
    Point(-1,-1,.01f);
    Point(-1,-1,.36f);
    if(TomePopup()||bookFocus!=0)throw new Exception("Tome focus did not clear after leaving");
    Point(x,y,.05f,true);
    Point(-1,-1,.12f);
    if(TestScreenName!="book"||bookFocus<=0)throw new Exception("Pinned tome opened without focus");
    Point(-1,-1,.35f);
    if(bookFocus<=0||!TomePopup())throw new Exception("Pinned tome lost focus after opening");
    Point(100,140,.01f,true);
    Point(-1,-1,.45f);
    if(TestScreenName!="field"||bookFocus!=0)throw new Exception("Tome focus remained after dismissal");
   }
  }
  Point(111,61,.05f,true);
  Point(111,61,.40f);
  if(!pictures.Any(p=>p.asset=="open0"&&p.rival))throw new Exception("Pip’s book should open on tap");
  Point(100,140,.01f,true);
  Point(-1,-1,.5f);
  if(TomePopup()||pages.Count!=4)throw new Exception("Outside tap should dismiss the open tome");
  Point(359,463+PlayerDrop,.01f,true);
  Point(41,44,.10f,true);
  Point(41,44,.10f);
  if(counters.Single().x!=18)throw new Exception("Only the most recently tapped deck should show its count");
  Point(-1,-1,3);
  Console.WriteLine("Fractional pointer, tome previews, green leaf motion, hand inspection and deck taps passed.");
 }
 void CheckField(){
  Press(-1,-1);
  CheckFan();
  if(!labels.Any(t=>t.text=="80 / 80"&&t.y==258+HeroDrop)||
     !labels.Any(t=>t.text=="80 / 80"&&t.y==112))
   throw new Exception("Health labels did not follow their wizards");
  if(counters.Count!=0)throw new Exception("Deck counter shown without tapping");
  if(pages.Count!=4||pageRules.Count!=4)throw new Exception("Expected four printed opening hand pages");
  var sorted=pages.OrderBy(p=>p.x).ToArray();
  for(int i=0;i<pages.Count;i++){
   if(i>0&&sorted[i].x>=sorted[i-1].x+sorted[i-1].w)throw new Exception("Expected overlapping hand");
   // The normalized line centres must remain below the title and above the torn edge.
   if(RuleStart<.65f||RuleStep*pages[i].h<8||RuleStart+2*RuleStep>.91f)
    throw new Exception("Insufficient room for three lines of rules in the opening hand");
  }
  foreach(var t in labels){
   bool inTomeRow=(t.y>=36&&t.y<86)||(t.y>=TomeY-44&&t.y<TomeY+44);
   if(Card.Colours.Contains(t.text)||(inTomeRow&&int.TryParse(t.text,out _)))
    throw new Exception("Unexpected permanent field label: "+t.text);
  }
  foreach(var pile in new[]{(x:359,y:463+PlayerDrop),(x:41,y:44)}){
   Press(pile.x,pile.y);
   Press(-1,-1,.1f);
   var shown=counters.Single();
   if(shown.x!=pile.x-23||shown.count!=9||shown.alpha!=1)throw new Exception("Wrong deck counter");
   Press(-1,-1,2f);
   if(Math.Abs(counters.Single().alpha-.5f)>.01f)throw new Exception("Deck counter did not fade");
   Press(-1,-1,.31f);
   if(counters.Count!=0)throw new Exception("Deck counter still visible after 2.4 seconds");
  }
  Console.WriteLine("Both timed deck counters, uncluttered tome rows and three-line spell faces passed.");
 }
 void CheckFan(){
  if(rivalBacks!=RivalHandCount||pages.Any(p=>p.y<500))
   throw new Exception("Opponent hand count or hidden faces incorrect");
  var expected=ExpectedFan();
  var printed=cardTitles.Zip(pages).ToArray();
  var loose=printed.Where(p=>p.Second.w==48&&p.Second.h==64).ToArray();
  if(loose.Length!=(TestMove.prepare==null?0:1))
   throw new Exception("Expected exactly one loose sheet per pending page");
  if(loose.Length==1){
   var (title,sheet)=loose[0];
   if(title!=TestMove.prepare.card.name||sheet.x+sheet.w/2!=80+120*TestMove.into+35||sheet.y+sheet.h/2!=TomeY-9)
    throw new Exception("Wrong loose page or placement on the pending tome");
  }
  var visible=printed.Where(p=>p.Second.w!=48||p.Second.h!=64).OrderBy(p=>p.Second.x).ToArray();
  if(visible.Length!=expected.Length||pages.Count!=printed.Length||cardTitles.Count!=printed.Length)
   throw new Exception($"Visible hand has {visible.Length} pages, expected {expected.Length}");
  float step=Math.Min(90,288f/Math.Max(1,expected.Length-1));
  for(int i=0;i<expected.Length;i++){
   var (name,face)=visible[i];
   if(name!=expected[i]||Math.Abs(face.x+face.w/2-200-(i-(expected.Length-1)*.5f)*step)>.6f)
    throw new Exception($"Expected {expected[i]} in reflowed slot {i}, got {name} at {face.x+face.w/2}");
  }
 }
 void CheckReturning(Spell spell,float elapsed){
  Point(-1,-1,elapsed);
  var printed=cardTitles.Zip(pages).ToArray();
  var moving=printed.Where((p,i)=>printedCards[i]==spell.card&&p.Second.w>48&&p.Second.w<98).ToArray();
  // A draw may supply an identical card after Gale. Count all copies,
  // including the moving sheet, and require just one to be in flight.
  if(moving.Length!=1||moving[0].First!=spell.card.name||printed.Length!=TestMatch.player.hand.Count||
     printed.Count(p=>p.First==spell.card.name)!=TestMatch.player.hand.Count(s=>s.card.name==spell.card.name))
   throw new Exception($"Expected one returning {spell.card.name} with no duplicate at its destination");
  var sheet=moving[0].Second;
  if(sheet.y+sheet.h/2<=TomeY-9||sheet.y+sheet.h/2>=HandY)
   throw new Exception("Returning page did not travel between the tome and hand");
 }
 void CancelLearn(){
  var spell=TestMove.prepare;
  Press(80+120*TestMove.into,TomeY+52,.05f);
  CheckReturning(spell,.16f);
  Point(-1,-1,.20f);
  if(TestPreparedIndex!=-1||TestScreenName!="field")throw new Exception("Slip tap did not cancel learning");
  CheckFan();
 }
 void CheckLargeHands(){
  foreach(int count in new[]{7,13}){
   DealTestHand(count);
   Point(-1,-1,3.1f); // This synthetic hand deals up to thirteen cards at once.
   var slots=pages.OrderBy(p=>p.x).ToArray();
   var names=cardTitles.ToArray();
   if(slots.Length!=count)throw new Exception("Not all hand cards rendered");
   // Sweep both ways, then tap each resting slot even when its card has lifted.
   foreach(int direction in new[]{1,-1}){
    for(int j=0;j<count;j++){
     int i=direction==1?j:count-j-1;
     var slot=slots[i];
     Point(slot.x+slot.w/2,HandY,.22f);
     if(cardTitles.Last()!=names[i]||pages.Last().w!=132||pages.Last().h!=166||pages.Last().y<TomeY+64)
      throw new Exception($"Could not browse {names[i]} in a {count}-card hand");
    }
    Point(-1,-1,.25f);
    for(int j=0;j<count;j++){
     int i=direction==1?j:count-j-1;
     var slot=slots[i];
     float x=slot.x+slot.w/2,y=direction==1?HandY:slot.y+slot.h*.9f;
     Point(x,y,.02f);
     Point(x,y,.25f);
     if(pages.Count!=count||pages.Last().w<=slot.w||pages.Count(p=>p.w>slot.w)!=1)
      throw new Exception($"Did not lift slot {i} of {count}");
     Point(x,y,.02f,true);
     if(TestPreparedIndex!=i)throw new Exception($"Low tap selected {TestPreparedIndex} instead of {i} of {count}");
     // Each tap removes one page. Its slip restores the original hand.
     Point(-1,-1,.25f);
     CheckFan();
     CancelLearn();
    }
   }
  }
  Console.WriteLine("All cards in 7- and 13-card hands lifted, selected and deselected in both directions.");
 }
 void CheckQuestControls(){
  foreach(int slot in new[]{0,1}){
   int x=slot==0?313:86,y=slot==0?372+PlayerDrop:174;
   Point(-1,-1,1);
   var idle=scrolls.Single(s=>s.slot==slot);
   if(Math.Abs(idle.cy-y)>.5f)throw new Exception("Quest scroll is not centred on its expected tap target");
   if(idle.extension!=0||idle.reveal!=0||Math.Sign(idle.facing)!=(slot==0?1:-1))
    throw new Exception("Resting quest should face its own wizard");
   Point(x,y,.01f);
   Point(x,y,.09f);
   var opening=scrolls.Single(s=>s.slot==slot);
   Point(x,y,.35f);
   var hover=scrolls.Single(s=>s.slot==slot);
   if(opening.reveal<=0||opening.reveal>=1||hover.reveal!=1||hover.extension!=0||
      idle.width!=opening.width||idle.width!=hover.width||idle.cx!=hover.cx||idle.cy-hover.cy!=4||
      Math.Abs(opening.facing)>=Math.Abs(idle.facing)||Math.Abs(hover.facing)>=Math.Abs(opening.facing))
    throw new Exception("Quest should unroll and turn toward the viewer without changing width");
   if(scrolls.Single(s=>s.slot!=slot).reveal!=0)throw new Exception("Hover moved the other quest");
   Point(-1,-1,.01f);
   Point(-1,-1,.40f);
   if(scrolls.Single(s=>s.slot==slot)!=idle)throw new Exception("Quest did not return to its resting pose");
  }
  // The scroll overlay must not expose menu actions or allow taps through
  // to a card. Reopening a quest should still have just one action.
  void OpenQuest(bool own){
   int slot=own?0:1;
   Press(own?313:86,own?372+PlayerDrop:174,.05f);
   var compact=scrolls.Single(s=>s.slot==slot);
   float expectedY=340+(TestQuest(slot).step-(QuestBook.MaxSteps-1)*.5f)*76;
   bool extending=false,moving=false;
   var previous=compact;
   for(int i=0;i<14;i++){
    Press(-1,-1,.05f);
    var roll=scrolls.Single(s=>s.slot==slot);
    if(i<5&&roll.extension!=0)
     throw new Exception("Additional quest rows appeared before the scroll arrived");
    if(i>=5&&(Math.Abs(roll.cy-expectedY)>.1f||Math.Abs(roll.cx-200)>.01f||Math.Abs(roll.width-300)>.01f))
     throw new Exception("The active objective moved while the other rows unrolled");
    if(roll.width<previous.width||Math.Abs(roll.cx-200)>Math.Abs(previous.cx-200)+.01f||
       roll.extension<previous.extension)
     throw new Exception("Quest reversed direction while opening");
    if(scrolls.Single(s=>s.slot!=slot).extension!=0)throw new Exception("Both quests extended");
    extending|=roll.extension>0&&roll.extension<1;
    moving|=roll.width>compact.width&&roll.width<300&&Math.Abs(roll.cx-200)>1&&
            Math.Abs(roll.cx-200)<Math.Abs(compact.cx-200);
    previous=roll;
   }
   if(TestScreenName!="quests")throw new Exception("Compact quest did not open");
   var expanded=scrolls.Single(s=>s.slot==slot);
   if(scrolls.Count!=2||!extending||!moving||expanded.extension!=1||expanded.reveal!=1||Math.Abs(expanded.facing)>.001f)
    throw new Exception("Quest did not enlarge and unroll facing the camera");
   // Adjacent objectives are 76 units apart at full width. Centre the full
   // sheet even as the active objective moves down from row one to row three.
   if(Math.Abs(expanded.cx-200)>.01f||Math.Abs(expanded.width-300)>.01f||Math.Abs(expanded.cy-expectedY)>.1f)
    throw new Exception($"Expected 300-wide quest centred on (200,340), current objective at {expectedY}, got {expanded}");
   if(labels.Any(l=>l.text.Contains("Concede",StringComparison.OrdinalIgnoreCase)))
    throw new Exception("Concede should only be in the menu");
   if(labels.Count(l=>l.text.StartsWith("Abandon"))!=(own?1:0))
    throw new Exception("Unexpected quest action count");
  }
  void ExpectField(bool pending){
   Press(-1,-1,.12f);
   if(scrolls.Count(s=>s.extension>0&&s.extension<1)!=1)
    throw new Exception("Expected one quest rolling back after dismissal");
   Press(-1,-1,.45f);
   if(TestScreenName!="field"||TestAbandon!=pending||TestPreparedIndex!=-1)
    throw new Exception("Quest overlay left the wrong pending move");
   if(scrolls.Any(s=>s.extension!=0||s.abandoning!=(pending&&s.slot==0)))
    throw new Exception("Wrong extension or abandon ink on compact scroll");
  }
  OpenQuest(false);
  Press(40,100);
  ExpectField(false);
  foreach(int step in new[]{0,1,2}){
   SetPlayerQuestStep(step);
   OpenQuest(true);
   Press(40,100);
   ExpectField(false);
  }
  SetPlayerQuestStep(0);
  OpenQuest(true);
  Press(200,598);
  Press(134,625);
  Press(-1,-1);
  if(TestScreenName!="quests"||!labels.Any(l=>l.text=="Abandon quest"))throw new Exception("Keep should cancel abandon");
  Press(40,100);
  ExpectField(false);
  Press(75,HandY);
  if(TestPreparedIndex!=0)throw new Exception("Failed to prepare before quest change");
  OpenQuest(true);
  Press(200,598);
  Press(263,625);
  ExpectField(true);
  Press(313,372+PlayerDrop);
  Press(200,598,.72f);
  ExpectField(false);
  Console.WriteLine("Compact quest inspection, dismissal and abandon controls passed.");
 }
 void CheckEngravings(bool empty=false){
  Point(-1,-1,.45f);
  CheckFan();
  if(engravings.Count!=6)throw new Exception("Expected one engraving on each closed tome");
  if(pictures.Count(p=>p.asset=="slip")!=engravings.Count(t=>ExpectedSlip(!t.rival,t.c).Length>0))
   throw new Exception("Expected title slips on learned or queued tomes");
  foreach(bool mine in new[]{true,false})for(int c=0;c<3;c++){
   int x=mine?80+120*c:111+89*c,y=mine?TomeY:61;
   var cover=engravings.Single(t=>t.cx==x&&t.cy==y&&t.c==c);
   if(cover.rival==mine)throw new Exception("Resting cover uses wrong side");
   if(cover.w!=(mine?95:56)||cover.h!=(mine?87:50))throw new Exception("Incorrect tome dimensions");
   if(cover.count!=Learned(mine,c)||empty&&Learned(mine,c)!=0)
    throw new Exception($"Engraving must count only learned spells on {(mine?"player":"Pip")} tome {c}");
   int topY=mine?TomeY+41:85;
   var text=labels.Where(t=>Math.Abs(t.cx-x)<(mine?52:40)&&t.y>=topY&&t.y<(mine?TomeY+64:103))
                  .OrderBy(t=>t.cx).Select(t=>t.text);
   if(!text.SequenceEqual(ExpectedSlip(mine,c)))
    throw new Exception($"Unexpected {(mine?"player":"Pip")} tome {c} title or modifier: {string.Join(", ",text)}");
  }
 }
 void CheckLog(Action inspect=null){
  bool Has(string label)=>labels.Any(l=>l.text==label);
  void CheckPage(int start){
   var records=TestHistory.Reverse().Skip(start).Take(3).ToList();
   int unassisted=records.Sum(r=>(r.player.cast==null?1:0)+(r.bot.cast==null?1:0));
   if(labels.Count(l=>l.text=="No spell")!=unassisted)
    throw new Exception("Battle log did not identify casts without a spell");
   var turns=labels.Where(l=>l.text.StartsWith("Turn ")).OrderBy(l=>l.y).Select(l=>l.text);
   var outcomes=labels.Where(l=>l.text is "Won" or "Lost" or "Tie").OrderBy(l=>l.y).Select(l=>l.text);
   if(TestScreenName!="journal"||!Has("Battle log")||
      !turns.SequenceEqual(records.Select(r=>"Turn "+r.turn))||
      !outcomes.SequenceEqual(records.Select(r=>r.result>0?"Won":r.result<0?"Lost":"Tie")))
    throw new Exception("Incorrect battle log order or outcomes at offset "+start);
  }
  void Read(int x,int y){
   Press(x,y,.1f);
   Press(-1,-1,.35f);
  }
  Press(-1,-1,.4f);
  if(!Has("Log")||!Has("You")||!Has("Pip"))throw new Exception("Missing spell recap");
  Press(200,710,.1f);
  Press(-1,-1,4);
  CheckPage(0);
  int offset=0;
  if(TestHistory.Count>3){
   Read(300,760);
   offset=3;
   CheckPage(offset);
  }
  var record=TestHistory[TestHistory.Count-1-offset];
  Read(200,188);
  if(TestScreenName!="journal"||!Has("Turn "+record.turn)||!Has(record.events[0]))
   throw new Exception("Battle log did not show the correct turn breakdown");
  inspect?.Invoke();
  Read(61,48);
  CheckPage(offset);
  if(offset>0){
   Read(100,760);
   CheckPage(0);
  }
  Press(61,48,.1f);
  Press(-1,-1,2.35f);
  if(TestScreenName!="result"||!Has("Log")||!Has("You")||!Has("Pip"))
   throw new Exception("Recap timer did not restart on leaving the battle log");
 }
 void CheckRecapTiming(){
  foreach(bool skip in new[]{false,true}){
   SetUpCastChoice();
   Press(80,TomeY);
   Press(200,610,.45f);
   Press(200,CastY);
   Press(-1,-1,2.25f);
   Press(11,180,.25f);
   if(TestScreenName!="result")throw new Exception("Recap did not ignore an immediate tap");
   if(skip)Press(11,180,.1f);
   else{
    Press(-1,-1,2.1f);
    if(TestScreenName!="result")throw new Exception("Recap ended before 2.4s");
    Press(-1,-1,.1f);
   }
   if(TestScreenName!="field"||TestTurn!=2||ReadyToCast||TestMove.prepare!=null)
    throw new Exception("Recap failed to return to a fresh field");
  }
  Console.WriteLine("Recap tap guard, skip, and timed advance passed.");
 }
 void CheckPendingRewards(){
  foreach(string exit in new[]{"timer","skip recap","skip clash"}){
   SetUpCastChoice();
   GiveFirstBlood(false,false);
   SetUpRewardHit(false);
   var hero=TestMatch.player;
   var rival=TestMatch.bot;
   int mine=hero.deck.Count,theirs=rival.deck.Count;
   questCues.Clear();
   Press(80,TomeY);
   Press(200,610,.45f);
   Press(200,CastY);
   var record=TestHistory.Single();
   void Inspect(bool paid){
    int draws=paid?1:0;
    if(TestMatch.AwaitingRewards==paid||TestTurn!=1+draws||hero.deck.Count!=mine-draws||
       rival.deck.Count!=theirs-draws||TestHistory.Single()!=record||record.turn!=1)
     throw new Exception($"Turn, draw or record changed at the wrong time during {exit} / {TestScreenName}");
    // Stoneskin grants two shield immediately. Trial by Fire adds five only on exit.
    if((hero.Quest,hero.step,hero.power)!=(0,draws,paid?12:10)||
       (rival.Quest,rival.step,rival.power,rival.shield)!=(paid?(-1,0,15,7):(1,2,10,2)))
     throw new Exception($"Quest state out of sync during {exit} / {TestScreenName}");
    var a=record.player;var b=record.bot;
    if(a.Awarded!=paid||b.Completed!=paid||a.powerAfter!=hero.power||b.powerAfter!=rival.power||
       b.shieldAfter!=rival.shield||a.stepAfter!=hero.step||b.questAfter!=rival.Quest||
       (a.questPower,b.questPower,b.questShield)!=(paid?(2,5,5):(0,0,0))||
       record.events.Count(e=>e.Contains("Win a clash")||e.Contains("Reach 10 HP"))!=2*draws||
       !record.events.SequenceEqual(TestMatch.events)||(!paid&&questCues.Count!=0))
     throw new Exception($"Quest history or cue out of sync during {exit} / {TestScreenName}");
   }
   Inspect(false);
   Press(-1,-1,1.85f);
   Inspect(false);
   if(exit!="skip clash"){
    Press(-1,-1,.4f);
    if(TestScreenName!="result")throw new Exception("Expected nonlethal recap");
    Inspect(false);
    CheckLog(()=>Inspect(false));
    Inspect(false);
   }
   if(exit=="timer")Press(-1,-1,.1f);
   else Press(200,CastY,.01f);
   if(TestScreenName!="field")throw new Exception("Expected return to field after "+exit);
   Inspect(true);
   Press(-1,-1,.55f);
   if(celebrations.Count!=2||!celebrations.Contains((false,false))||!celebrations.Contains((true,true))||
      scrolls.Count(s=>s.strike>=.99f)!=2||labels.Count(l=>l.text=="Quest complete")!=1)
    throw new Exception("Both simultaneous rewards need feedback, with completion only on Pip's side");
   Press(-1,-1,3);
   Inspect(true);
   if(!questCues.SequenceEqual(new[]{true})||celebrations.Count!=0)
    throw new Exception("Simultaneous rewards must play one completion cue and settle");
  }
  Console.WriteLine("Quest stats, log and next draw wait for Skip or recap timeout and settle once.");
 }
 bool HasChange(string icon,string amount)=>labels.Any(l=>l.text==amount&&
  pictures.Any(pic=>pic.asset==icon&&l.cx>pic.cx&&l.cx-pic.cx<48&&Math.Abs(pic.cy-l.y-14)<16));
 void RequireChange(string icon,string amount){
  if(!HasChange(icon,amount))
   throw new Exception($"Missing {icon} {amount} during {TestScreenName}: {string.Join(", ",labels.Select(l=>l.text))}");
 }
 int MeterReading(bool mine,bool shield=false){
  // Read only the figure on the permanent leather tray, not the floating gain.
  float x=(mine?24:209)+(shield?115.5f:71.5f),y=mine?278+HeroDrop:132;
  if(Finished&&TestScreenName=="result")y-=8;
  return int.Parse(labels.Single(l=>Math.Abs(l.cx-x)<1&&Math.Abs(l.y-y)<1).text);
 }
 void CheckStatChanges(){
  foreach(bool healing in new[]{false,true}){
   SetUpCastChoice();
   SetUpRewardHit(healing);
   Press(healing?200:80,TomeY);
   Press(200,610,.45f);
   Press(200,CastY);
   Press(-1,-1,2.13f);
   void CheckHit(){
    RequireChange("shield1",healing?"-8":"-3");
    RequireChange("heart1",healing?"-2":"-7");
    RequireChange(healing?"heart1":"shield1","+2");
    if(labels.Any(l=>l.text=="+5"))throw new Exception("Quest reward included in combat readout");
   }
   CheckHit();
   if(MeterReading(false,true)!=(healing?8:3))throw new Exception("Shield counter changed during impact");
   Press(-1,-1,.12f);
   Press(-1,-1,.04f);
   CheckHit();
   Press(200,CastY,.02f);
   Press(-1,-1,.35f);
   if(TestScreenName!="field"||MeterReading(false,true)!=(healing?8:3)||MeterReading(false)!=10)
    throw new Exception("Field counters did not hold their pre-clash values during the announcement");
   RequireChange("shield1",healing?"-8":"-3");
   if(!healing){
    RequireChange("bolt0","+5");
    RequireChange("shield1","+7"); // Both Stoneskin and the Trial reward.
   }
   Press(-1,-1,.50f);
   int shieldMid=MeterReading(false,true);
   if(healing?shieldMid<=0||shieldMid>=8:shieldMid!=0)
    throw new Exception("Shield should count down and reach zero before any refill");
   if(!healing&&MeterReading(false) is <11 or >14)throw new Exception("Rival power skipped the count-up");
   Press(-1,-1,.27f);
   if(!healing&&MeterReading(false,true) is <1 or >6)
    throw new Exception("Shield refill skipped its count-up");
   Press(-1,-1,.58f);
   if(MeterReading(false,true)!=(healing?0:7)||MeterReading(false)!=(healing?10:15))
    throw new Exception("Rival meters did not settle at the actual post-clash values");
   Press(-1,-1,.80f);
   if(HasChange("shield1",healing?"-8":"-3")||HasChange("shield1","+7")||HasChange("bolt0","+5"))
    throw new Exception("A signed change remained visible after the meters settled");
  }
  Console.WriteLine("Shield consumption, healing, spell and quest gains have distinct signed readouts.");
 }
 void CheckQuestRewards(){
  // Start at .85s, when the crossed-out final objective has rolled shut.
  void CheckBurn(int slot){
   var closed=burns.Single();
   if(closed.slot!=slot||closed.quest!=0||closed.step!=2||closed.progress!=0)
    throw new Exception("Completed quest must roll shut before burning");
   Press(-1,-1,.28f);
   var first=burns.Single();
   Press(-1,-1,.30f);
   var last=burns.Single();
   if(first.slot!=slot||first.quest!=0||first.step!=2||first.progress<=0||
      last.slot!=slot||last.quest!=0||last.progress<=first.progress||last.progress>=1)
    throw new Exception("Wrong scroll or stalled burn after the last task");
   Press(-1,-1,.34f);
   var rolled=scrolls.Single(s=>s.slot==slot);
   if(burns.Count!=0||rolled.quest!=1||rolled.step!=0||rolled.reveal>=0)
    throw new Exception("The replacement quest should arrive rolled up");
   Press(-1,-1,.50f);
   var opened=scrolls.Single(s=>s.slot==slot);
   if(opened.quest!=1||opened.reveal<.9f||opened.strike!=0)
    throw new Exception("The new quest did not unroll");
   Press(-1,-1,.45f);
   var settled=scrolls.Single(s=>s.slot==slot);
   if(settled.quest!=1||settled.reveal!=0||settled.step!=0||burns.Count!=0)
    throw new Exception("Replacement scroll did not settle into the board");
  }
  void Earn(bool complete,bool final,bool rival=false){
   SetUpCastChoice();
   GiveFirstBlood(rival,complete);
   if(rival)SetEnemyPower(0); // Red wins the final First Blood objective.
   if(final)SetLethalHealth();
   questCues.Clear();
   Press(rival?200:80,TomeY);
   Press(200,610,.45f);
   Press(200,CastY);
   Press(-1,-1,.15f);
   if(questCues.Count!=0)throw new Exception("Quest cue spoiled the clash");
   if(final&&(!TestMatch.AwaitingRewards||TestMatch.player.power!=10||TestHistory.Single().player.Awarded))
    throw new Exception("Lethal hit paid out before the final result");
   Press(200,CastY,.1f);
   Press(-1,-1,.05f);
   if(TestScreenName!=(final?"result":"field"))throw new Exception("Quest animation interrupted Skip");
  }
  Earn(false,false);
  Press(-1,-1,.50f);
  RequireChange("bolt0","+2");
  var crossed=scrolls.Single(s=>s.slot==0);
  if(crossed.quest!=0||crossed.step!=0||crossed.strike<.99f)
   throw new Exception("Quest did not cross out the awarded objective");
  Press(-1,-1,.29f);
  if(scrolls.Single(s=>s.slot==0).reveal>-.99f)
   throw new Exception("Reward scroll did not roll shut before changing objectives");
  Press(-1,-1,.40f);
  if(burns.Count!=0)throw new Exception("Intermediate task destroyed the quest scroll");
  Press(-1,-1,1.2f);
  if(HasChange("bolt0","+2"))throw new Exception("Quest readout failed to fade");
  var next=scrolls.Single(s=>s.slot==0);
  if(next.step!=1||next.strike!=0||!questCues.SequenceEqual(new[]{false}))
   throw new Exception("Expected one task cue and a fresh second objective");
  foreach(bool complete in new[]{false,true})
  foreach(bool final in new[]{false,true}){
   Earn(complete,final,true);
   Press(-1,-1,.50f);
   var rival=TestHistory.Single().bot;
   if(!rival.Awarded||rival.Completed!=complete||!celebrations.SequenceEqual(new[]{(true,complete)})||
      scrolls.Single(s=>s.slot==1).strike<.99f||labels.Count(l=>l.text=="Quest complete")!=(complete?1:0))
    throw new Exception("Pip's task needs its own effect, strike and completion label");
   if(complete&&!final){
    Press(-1,-1,.30f);
    CheckBurn(1);
   }else Press(-1,-1,2);
   if(!questCues.SequenceEqual(new[]{complete})||celebrations.Count!=0)
    throw new Exception("Pip's task should play one cue and settle");
  }
  foreach(bool final in new[]{false,true}){
   Earn(true,final);
   Press(-1,-1,.30f); // Earn has already shown the first 50 ms.
   RequireChange("bolt0","+5");
   if(final){
    void CheckLethal(){
     if(TestMatch.AwaitingRewards||TestTurn!=1||TestMatch.player.power!=15||
        !TestHistory.Single().player.Completed||TestHistory.Single().player.questPower!=5)
      throw new Exception("Final result must settle the quest once without starting another turn");
    }
    CheckLethal();
    CheckLog(CheckLethal);
    CheckLethal();
   }
   else{
    if(MeterReading(true)!=10)throw new Exception("Power rose before the reward announcement");
    Press(-1,-1,.50f);
    if(MeterReading(true) is <11 or >14)throw new Exception("Power did not animate through intermediate values");
    CheckBurn(0);
    if(MeterReading(true)!=15)throw new Exception("Power did not settle at 15");
    if(HasChange("bolt0","+5")||MeterReading(true)!=15)
     throw new Exception("The power reward should fade, leaving the updated meter");
   }
   if(!questCues.SequenceEqual(new[]{true}))throw new Exception("Expected one quest completion cue");
  }
  Console.WriteLine("Quest strike, roll-up, both players' reward effects and shared cues passed.");
 }
 void CheckSkip(){
  void StartAttack(bool final,int opponent=1){
   SetUpCastChoice();
   SetEnemyPower(opponent);
   if(final)SetLethalHealth();
   Press(80,TomeY);
   Press(200,610,.45f);
   Press(200,CastY);
   if(TestScreenName!="clash"||TestHistory.Count!=1)throw new Exception("Cast was not committed once");
  }
  void Repeat(){
   foreach(int x in new[]{132,200,268})foreach(int y in new[]{762+PlayerDrop,CastY,814+PlayerDrop})
    Press(x,y,.07f);
  }
  foreach(float age in new[]{.01f,1.1f,2.21f,2.4f}){
   StartAttack(false);
   if(age>2.3f)Press(-1,-1,2.25f);
   Press(200,CastY,age>2.3f?.04f:age);
   Repeat();
   if(TestScreenName!="field"||TestTurn!=2||TestHistory.Count!=1||TestDamage!=10||
      TestPreparedIndex!=-1||ReadyToCast)
    throw new Exception("Repeated Skip taps replayed the hit or selected an action");
  }
  StartAttack(false);
  float last=105;
  foreach(float dt in new[]{.05f,1.2f,.96f,.1f,1f,1.2f}){
   Press(-1,-1,dt);
   if(!labels.Any(l=>l.text=="Skip"&&Math.Abs(l.cx-200)<1&&Math.Abs(l.y+26-CastY)<4)||
      timerWidth<=0||timerWidth>=last)throw new Exception("Skip moved or the countdown failed to decrease");
   last=timerWidth;
  }
  foreach(var (enemy,outcome) in new[]{(1,"Victory"),(2,"Defeat"),(0,"Draw")}){
   StartAttack(true,enemy);
   Press(200,CastY,.02f);
   Repeat();
   if(!Finished||TestHistory.Count!=1||!labels.Any(l=>l.text==outcome)||labels.Any(l=>l.text=="Skip"))
    throw new Exception("Skip bypassed the final "+outcome+" screen");
   Press(118,763);
   if(TestScreenName!="home")throw new Exception("Final Home action unavailable");
  }
  Console.WriteLine("Fixed Skip, countdown, repeated taps and final outcome protection passed.");
 }
 public void CheckSleeves(){
  lib=JsonSerializer.Deserialize<Library>("{}",Json);
  void CheckDeck(PageFinish expected){
   var match=new Match(lib,28);
   var mine=match.player.hand.Concat(match.player.deck).ToArray();
   var other=match.bot.hand.Concat(match.bot.deck).ToArray();
   if(lib.finish!=expected||mine.Length!=13||mine.Any(s=>s.finish!=expected)||
      other.Length!=13||other.Any(s=>s.finish!=PageFinish.Plain))
    throw new Exception("Unexpected sleeve ownership or persistence");
  }
  void TapAt(int x,int y){Press(x,y);Press(-1,-1,.35f);}
  void Picker(PageFinish current){
   TapAt(357,34);
   if(!stacks.SequenceEqual(new[]{PageFinish.Plain,PageFinish.Sun,PageFinish.Moon})||
      !labels.Any(l=>l.text==current+" selected"))throw new Exception("Incorrect sleeve preview");
  }
  CheckDeck(PageFinish.Plain);
  TapAt(89,640);
  TapAt(86,145); // Remove a card before opening the picker.
  Picker(PageFinish.Plain);
  TapAt(200,350);
  if(stacks.Single()!=PageFinish.Sun||labels.Any(l=>l.text=="Save deck"))
   throw new Exception("Sleeve selection reset the draft deck");
  Picker(PageFinish.Sun);
  TapAt(43,36); // Picker Back keeps the current draft.
  if(stacks.Single()!=PageFinish.Sun)throw new Exception("Picker Back changed draft sleeve");
  TapAt(43,36); // Deck Back discards all pending changes.
  if(saved!=null)throw new Exception("Sleeve persisted without Save deck");
  CheckDeck(PageFinish.Plain);
  foreach(var choice in new[]{PageFinish.Moon,PageFinish.Sun,PageFinish.Plain}){
   TapAt(89,640);
   var prior=lib.finish;
   Picker(prior);
   TapAt(76+124*(int)choice,choice==PageFinish.Moon?463:350);
   if(stacks.Single()!=choice||lib.finish!=prior)throw new Exception("Wrong draft sleeve");
   TapAt(200,754);
   Reload();
   CheckDeck(choice);
  }
  Console.WriteLine("Sleeve previews, draft cancellation, save, reload and player-only finishes passed.");
 }
 public void CheckBookmarks(){
  var legacy=new Library();
  legacy.cards[4].third=0; // JsonUtility can default missing integers to zero.
  legacy.RestoreLegacyColours("{\"cards\":[{\"colour\":2,\"alt\":-1}]}");
  if(legacy.cards[4].BookmarkMask!=4)throw new Exception("Legacy blue card acquired a red bookmark");
  artwork=new[]{"hex","fire"};
  Press(281,635);
  Press(200,754);
  Press(55,504);   // Remove the only bookmark.
  Press(330,411);
  Press(330,451);
  Press(200,754);
  Reload();
  var plain=lib.cards.Last();
  if(lib.cards.Count!=21||plain.BookmarkMask!=0||Enumerable.Range(0,3).Any(c=>plain.Value(c)!=6||plain.Skill(c)!=1))
   throw new Exception("Colourless spell failed to retain a single shared profile");
  Press(200,754);
  Press(55,369); // Make blue primary, leaving RGB tab order independent of storage order.
  Press(330,504);Press(330,504);
  Press(300,564);Press(330,451);
  Press(200,564);Press(330,451);Press(330,451);
  Press(200,754);
  Reload();
  lib.RestoreLegacyColours(saved);
  var triple=lib.cards.Last();
  if(lib.cards.Count!=22||triple.FirstColour!=2||triple.BookmarkMask!=7||triple.Skill(0)!=0||triple.Skill(1)!=2||triple.Skill(2)!=1)
   throw new Exception("Three-colour spell failed to retain its separate effects");

  // Deliberately place blue first in the data. Badge order must remain RGB.
  var reversed=new Card("Blue first","hex",2,4,0,"",0,2);
  var tones=new[]{"823E40","245749","274E78"};
  foreach(var (card,mask) in new[]{(plain,0),(lib.cards[0],1),(lib.cards[6],2),(lib.cards[4],4),
     (lib.cards[19],3),(reversed,5),(new Card("Blue green","hex",2,4,0,"",1,2),6),(triple,7)}){
   if(card.BookmarkMask!=mask)throw new Exception("Wrong bookmark mask for "+card.name);
   void VerifyFace(){
    var ribbon=ribbons.Single();
    if(ribbon.mask!=mask||ribbon.colour!=card.FirstColour)
     throw new Exception("Hover or selection changed the printed bookmarks on "+card.name);
    var ordered=badges.OrderBy(b=>b.y).ThenBy(b=>b.x);
    var colours=ordered.Select(b=>b.tone);
    var expected=mask==0?new[]{"535966"}:tones.Where((_,i)=>(mask&(1<<i))!=0).ToArray();
    if(!colours.SequenceEqual(expected))throw new Exception($"Expected fixed RGB badges for mask {mask}, got {string.Join(",",colours)}");
    var values=expected.Select(t=>card.Value(mask==0?0:Array.IndexOf(tones,t)));
    if(!ordered.Select(b=>b.value).SequenceEqual(values))throw new Exception("Wrong potency for "+card.name);
   }
   DealOne(card);
   Point(-1,-1,.3f);VerifyFace();
   Point(200,680+PlayerDrop,.3f);VerifyFace();
   Press(200,680+PlayerDrop);
   CheckEngravings(true);
   if(TestMove.into!=card.FirstColour||ReadyToCast)throw new Exception("Invalid initial tome choice");
   CancelLearn();VerifyFace();
   for(int i=0;i<3;i++){
    bool allowed=mask==0||(mask&(1<<i))!=0;
    if(card.CanLearn(i)!=allowed||TestCanPrepare(i)!=allowed)throw new Exception($"Wrong legal tome for mask {mask}");
    int x=80+120*i;
    Grab(200,680+PlayerDrop);DragTo(x,TomeY);
    Point(x,TomeY,.3f);VerifyFace();
    if(!Drop(x,TomeY))throw new Exception("Drag not consumed");
    CheckEngravings(true);
    if(TestPreparedIndex!=(allowed?0:-1)||allowed&&TestMove.into!=i||ReadyToCast)
     throw new Exception("Drop ignored bookmark eligibility");
    if(allowed)CancelLearn();
    VerifyFace();
   }
   Press(200,HandY);
   CheckEngravings(true);
   Press(300,CastY); // No attack yet, and no secondary colour switch.
   if(TestMove.into!=card.FirstColour||TestScreenName!="field"||OnCast(300,CastY))
    throw new Exception("Empty Cast area changed the pending page");
   int choices=Enumerable.Range(0,3).Count(card.CanLearn);
   for(int i=0;choices>1&&i<choices;i++){
    int source=TestMove.into,expected=card.NextColour(source);
    int x=80+120*expected;
    Grab(115+120*source,TomeY-9);
    DragTo(x,TomeY);
    Point(x,TomeY,.14f);
    VerifyFace();
    if(!Drop(x,TomeY))throw new Exception("Loose-page drag fell through to the cover");
    CheckEngravings(true);
    if(TestMove.prepare!=TestHandPage||TestMove.into!=expected||ReadyToCast||TestHistory.Count!=0)
     throw new Exception("Loose page did not move to its matching tome");
   }
   if(TestMove.into!=card.FirstColour)throw new Exception("Loose page lost its starting profile");
   if(choices<3){
    int blocked=Enumerable.Range(0,3).First(c=>!card.CanLearn(c));
    Grab(115+120*TestMove.into,TomeY-9);
    DragTo(80+120*blocked,TomeY);
    if(!Drop(80+120*blocked,TomeY)||TestMove.into!=card.FirstColour||TestMove.prepare!=TestHandPage)
     throw new Exception("Dropping onto an incompatible tome removed or changed the pending page");
    CheckEngravings(true);
   }
   Grab(115+120*TestMove.into,TomeY-9);
   DragTo(200,HandY);
   if(!Drop(200,HandY)||TestMove.prepare!=null)throw new Exception("Dragging back into the fan did not cancel learning");
   Point(-1,-1,.5f);
   CheckFan();
   Press(200,HandY);
   Press(80,TomeY);
   Press(200,610,.45f);
   Point(-1,-1,.45f);
   if(!ReadyToCast||!OnCast(56,CastY)||!OnCast(343,CastY)||OnCast(55,CastY)||OnCast(344,CastY))
    throw new Exception("Cast bounds changed for bookmark mask "+mask);
   Press(300,CastY);
   if(TestScreenName!="clash"||TestHistory.Single().player.into!=card.FirstColour)
    throw new Exception("Right side of Cast did not commit the selected page");
  }
  Console.WriteLine("Zero/three-bookmark creation, all eight masks, colour legality and stable badge order passed.");
 }
 void CheckCastPreview(){
  foreach(int school in new[]{0,2}){
   DealTestHand(3);
   int x=80+120*school;
   Point(-1,-1,.4f);
   Point(x,TomeY,.02f);
   Point(x,TomeY,.45f);
   void CheckOption(){
    if(TestScreenName!="field"||!pictures.Any(p=>p.asset=="open"+school)||
       !labels.Any(l=>l.text=="No spell"&&Math.Abs(l.y-610)<31)||ReadyToCast)
     throw new Exception("Hover lost the No spell option for empty tome "+school);
   }
   CheckOption();
   Point((x+200)/2,TomeY+25,.05f);
   Point(200,610,.08f);
   CheckOption();
   Point(200,610,.06f,true);
   Point(-1,-1,.42f);
   if(TestScreenName!="field"||!ReadyToCast||TestMove.colour!=school||
      TestMove.cast!=null||TestMove.prepare!=null||TestHistory.Count!=0)
    throw new Exception("Hover No spell must select the original tome without committing");
  }
  foreach(int school in new[]{0,1,2}){
   SetUpCastChoice();
   Point(200,CastY,.3f);
   Point(80+school*120,TomeY,.05f,true);
   Point(200,610,.45f,true);
   Point(-1,-1,.42f);
   void Pending(){
    if(TestScreenName!="field"||TestMove.colour!=school||!ReadyToCast||TestHistory.Count!=0||TestTurn!=1)
     throw new Exception("Cast preview changed or committed the selected attack");
   }
   Pending();
   if(castStrength!=0)throw new Exception("Cast preview appeared without a pointer");
   void Sample(bool over,int frames){
    for(int i=0;i<frames;i++){
     Point(over?200:-1,over?CastY:-1,.025f);
     Pending();
    }
   }
   Sample(true,5);
   if(castStrength<=0||castStrength>=1)throw new Exception("Cast hover did not build gradually");
   Sample(true,7);
   if(castStrength<.99f)throw new Exception("Cast hover did not reach full strength");
   Sample(false,3);
   if(castStrength<=0||castStrength>=1)throw new Exception("Cast hover did not fade gradually");
   Sample(false,6);
   if(castStrength!=0)throw new Exception("Cast hover persisted off the button");
   // A touch starts cold, without the preceding mouse hover on desktop.
   Grab(200,CastY);
   pointerDown=true;
   Sample(true,20);
   if(castStrength<.99f)throw new Exception("Held Cast did not sustain the elemental preview");
   pointerDown=false;
   if(Drop(200,CastY))throw new Exception("Cast press was mistaken for a drag");
   Point(200,CastY,.02f,true);
   if(TestScreenName!="clash"||TestHistory.Count!=1||TestHistory.Single().player.colour!=school)
    throw new Exception("Releasing Cast did not resolve the selected attack exactly once");
   Point(200,CastY,.05f);
   if(castStrength!=0)throw new Exception("Elemental preview leaked onto Skip");
  }
  Console.WriteLine("Cast hover, fade, hold and release passed for all three schools.");
 }
 void ThirdPage(){
  Press(355,255,.45f);
  Press(-1,-1,.5f);
  if(TestScreenName!="book"||turns.Count!=0)throw new Exception("Failed to reach the second spread");
 }
 void CheckDeliberateCast(){
  void CheckPrinted(params string[] expected){
   var spells=cardTitles.Zip(pages).Where(p=>p.Second.y<500).OrderBy(p=>p.Second.x).ToArray();
   if(!spells.Select(p=>p.First).SequenceEqual(expected))
    throw new Exception($"Wrong printed tome pages: {string.Join(", ",spells.Select(p=>p.First))}");
   for(int i=0;i<spells.Length;i++){
    var face=spells[i].Second;
    if(Math.Abs(face.x+face.w/2-(117.5f+i*165))>1||Math.Abs(face.y+face.h/2-326.5f)>5||
       face.w<165||face.w>171||face.h<203)
     throw new Exception("A tome page is outside its leaf or too small to read");
   }
  }
  void RequireNoAttack(){
   if(TestMove.prepare!=TestHandPage||TestMove.into!=0||TestMove.colour!=-1||
      TestMove.cast!=null||ReadyToCast||TestTurn!=1)
    throw new Exception("Learning a page must not choose an attack");
  }
  void QueueFirst(){
   SetUpCastChoice();
   Point(-1,-1,.5f);
   Point(75,HandY,.1f,true);
   Point(-1,-1,.4f);
   RequireNoAttack();
   if(Learned(true,0)!=2||labels.Any(l=>l.text=="Cast"))
    throw new Exception("Preparing a page committed or enabled a cast");
   CheckEngravings();
   Press(200,CastY);
   if(TestScreenName!="field")throw new Exception("Cast tap advanced before choosing a tome");
   RequireNoAttack();
  }
  void Open(int colour,int unassisted=10){
   Press(80+120*colour,TomeY);
   Press(-1,-1,.45f);
   if(TestScreenName!="book")throw new Exception("Tome did not open for cast choice");
   bool Option(string text)=>labels.Any(l=>l.text==text&&Math.Abs(l.y-610)<31);
   if(!Option("No spell")||!Option(unassisted.ToString())||Option("+"+unassisted)||
      !pictures.Any(p=>p.asset=="bolt0"&&Math.Abs(p.cy-610)<30))
    throw new Exception($"The no-spell choice should show its lightning icon and unsigned total of {unassisted}");
   RequireNoAttack();
  }
  void CheckCastSummary(Spell choice,int attack){
   var text=labels.Where(l=>Math.Abs(l.y-CastY)<39).Select(l=>l.text).ToList();
   if(text.Count(t=>t=="Cast")!=1||!text.Contains(choice?.card.name??"No spell")||
      !text.Contains(attack.ToString())||text.Contains("+"+attack))
    throw new Exception($"Wrong Cast summary for {choice?.card.name??"No spell"} ({attack}): {string.Join(", ",text)}");
  }
  void Commit(int colour,Spell choice,int damage){
   Press(-1,-1,.45f);
   RequireAttackSocket(colour);
   CheckCastSummary(choice,damage);
   if(TestMove.prepare!=TestHandPage||TestMove.into!=0||TestMove.colour!=colour||
      TestMove.cast!=choice||!ReadyToCast||TestTurn!=1||!labels.Any(l=>l.text=="Cast"))
    throw new Exception("Explicit cast choice did not preserve the queued page");
   var queued=TestHandPage;
   Press(200,CastY);
   if(TestScreenName!="clash"||TestTurn!=1||TestDamage!=damage||Learned(true,0)!=3||
      !TestLearned(queued)||TestRedTop!=(choice??queued))
    throw new Exception("Learning and chosen attack did not resolve together");
  }
  QueueFirst();
  Open(0);
  CheckPrinted("Old ember","Spark");
  foreach(var (left,attack) in new[]{(true,"11"),(false,"12")}){
   var row=labels.Where(l=>(l.cx<200)==left&&Math.Abs(l.y-480)<34).Select(l=>l.text);
   if(!row.Contains("Choose")||!row.Contains(attack))
    throw new Exception($"Missing Choose and attack total for {(left?"Old ember":"Spark")}: {string.Join(", ",row)}");
  }
  ThirdPage();
  CheckPrinted("Fireball");
  Press(110,340); // Deliberately cast the new page.
  Commit(0,TestHandPage,15);

  // Move from the cover through the gap onto the open page without pinning.
  QueueFirst();
  Point(80,TomeY,.02f);
  Point(80,TomeY,.45f);
  CheckPrinted("Old ember","Spark");
  Point(98,473,.06f);
  Point(110,390,.07f);
  if(TestScreenName!="field"||!labels.Any(l=>l.cx<200&&l.text=="Choose"))
   throw new Exception("Hover preview closed before the pointer reached the first page");
  Point(110,390,.15f,true);
  Point(-1,-1,.42f);
  if(TestScreenName!="field"||TestMove.cast!=TestOldestRed||!ReadyToCast||TestTurn!=1)
   throw new Exception("Choosing a page from hover should queue the attack without committing it");
  CheckCastSummary(TestOldestRed,11);

  QueueFirst();
  Open(0);
  Press(285,340); // Use the previously learned spell instead.
  Commit(0,TestRedTop,12);

  QueueFirst();
  TestRedTop.seal=TestTurn;
  Open(0);
  Press(285,340);
  if(TestScreenName!="book")throw new Exception("A sealed spell should not be selectable");
  RequireNoAttack();
  void CheckFlip(bool forward,bool swipe){
   int start=forward?290:110,end=400-start;
   if(swipe){
    Grab(start,330);
    DragTo(end,330);
    if(!Drop(end,330))throw new Exception("Tome swipe fell through to spell selection");
   }else Press(forward?355:45,255,.04f);
   Press(-1,-1,swipe?.05f:.19f);
   var flip=turns.Single();
   if(flip.direction!=(forward?1:-1)||flip.progress<=0||flip.progress>=1||
      flip.front!=(forward?"Spark":"Fireball")||flip.back!=(forward?"Fireball":"Spark"))
    throw new Exception("Incorrect front or back during a tome turn");
   Press(-1,-1,.38f);
   if(TestScreenName!="book"||turns.Count!=0)throw new Exception("Turning a page dismissed the tome");
   RequireNoAttack();
   CheckPrinted(forward?new[]{"Fireball"}:new[]{"Old ember","Spark"});
  }
  CheckFlip(true,false);
  Press(355,255);
  Press(-1,-1,.55f);
  CheckPrinted("Fireball"); // No forward wrap on the final, unpaired page.
  CheckFlip(false,false);
  CheckFlip(true,true);
  CheckFlip(false,true);
  var oldest=TestOldestRed;
  var ordered=TestMatch.player.books[0].Append(TestHandPage).ToArray();
  Press(110,340);
  Commit(0,oldest,11);
  Press(200,CastY,.15f);
  Point(-1,-1,.5f);
  if(TestRedTop!=oldest||!TestMatch.player.books[0].SequenceEqual(ordered))
   throw new Exception("Recasting the oldest spell must activate it without reordering pages");
  CheckEngravings();
  Press(80,TomeY);
  Press(-1,-1,.45f);
  CheckPrinted("Old ember","Spark");
  ThirdPage();
  CheckPrinted("Fireball");
  Press(200,100);
  Point(-1,-1,.5f);
  Point(80,TomeY,.05f);
  Point(80,TomeY,.5f);
  CheckPrinted("Old ember","Spark");

  // The rival's pages use the same oldest-first order and cannot select an attack.
  SetUpCastChoice();
  foreach(var s in ordered)TestMatch.bot.books[0].Add(new Spell{card=s.card,colour=0});
  Point(-1,-1,.5f);
  Press(111,61);
  Press(-1,-1,.5f);
  CheckPrinted("Old ember","Spark");
  ThirdPage();
  CheckPrinted("Fireball");
  if(ReadyToCast||labels.Any(l=>l.text=="Choose"))throw new Exception("Rival pages offered an attack");

  QueueFirst();
  Open(2);
  SetEnemyPower(0);
  Press(200,610); // Learn red, attack with blue power only.
  Commit(2,null,10);

  // Iron Stance affects No spell even when learning and attacking elsewhere.
  // Revisit the log to catch a page rebuilt from base power instead of the hit.
  QueueFirst();
  AddIronStance();
  Open(2,13);
  SetEnemyPower(0);
  Press(200,610);
  Commit(2,null,13);
  Press(-1,-1,2.25f);
  CheckLog();

  // Choosing No spell replaces an older spell or No spell selection without
  // cancelling the separate learn action. Only the final choice resolves.
  QueueFirst();
  Open(0);
  Press(110,340);
  foreach(int c in new[]{2,1,0}){
   Press(80+120*c,TomeY,.45f);
   Press(200,610,.45f);
   Press(-1,-1,.45f);
   RequireAttackSocket(c);
   CheckCastSummary(null,10);
   if(TestScreenName!="field"||TestMove.colour!=c||TestMove.cast!=null||
      TestMove.prepare!=TestHandPage||!ReadyToCast)
    throw new Exception("No spell did not replace the prior attack");
  }
  Commit(0,null,10);

  // A former attack cannot silently survive a revised learn choice, even
  // when the two spells could occupy the same tome.
  foreach(bool power in new[]{false,true}){
   QueueFirst();
   Open(power?2:0);
   if(power)Press(200,610);else {ThirdPage();Press(110,340);}
   if(!ReadyToCast)throw new Exception("Should be ready before changing the page");
   Press(110,HandY); // Frostfire is now in the first of three slots.
   Press(-1,-1,.3f);
   if(TestPreparedIndex!=1||TestMove.colour!=-1||TestMove.cast!=null||ReadyToCast||
      labels.Any(l=>l.text=="Cast"))throw new Exception("Revising learn retained an earlier attack");
   Press(200,CastY);
   if(TestTurn!=1||TestScreenName!="field")throw new Exception("Stale attack committed");
  }
  foreach(int choice in new[]{110,285,0}){
   QueueFirst();
   Open(choice==0?2:0);
   if(choice==110)ThirdPage();
   if(choice==0)Press(200,610);else Press(choice,340);
   var attack=TestMove.cast;
   CancelLearn();
   if(choice==110?ReadyToCast||TestMove.cast!=null:!ReadyToCast||TestMove.cast!=attack)
    throw new Exception("Slip cancellation retained a dependent cast or cleared an independent one");
   CheckEngravings();
  }
  Console.WriteLine("Learning alone, hand reflow, explicit casts, slip cancellation and attack reset passed.");
 }
 void CheckReveal(){
  // Run a red attack against green, blue and red to cover both push
  // directions and a tie. Synthetic staff positions stay fixed between frames.
  foreach(int opponent in new[]{1,2,0}){
   SetUpCastChoice();
   QueueOpponentSpell(opponent);
   Press(75,HandY);
   Press(80,TomeY);
   ThirdPage();
   Press(110,340,.45f);
   Press(200,CastY);
   float start=clock;
   void At(float age){
    Press(-1,-1,start+age-clock);
    if(age<2.2f&&TestScreenName!="clash")throw new Exception("Premature result transition");
    if(age<1.6f){
     if(labels.Count(l=>l.text=="80 / 80")!=2||wizards.Any(w=>w.hurt>0)||labels.Any(l=>l.text.EndsWith(" HP")||
        (l.text.StartsWith("-")||l.text.StartsWith("+"))&&int.TryParse(l.text,out _)||
        l.text.Contains("/ 80")&&l.text!="80 / 80"))throw new Exception($"Damage leaked at {age}s");
    }
   }
   foreach(float age in new[]{.01f,.36f,.50f,.71f}){
    At(age);
    // The player's own learning animation precedes the simultaneous reveal.
    bool binding=age<.60f,sheet=age<.44f;
    var covers=pictures.Where(p=>p.asset.StartsWith("tome")).ToArray();
    if(covers.Length!=(binding?1:0)||covers.Any(p=>p.asset!="tome0")||
       engravings.Count!=covers.Length||engravings.Any(t=>t.count!=(age<.40f?2:3))||
       pages.Count!=(sheet?1:0)||pages.Any(p=>p.w!=48||p.h!=64)||
       !cardTitles.SequenceEqual(sheet?new[]{"Fireball"}:Array.Empty<string>()))
     throw new Exception($"Expected only the player's binding animation at {age}s");
    if(beams.Count!=0||wizards.Count!=2||wizards.Any(w=>w.colour!=-1)||
       labels.Any(l=>l.text.Contains("Fireball")||l.text.Contains("Hidden rival")||
         Card.Colours.Any(c=>l.text.Contains(c,StringComparison.OrdinalIgnoreCase))||
         new[]{"Tie","Win","Won","Lost","Victory","Defeat","Draw"}.Any(word=>l.text.Contains(word,StringComparison.OrdinalIgnoreCase))))
     throw new Exception($"Charge revealed a choice or outcome at {age}s");
   }
   if(wizards.Any(w=>w.charge<=0))throw new Exception("No visible charge before release");
   At(.81f);
   if(!cardTitles.SequenceEqual(new[]{"Fireball","Hidden rival"})||pages[0].w!=pages[1].w)
    throw new Exception("Both spells should appear at the same size on release");
   if(beams.Count!=2||!beams.Any(b=>b.colour==0&&b.x==137&&b.y==333+HeroDrop)||
      !beams.Any(b=>b.colour==opponent&&b.x==245&&b.y==251))
    throw new Exception("Beams did not launch from both wand tips");
   var red=beams.Single(b=>b.x==137);
   var rival=beams.Single(b=>b.x==245);
   if(!(red.endX>red.x&&red.endX<rival.endX&&rival.endX<rival.x))
    throw new Exception("Beam heads should advance before contact");
   At(.95f);
   if(beams.Count!=2||Math.Abs(beams[0].endX-beams[1].endX)>1||
      Math.Abs(beams[0].endY-beams[1].endY)>1)throw new Exception("Beam tips did not meet");
   float centre=beams[0].endX;
   At(1.29f);
   if(beams.Count!=2||beams.Any(b=>Math.Abs(b.endX-centre)>4))throw new Exception("Missing beam standoff");
   At(1.49f);
   if(opponent==0&&(!beams.Any(b=>b.x==137&&b.endX>centre+5)||
      !beams.Any(b=>b.x==245&&b.endX<centre-5)))throw new Exception("Tied beams must pass each other");
   if(opponent!=0&&!beams.Any(b=>b.colour==(opponent==1?0:2)&&
       (opponent==1?b.endX>centre+5:b.endX<centre-5)))throw new Exception("Winning beam did not push through");
   At(1.59f);
   At(1.63f);
   if((opponent!=1&&!beams.Any(b=>b.x==245&&b.endX==109&&b.endY==376+HeroDrop))||
      (opponent!=2&&!beams.Any(b=>b.x==137&&b.endX==290&&b.endY==225)))
    throw new Exception("Beam impact missed its wizard");
   At(1.74f);
   foreach(var w in wizards){
    bool struck=opponent==0||w.hero==(opponent==2);
    if((w.hurt>0)!=struck)throw new Exception("Incorrect wizard impact reaction");
   }
   At(1.99f);
   if(Math.Sign(pages[0].w-pages[1].w)!=TestHistory.Last().result)
    throw new Exception("Only the winner should grow after impact");
   if(labels.Count(l=>l.text==(opponent==0?"79 / 80":"65 / 80"))!=(opponent==0?2:1))
    throw new Exception("Wrong visible health after impact");
   void CheckLoss(){
    string loss=opponent==0?"-1":"-15";
    if(opponent!=1)RequireChange("heart0",loss);
    if(opponent!=2)RequireChange("heart1",loss);
    if(labels.Count(l=>l.text==loss)!=(opponent==0?2:1)||labels.Any(l=>l.text.EndsWith(" HP")))
     throw new Exception("Each hit should show one signed value and the affected wizard's heart");
   }
   At(2.13f);
   CheckLoss();
   At(2.19f);
   At(2.21f);
   if(TestScreenName!="result")throw new Exception("Missing result after reveal");
   At(2.24f);
   if(pages.Count!=2||pages[0].x+pages[0].w>=200||pages[0].y+pages[0].h>299||
      pages[1].x<=200||pages[1].y<340)
    throw new Exception("Recap pages encroached on wizard or health space");
   CheckLoss();
  }
  Console.WriteLine("Neutral charge, beam release, standoff, impact and result timing passed.");
 }
 void CheckBeamStrength(){
  float previous=0;
  foreach(int rivalPower in new[]{10,20,30}){
   SetUpCastChoice();
   SetRivalPowerStat(rivalPower);
   Press(80,TomeY);
   Press(200,610,.45f); // Red against green, both power-only.
   Press(200,CastY);
   Press(-1,-1,1.10f); // Same contact frame, before the winning push.
   if(pageRules.Count!=2||pageRules.Any(p=>p.effect!=-2)||!badges.Select(b=>b.value).SequenceEqual(new[]{10,rivalPower}))
    throw new Exception("Power-only clash must show both elemental pages and power badges");
   var red=beams.Single(b=>b.colour==0);
   var green=beams.Single(b=>b.colour==1);
   float ratio=green.intensity/red.intensity;
   if(!float.IsFinite(ratio)||ratio<=previous||
      (rivalPower==10&&Math.Abs(ratio-1)>.001f)||(rivalPower==30&&ratio<=4))
    throw new Exception($"Unexpected relative beam strength at {rivalPower} vs 10: {ratio}");
   previous=ratio;
   Press(-1,-1,.4f);
   if(!beams.Any(b=>b.colour==0&&b.endX>red.endX+5)||TestDamage!=10)
    throw new Exception("Visual strength must not override the colour wheel");
  }
  Console.WriteLine($"Power 30 to 10 beam intensity ratio {previous:F2}. Weak red still beat strong green.");
 }
 void CheckFrostfire(){
  var bolt=Card.Starter().Single(d=>d.name=="Frostfire Bolt");
  if(bolt.Value(0)!=3||bolt.Value(2)!=4||bolt.Skill(0)!=5||bolt.Skill(2)!=0)
   throw new Exception("Unexpected starter Frostfire profiles");
  void VerifyBolt(bool blue){
   int index=ribbons.FindIndex(r=>r.art==bolt.art);
   if(index<0||ribbons[index].mask!=5)throw new Exception("Frostfire lost a bookmark");
   foreach(var (tone,value) in new[]{("823E40",3),("274E78",4)}){
    var badge=badges.Single(b=>b.page==index&&b.tone==tone);
    if(badge.value!=value)
     throw new Exception("Frostfire potency missing from its own colour badge: "+value);
   }
   var printed=pageRules[index];
   if(printed.effect!=(blue?0:5)||!printed.lines.SequenceEqual(TestRuleLines(blue?0:5)))
    throw new Exception("Frostfire displayed the wrong rule");
  }
  SetUpCastChoice();
  Point(164,HandY,.35f);
  VerifyBolt(false);
  Grab(164,HandY);
  foreach(var c in new[]{0,1,2}){
   int x=80+c*120;
   DragTo(x,TomeY);
   Point(x,TomeY,.015f);
   Point(x,TomeY,.10f);
   var mid=infusions.Single(v=>v.art==bolt.art);
   if(c!=1&&(mid.element!=c||mid.strength<=0||mid.strength>=1))
    throw new Exception("Frostfire did not gradually infuse at a matching tome");
   Point(x,TomeY,.16f);
   VerifyBolt(c==2);
   if(leaves.Count!=0)throw new Exception("Leaves on a fire, water or invalid Frostfire target");
   foreach(var effect in infusions){
    if(effect.art==bolt.art&&c!=1){
     if(effect.element!=c||effect.strength<.99f)throw new Exception("Missing full-strength infusion");
    }else if(effect.element!=-1&&effect.strength>0)throw new Exception("Unrelated page or invalid tome infused");
   }
  }
  Drop(320,TomeY);
  CheckEngravings();
  if(TestMove.into!=2||ReadyToCast||infusions.Any(v=>v.element!=-1&&v.strength>0))
   throw new Exception("Frostfire release retained an infusion or triggered an attack");
  CancelLearn();
  VerifyBolt(false);
  Console.WriteLine("Frostfire +3 red and +4 blue badges, profile text and targeted infusion passed.");
 }
 void CheckEarthDrag(){
  SetUpCastChoice();
  Point(-1,-1,.5f);
  Grab(245,HandY); // Stoneskin, the third card in this hand.
  DragTo(200,TomeY);
  for(int i=0;i<15;i++)Point(200,TomeY,.05f);
  int index=infusions.FindIndex(p=>p.art=="stomp"&&p.element==1&&p.strength>=.99f);
  if(index<0)throw new Exception("Earth page did not fully infuse");
  // A leaf painted just before PrintedPage observes one fewer page than
  // a leaf painted just after. Exclude leaves from the resting tomes.
  var face=pages[index];
  var attached=leaves.Where(l=>!l.rival&&l.size>1&&l.x>=face.x-l.size&&l.x<=face.x+face.w+l.size&&
                         l.y>=face.y-l.size&&l.y<=face.y+face.h+l.size);
  if(!attached.Any(l=>l.printed==index)||!attached.Any(l=>l.printed==index+1))
   throw new Exception("Expected leaves behind and in front of the dragged earth page");
  DragTo(80,TomeY);
  Point(80,TomeY,.05f);
  if(leaves.Count!=0)throw new Exception("Earth leaves remained over an invalid target");
  if(!Drop(80,TomeY))throw new Exception("Earth drag was lost");
  Point(-1,-1,.05f);
  if(leaves.Count!=0||TestPreparedIndex!=-1)throw new Exception("Invalid earth drop left a leaf or queued page");
  Point(-1,-1,.3f);
  Console.WriteLine("Earth drag leaves behind and in front of the page, invalid drop cleanup passed.");
 }
 void CheckLearnedAfterLoss(){
  foreach(bool gale in new[]{false,true})
  foreach(bool cast in new[]{true,false})
  foreach(bool skip in new[]{true,false}){
   SetUpCastChoice();
   if(gale)QueueOpponentSpell(2,Card.Starter().Single(c=>c.name=="Gale"));
   else SetEnemyPower(2);
   var hero=TestMatch.player;
   var original=TestHandPage;
   // Force a visually identical draw. The new copy must not be mistaken for a returned spell.
   var copy=new Spell{card=original.card.Copy()};
   hero.deck.Insert(0,copy);
   var expectedBook=hero.books[0].ToList();
   var expectedHand=hero.hand.ToList();
   expectedHand.RemoveAt(0);
   if(gale)expectedHand.Add(original);
   else expectedBook.Add(original);
   Point(-1,-1,.5f);
   Grab(75,HandY);
   DragTo(80,TomeY);
   Point(80,TomeY,.1f);
   if(!Drop(80,TomeY)||TestMove.prepare!=original)throw new Exception("Failed to drag Fireball onto red");
   Point(-1,-1,.45f);
   Press(80,TomeY);
   if(cast)ThirdPage();
   Press(cast?110:200,cast?340:610,.45f);
   if(!ReadyToCast||TestMove.prepare!=original||TestMove.cast!=(cast?original:null))
    throw new Exception("Red attack lost the dragged page");
   Press(200,CastY);
   void Verify(string screen){
    var turn=TestHistory.Single();
    if(TestScreenName!=screen||turn.result!=-1||turn.player.learned?.name!="Fireball"||
       turn.player.cast?.name!=(cast?"Fireball":null)||turn.bot.cast?.name!=(gale?"Gale":null))
     throw new Exception("Unexpected attack history during "+screen);
    if(original.colour!=(gale?-1:0)||!hero.books[0].SequenceEqual(expectedBook)||
       !hero.hand.SequenceEqual(expectedHand)||hero.All.Concat(hero.hand).Concat(hero.deck).Count(s=>s==original)!=1)
     throw new Exception($"Wrong spell identity after loss during {screen}, Gale={gale}, cast={cast}");
    var returns=turn.events.Where(e=>e.Contains("returned")).ToList();
    if(turn.player.returnedPage!=null||turn.bot.returnedPage?.name!=(gale?"Fireball":null)||
       returns.Count!=(gale?1:0)||gale&&!returns.Single().Contains("Gale returned Fireball to hand"))
     throw new Exception("Unexpected return event: "+string.Join(", ",returns));
   }
   Verify("clash");
   if(skip)Press(200,CastY,.15f);
   else{
    Press(-1,-1,2.25f);
    Verify("result");
    Press(-1,-1,2.5f);
   }
   expectedHand.Add(copy);
   Verify("field");
   if(gale)CheckReturning(original,.23f);
   Point(-1,-1,gale?.32f:.55f);
   CheckFan();
   Verify("field");
  }
  Console.WriteLine("Dragged pages persist through a loss and duplicate draw unless explicitly returned by Gale.");
 }
 void CheckDrag(){
  void Drag(float x,float y,float endX,float endY,bool consumed,Spell returning=null){
   Grab(x,y);
   DragTo(endX,endY);
   if(Drop(endX,endY)!=consumed)throw new Exception($"Drag from {x},{y} to {endX},{endY} consumed incorrectly");
   // Let the incoming sheet settle first, while its predecessor flies back.
   if(returning!=null)CheckReturning(returning,.22f);
   Point(-1,-1,returning!=null?.15f:.35f);
  }
  void QueueOnly(int slot,int colour){
   CheckEngravings();
   if(TestPreparedIndex!=slot||TestMove.into!=colour||TestMove.colour!=-1||
      TestMove.cast!=null||ReadyToCast||TestTurn!=1||TestScreenName!="field"||
      labels.Any(l=>l.text=="Cast"))
    throw new Exception("Drag must only queue learning in the dropped colour");
  }
  SetUpCastChoice();
  Point(-1,-1,.3f);
  Drag(80,TomeY,320,TomeY,false);  // No board-originated drag.
  Drag(75,HandY,78,713+PlayerDrop,false);   // Under six pixels stays a tap.
  Drag(75,HandY,200,TomeY,true);   // Fireball cannot be learned in green.
  Drag(75,HandY,210,300,true);   // Dropped on empty ground.
  var resting=pages.ToArray();
  Grab(75,HandY);
  DragTo(80,TomeY);
  Point(80,TomeY,.08f);
  if(pages.Count!=4||pages.Last().w!=132||pages.Last().y>=TomeY)
   throw new Exception("Dragging should move a single enlarged page");
  if(!Drop(200,TomeY))throw new Exception("Release outside the matching tome should consume the drag");
  Point(-1,-1,.09f);
  if(pages.Count!=4||pages.Last().y<=TomeY||pages.Last().y>=resting[0].y)
   throw new Exception("Invalid drop did not animate back to the hand");
  Point(-1,-1,.2f);
  if(!pages.SequenceEqual(resting)||TestPreparedIndex!=-1)throw new Exception("Invalid drop left a page displaced");
  Grab(75,HandY);
  DragTo(80,TomeY);
  CancelDrag();
  if(Drop(80,TomeY)||TestPreparedIndex!=-1||TestMove.colour!=-1||ReadyToCast)
   throw new Exception("Cancelled or invalid drag changed the move");
  Grab(75,HandY);
  DragTo(80,TomeY);
  if(!Drop(80,TomeY))throw new Exception("Valid red drop was not consumed");
  Point(-1,-1,.09f);
  var snap=pages.Last();
  if(pages.Count!=4||snap.w>=98||snap.w<=48||snap.x+snap.w/2 is <=80 or >=115||
     snap.y+snap.h/2<=TomeY-42||snap.y+snap.h/2>=TomeY-9)
   throw new Exception("Expected one shrinking page settling into the red tome");
  QueueOnly(0,0);
  Grab(110,HandY);
  DragTo(320,TomeY);
  CancelDrag();
  QueueOnly(0,0);
  Drag(110,HandY,320,TomeY,true); // Replaces Fireball and restores it in the first slot.
  QueueOnly(1,2);
  CancelLearn();
  Drag(155,HandY,80,TomeY,true);
  QueueOnly(1,0);
  Press(320,TomeY);
  Press(200,610,.4f);
  if(!ReadyToCast)throw new Exception("Missing explicit power choice after dragging");
  Drag(75,HandY,200,TomeY,true);
  Drag(75,HandY,200,CastY,true); // Dragging over Cast cannot commit a turn.
  Drag(80,TomeY,200,CastY,false);
  if(TestPreparedIndex!=1||TestMove.into!=0||TestMove.colour!=2||TestMove.cast!=null||
     !ReadyToCast||TestTurn!=1||TestScreenName!="field")
   throw new Exception("Invalid drop erased or committed prior attack");
  Drag(75,HandY,80,TomeY,true);
  QueueOnly(0,0);
  // Change a selected Fireball attack before committing. Frostfire Bolt can
  // replace it in the same book or in blue, from the reflowed first slot.
  foreach(int into in new[]{0,2}){
   SetUpCastChoice();
   Point(-1,-1,.5f);
   var hero=TestMatch.player;
   var hand=hero.hand.ToArray();
   var books=hero.books.Select(b=>b.ToList()).ToArray();
   Drag(75,HandY,80,TomeY,true);
   Press(80,TomeY);
   ThirdPage();
   Press(110,340,.45f);
   Point(-1,-1,.45f);
   if(TestMove.cast!=hand[0]||!ReadyToCast)throw new Exception("Fireball attack was not selected");
   int x=80+120*into;
   Drag(110,HandY,x,TomeY,true,hand[0]);
   QueueOnly(1,into);
   bool BooksMatch()=>books.Select((expected,c)=>hero.books[c].SequenceEqual(expected)).All(same=>same);
   if(!hero.hand.SequenceEqual(hand)||!BooksMatch()||TestHistory.Count!=0)
    throw new Exception("Replacing a pending page mutated the match before Cast");
   Press(x,TomeY);
   if(into==0)ThirdPage();
   Press(110,340,.45f);
   if(TestMove.prepare!=hand[1]||TestMove.cast!=hand[1]||TestMove.colour!=into||!ReadyToCast)
    throw new Exception("Replacement page could not be selected for attack");
   Press(200,CastY);
   books[into].Add(hand[1]);
   var record=TestHistory.Single().player;
   if(TestScreenName!="clash"||!BooksMatch()||!hero.hand.SequenceEqual(hand.Where(s=>s!=hand[1]))||
      hand[0].colour!=-1||hand[1].colour!=into||record.into!=into||record.colour!=into||
      record.learned?.name!=hand[1].card.name||record.cast?.name!=hand[1].card.name)
    throw new Exception("Cast must learn and attack with only the replacement, returning Fireball to hand");
  }
  Console.WriteLine("Tap threshold, cancelled and invalid drags, dual-colour drops and attack safety passed.");
 }
 void CheckMenu(){
  void TapExpect(int x,int y,string caption){
   Press(x,y,.1f);
   Press(-1,-1,.35f);
   if(!labels.Any(l=>l.text==caption))throw new Exception("Missing menu caption: "+caption);
  }
  SetUpCastChoice();
  Press(75,HandY);
  Press(320,TomeY);
  Press(200,610,.4f);
  void Unchanged(){
   if(TestTurn!=1||TestMove.prepare!=TestHandPage||TestMove.colour!=2||
      TestMove.cast!=null||Learned(true,0)!=2||!ReadyToCast)
    throw new Exception("Menu or guide changed pending choices");
  }
  TapExpect(355,43,"Resume");
  TapExpect(200,565,"No clashes yet");
  if(TestScreenName!="journal"||TestHistory.Count!=0)throw new Exception("Expected a fresh journal");
  TapExpect(61,48,"Resume");
  Unchanged();
  TapExpect(200,445,"Unmute");
  TapExpect(200,445,"Mute");
  TapExpect(200,502,"Concede?");
  TapExpect(138,439,"Resume");
  TapExpect(200,331,"Cast");
  Unchanged();
  TapExpect(355,43,"Resume");
  TapExpect(200,388,"Learn a page");
  TapExpect(273,554,"Choose your cast");
  foreach(int x in new[]{106,200,294}){
   TapExpect(x,397,"Choose your cast");
   Unchanged();
  }
  TapExpect(127,554,"Learn a page");
  TapExpect(273,554,"Choose your cast");
  TapExpect(273,554,"Win the clash");
  TapExpect(273,554,"Land a hit");
  TapExpect(273,554,"Cast");
  Unchanged();
  TapExpect(355,43,"Resume");
  TapExpect(75,HandY,"Cast"); // Dismissing over the queued page cannot toggle it.
  Unchanged();
  TapExpect(355,43,"Resume");
  TapExpect(200,502,"Concede?");
  TapExpect(262,439,"Begin duel");
  if(TestScreenName!="home")throw new Exception("Concede should return to home");
  TapExpect(200,718,"Learn a page");
  TapExpect(127,554,"Begin duel");
  Console.WriteLine("Guide, menu, audio toggle, concede confirmation and preserved choices passed.");
 }
 void CheckCollectionScroll(bool admin){
  void Surface(){
   if(TestScreenName!=(admin?"admin":"deck")||labels.Any(l=>l.text is "Next" or "Previous"))
    throw new Exception("Collection scrolling opened a card or retained old paging controls");
  }
  void Wheel(float distance){
   Point(200,340,.05f);
   LibraryWheel(distance);
   Point(200,340,.85f);
   Surface();
  }
  Point(200,340,.4f);
  if(admin&&!cardTitles.Contains("Moonlight"))throw new Exception("New card was not scrolled into view");
  Wheel(-20);
  if(!cardTitles.Contains("Fireball"))throw new Exception("Cannot return to the first spell");
  LibraryWheel(1);
  Point(200,340,.035f);
  Grab(200,340);
  if(!Drop(200,340))throw new Exception("A touch stopping the glide should not also select a spell");
  Wheel(-20);
  Grab(200,340);
  if(Drop(202,342))throw new Exception("A tiny pointer movement should still allow a card tap");
  Grab(200,405);
  DragTo(200,105);
  if(!Drop(200,105))throw new Exception("Vertical collection drag treated as a tap");
  Point(200,105,.85f);
  Surface();
  if(cardTitles.Contains("Fireball")||!cardTitles.Contains(lib.cards[6].name))
   throw new Exception("Dragging did not expose the third collection row");
  Grab(200,340);
  DragTo(200,230);
  CancelDrag();
  if(Drop(200,230))throw new Exception("Cancelled collection gesture survived release");
  Wheel(20);
  if(!cardTitles.Contains("Moonlight")||cardTitles.Contains("Fireball"))
   throw new Exception("Cannot reach the last spell by wheel");
  if(!admin&&labels.Any(l=>l.text=="Save deck"))
   throw new Exception("Scrolling changed the incomplete deck");
  Console.WriteLine($"{TestScreenName} wheel, drag, cancellation and end-of-list selection passed.");
 }
 void CheckDraw(int count){
  if(drawBacks!=1||counters.Count!=1||counters[0].x!=336||counters[0].count!=count||counters[0].alpha<=0)
   throw new Exception($"Expected one face-down draw and player deck count {count}, got {drawBacks} backs and {string.Join(", ",counters)}");
 }
 void CheckOpening(bool redraw){
  if(TestScreenName!="open"||TestHistory.Count!=0)throw new Exception("Expected a fresh opening deal");
  var hero=TestMatch.player;
  var original=hero.hand.ToArray();
  var deck=hero.deck.ToArray();
  if(original.Length!=3||deck.Length!=10)throw new Exception("Wrong initial deal");
  float start=clock;
  void At(float age)=>Point(-1,-1,start+age-clock);
  At(.4f);
  if(drawBacks!=0||pages.Count!=0||wizards.Count!=2)throw new Exception("Expected the empty board before dealing");
  At(.7f);
  if(drawBacks!=0||counters.Count!=1||counters[0].count!=13)
   throw new Exception("The first draw must start from a full deck");
  for(int i=0;i<3;i++){
   At(.89f+.28f*i);
   CheckDraw(12-i);
   if(!cardTitles.SequenceEqual(original.Take(i).Select(s=>s.card.name)))
    throw new Exception("Opening pages appeared out of order or before turning face up");
  }
  Press(154,756,start+1.98f-clock);
  if(TestScreenName!="open")throw new Exception("Ready accepted input during the opening animation");
  At(2.25f);
  void Focus(int slot){
   var choices=scrolls.Where(s=>s.slot>=2).ToArray();
   if(choices.Length!=3||choices.Count(s=>s.extension==1)!=1||
      !choices.Any(s=>s.slot==slot+2&&s.extension==1))
    throw new Exception($"Quest {slot} did not move to the front");
  }
  Focus(0);
  if(!labels.Any(l=>l.text=="Ready")||!cardTitles.SequenceEqual(original.Select(s=>s.card.name))||
     !hero.hand.SequenceEqual(original)||!hero.deck.SequenceEqual(deck))
   throw new Exception("Opening animation changed the dealt cards or failed to show Ready");
  if(redraw){
   Press(317,101,.05f);
   At(2.8f);
   Focus(1);
   Press(83,101,.05f);
   Point(-1,-1,.5f);
   Focus(0);
   Grab(280,275);
   DragTo(135,275);
   if(!Drop(135,275))throw new Exception("Quest swipe fell through to a tap");
   Point(-1,-1,.5f);
   Focus(1);
   Press(75,575,.05f);
   Press(200,575,.05f);
   Press(200,575,.05f); // Change our mind about the second page.
  }
  int chosen=hero.quests[redraw?1:0];
  Press(154,756,.1f);
  if(TestScreenName!="field"||TestTurn!=1||hero.Quest!=chosen||hero.deck.Count!=9||
     TestMatch.bot.deck.Count!=9||TestMatch.bot.hand.Count!=4||hero.hand.Count!=4||
     !hero.hand.Take(3).SequenceEqual(redraw?original.Skip(1).Append(deck[0]):original))
   throw new Exception("Ready did not keep the selected quest, redraw and draw the fourth page exactly once");
  Point(-1,-1,.26f);
  CheckDraw(9);
  if(redraw){
   Point(-1,-1,.19f);
   CheckDraw(9); // The replaced page goes back into the deck before the normal draw.
  }
  Point(-1,-1,1.4f);
  CheckFan();
 }
 void CheckNextDraw(){
  SetUpCastChoice();
  var hero=TestMatch.player;
  var next=hero.deck[0];
  int count=hero.deck.Count;
  Press(80,TomeY);
  Press(200,610,.45f);
  Press(200,CastY);
  Press(200,CastY,.15f);
  Point(-1,-1,.08f);
  CheckDraw(count-1);
  if(TestTurn!=2||hero.hand.Last()!=next||hero.deck.Count!=count-1)
   throw new Exception("Turn two did not draw the actual top card");
  Point(-1,-1,.45f);
  CheckFan();
  Point(-1,-1,1.1f);
  if(counters.Count!=0||drawBacks!=0||hero.hand.Count!=5)
   throw new Exception("Next-turn draw did not settle once and clear the deck counter");
  hero.deck.Clear();
  SetEnemyPower(1);
  Press(80,TomeY);
  Press(200,610,.45f);
  Press(200,CastY);
  Press(200,CastY,.15f);
  Point(-1,-1,.08f);
  if(TestTurn!=3||hero.hand.Count!=5||drawBacks!=0||counters.Count!=0)
   throw new Exception("Empty deck produced a phantom draw");
  Console.WriteLine("Opening draw sequence, quest selection, redraw, Ready and next-turn deck counters passed.");
 }
 public void Run(){
  artwork=new[]{"hex","fire"};
  Press(281,635); Press(200,754); Press(179,254); Press(200,753);
  Reload();
  if(lib.cards.Count!=21||lib.cards[20].name!="Moonlight")throw new Exception("Create");
  CheckCollectionScroll(true);
  Press(320,430);Press(330,411);Press(330,451);Press(330,504);Press(200,753);
  Reload();
  var custom=lib.cards[20];
  if(custom.potency!=6||custom.effect!=1||custom.alt!=1)throw new Exception("Edit variant");
  Press(38,32);Press(89,640);Press(86,145);
  CheckCollectionScroll(false);
  Press(320,430); Press(183,754);
  Reload();
  if(!lib.deck.Contains(20)||lib.deck.Contains(0)||lib.deck.Count!=13)throw new Exception("Deck");
  var loaded=new Match(lib,23).player;
  var spell=loaded.deck.Concat(loaded.hand).Single(s=>s.card.name=="Moonlight");
  if(spell.card.Value(0)!=6||spell.card.Skill(0)!=1)throw new Exception("Saved spell in match");
  Press(173,567);
  CheckOpening(true);
  CheckField();
  CheckHover();
  CheckQuestControls();
  for(int i=0;i<100&&!Finished;i++){
   CheckEngravings(i==0);
   Press(75,712+PlayerDrop);
   if(i==0&&TestPreparedIndex!=0)throw new Exception("No pending spell for engraving test");
   CheckEngravings(i==0);
   Press(320,TomeY);Press(200,610,.4f);Press(200,CastY);Press(-1,-1);Press(-1,-1);
   CheckLog();
   if(!Finished){
    if(i==0)Press(-1,-1,.1f); // Back restored a full 2.4 seconds, now elapsed.
    else Press(201,777,.01f);
    if(TestScreenName!="field")throw new Exception("Recap did not resume after closing the battle log");
    Point(-1,-1,.65f); // A filter and the turn draw can launch in sequence.
   }
  }
  if(!Finished)throw new Exception("Duel");
  Press(11,180,4);
  if(TestScreenName!="result"||!labels.Any(l=>l.text=="Rematch"))
   throw new Exception("Final result advanced automatically or on a background tap");
  Press(280,763);
  CheckOpening(false);
  if(TestHistory.Count!=0)throw new Exception("Rematch retained battle log entries");
  CheckEngravings(true);
  PopulateTestTomes();
  CheckEngravings();
  Press(75,HandY);
  CheckEngravings();
  Console.WriteLine("Committed spell counts, signed preview slips, hidden rival backs, log and rematch passed.");
  Console.WriteLine("Create, deck swap, and duel via screen controls passed.");
  CheckNextDraw();
  CheckDeliberateCast();
  CheckCastPreview();
  CheckRecapTiming();
  CheckPendingRewards();
  CheckQuestRewards();
  CheckStatChanges();
  CheckSkip();
  CheckReveal();
  CheckBeamStrength();
  CheckDrag();
  CheckLearnedAfterLoss();
  CheckFrostfire();
  CheckEarthDrag();
  CheckMenu();
  CheckLargeHands();
 }
}

// Only compiled into the headless test executable. Avoid relying on a duel
// lasting enough turns to reach the full hand without preparing any spells.
namespace Tome {
 public abstract partial class GameScreen {
  protected void DealOne(Card card){
   game=new Match(lib,28);
   me.hand.Clear();me.hand.Add(new Spell{card=card});
   Next();
  }
  protected bool TestCanPrepare(int c)=>me.Legal(new Move{prepare=TestHandPage,into=c,colour=c},game.turn);
  protected void SetUpCastChoice(){
   game=new Match(new Library(),33);
   me.quests.Clear();pip.quests.Clear();
   me.hand.Clear();
   foreach(int i in new[]{0,5,7,10})me.hand.Add(new Spell{card=lib.cards[i]});
   me.books[0].Add(new Spell{colour=0,card=new Card("Old ember","hex",0,1)});
   me.books[0].Add(new Spell{colour=0,card=new Card("Spark","hex",0,2)});
   Next();
   SetEnemyPower(1);
  }
  protected void SetEnemyPower(int colour)=>enemy=new Move{colour=colour};
  protected void GiveFirstBlood(bool rival,bool complete){
   var side=rival?pip:me;
   side.quests.AddRange(new[]{0,1});
   if(complete)side.step=2;
   if(rival)SetEnemyPower(2);
  }
  protected void SetLethalHealth()=>me.hp=pip.hp=1;
  protected void SetRivalPowerStat(int amount)=>pip.power=amount;
  protected void AddIronStance()=>me.books[1].Add(new Spell{
   colour=1,card=Card.Starter().Single(c=>c.name=="Iron Stance")
  });
  protected void SetUpRewardHit(bool healing){
   var card=Card.Starter().Single(c=>c.name==(healing?"Soothing Rain":"Stoneskin"));
   var spell=new Spell{card=card};
   pip.hand.Add(spell);
   enemy=new Move{prepare=spell,cast=spell,colour=card.colour,into=card.colour};
   pip.Gain(healing?8:3);
   if(!healing){
    pip.quests.Add(1);
    pip.step=2;
    pip.hp=17; // Seven damage leaves Pip at the Trial by Fire threshold.
   }
  }
  protected void QueueOpponentSpell(int colour,Card card=null){
   var spell=new Spell{card=card??new Card("Hidden rival","hex",colour,5)};
   pip.hand.Add(spell);
   enemy=new Move{prepare=spell,into=colour,cast=spell,colour=colour};
  }
  protected Spell TestHandPage=>me.hand[0];
  protected Spell TestRedTop=>me.Top(0);
  protected Spell TestOldestRed=>me.books[0][0];
  protected bool TestLearned(Spell s)=>me.books[0].Contains(s)&&!me.hand.Contains(s);
  protected Move TestMove=>play;
  protected int TestTurn=>game.turn;
  protected Match TestMatch=>game;
  protected int TestDamage=>pip.lost;
  protected string[] TestRuleLines(int effect)=>faceRules[effect];
  protected bool ReadyToCast=>me.Legal(play,game.turn);
  protected void DealTestHand(int count){
   game=new Match(lib,21);
   while(me.hand.Count<count)me.Draw();
   Next();
  }
  protected int TestPreparedIndex=>me.hand.IndexOf(play.prepare);
  protected int RivalHandCount=>pip.hand.Count;
  protected string[] ExpectedFan()=>me.hand.Where(s=>s!=play.prepare).Select(s=>s.card.name).ToArray();
  protected string TestScreenName=>page;
  protected bool TestAbandon=>play.abandon;
  protected void SetPlayerQuestStep(int step)=>me.step=step;
  protected (int quest,int step) TestQuest(int slot){
   var owner=slot==0?me:pip;
   return (owner.Quest,owner.step);
  }
  protected int Learned(bool mine,int colour)=>(mine?me:pip).books[colour].Count;
  protected string[] ExpectedSlip(bool mine,int colour){
   if(mine&&play.prepare!=null&&play.into==colour){
    var page=play.prepare.card;
    return new[]{page.Value(colour).ToString("+0;-0;+0"),page.name};
   }
   var side=mine?me:pip;
   var spell=side.Top(colour);
   if(spell==null)return Array.Empty<string>();
   return new[]{game.Value(side,spell).ToString("+0;-0;+0"),spell.card.name};
  }
  protected void PopulateTestTomes(){
   // Use two depths and distinct modifiers so a stale or queued page cannot
   // accidentally satisfy the assertions for the actual top of a tome.
   foreach(var side in new[]{me,pip})for(int c=0;c<3;c++){
    var book=side.books[c];
    book.Add(new Spell{colour=c,card=new Card("Covered","hex",c,7)});
    var title=(side==me?"My":"Rival")+" spell "+c;
    book.Add(new Spell{colour=c,card=new Card(title,"hex",c,(c-1)*(side==me?3:4))});
   }
  }
  protected System.Collections.Generic.IReadOnlyList<ClashRecord> TestHistory=>game.history;
  protected ClashRecord DisplayedRecord=>page=="journal"?game.history[journalIndex]:game.history.Last();
 }
}

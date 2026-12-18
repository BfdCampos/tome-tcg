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
 readonly System.Collections.Generic.List<(float cx,float y,string text)> labels=new();
 readonly System.Collections.Generic.List<(float x,float y,float w,float h)> pages=new();
 readonly System.Collections.Generic.List<(int x,int count,float alpha)> counters=new();
 readonly System.Collections.Generic.List<(int page,float y,string text)> rules=new();
 readonly System.Collections.Generic.List<string> cardTitles=new();
 readonly System.Collections.Generic.List<float> scrolls=new();
 readonly System.Collections.Generic.List<(bool hero,int colour,float charge,float hurt)> wizards=new();
 readonly System.Collections.Generic.List<(float x,float y,float endX,float endY,int colour,float intensity)> beams=new();
 protected override void Wizard(bool hero,float x,float y,float w,float h,float charge,float release,float hurt,
   int colour,out float tipX,out float tipY){
  wizards.Add((hero,colour,charge,hurt));
  tipX=hero?137:245;
  tipY=hero?333:251;
 }
 protected override void Beam(float x1,float y1,float x2,float y2,int colour,float intensity){
  if(intensity>0)beams.Add((x1,y1,x2,y2,colour,intensity));
 }
 readonly System.Collections.Generic.List<(int c,float cx,float cy,float w,float h,int count)> engravings=new();
 protected override void EngravedTome(int colour,float cx,float cy,float w,float h,float tilt,int count){
  engravings.Add((colour,cx,cy,w,h,count));
  base.EngravedTome(colour,cx,cy,w,h,tilt,count);
 }
 protected override void ScrollPaper(float cx,float cy,float width,float height,float tilt){
  scrolls.Add(width);
  base.ScrollPaper(cx,cy,width,height,tilt);
 }
 readonly System.Collections.Generic.List<(string asset,float w)> pictures=new();
 static readonly JsonSerializerOptions Json=new(){IncludeFields=true};
 string saved;
 protected override void Save(Library data){saved=JsonSerializer.Serialize(data,Json);}
 void Reload(){lib=JsonSerializer.Deserialize<Library>(saved,Json);}
 protected override void Rename(string value,Action<string> apply)=>apply("Moonlight");
 protected override void Sound(int note){}
 protected override void Box(float x,float y,float w,float h,string c,float radius){}
 protected override void SpellPage(string art,int colour,float x,float y,float w,float h){
  if(colour<0||colour>2||string.IsNullOrEmpty(art))throw new Exception("Invalid spell page");
  pages.Add((x,y,w,h));
 }
 protected override void Picture(string asset,float x,float y,float w,float h){
  pictures.Add((asset,w));
 }
 protected override void PageLine(float x,float y,float w,float h,string text,int size,string colour,bool title=false){
  if(title)cardTitles.Add(text);
  else rules.Add((pages.Count-1,y,text));
  base.PageLine(x,y,w,h,text,size,colour,title);
 }
 protected override void Text(float x,float y,float w,float h,string s,int size,string colour,bool title){
  labels.Add((x+w*.5f,y,s));
 }
 protected override void PileNumber(int x,int y,int count,float alpha){
  counters.Add((x,count,alpha));
  base.PileNumber(x,y,count,alpha);
 }
 void Press(float x,float y,float elapsed=2){
  wizards.Clear();beams.Clear();
  labels.Clear();pages.Clear();counters.Clear();rules.Clear();pictures.Clear();cardTitles.Clear();scrolls.Clear();engravings.Clear();
  Frame(x,y,clock+=elapsed);
 }
 // Headless tests start at the Unity adapter boundary, after scaling and
 // subtracting the active screen's inset. Real pointer coordinates are fractional.
 void Point(float x,float y,float elapsed,bool click=false){
  mouseX=x; mouseY=y;
  Press(click?x:-1,click?y:-1,elapsed);
 }
 void CheckHover(){
  bool Lifted()=>pages.Any(p=>p.w>110);
  bool TomePopup()=>pictures.Any(p=>p.asset.StartsWith("open"));
  foreach(var side in new[]{
   (bookX:314.25f,bookY:530.75f,deckX:359.38f,deckY:463.12f,deckLeft:336,cardX:308.25f),
   (bookX:117.4f,bookY:65.5f,deckX:40.87f,deckY:44.13f,deckLeft:18,cardX:75.75f)
  }){
   Point(side.cardX,710.6f,.01f);
   Point(side.cardX,710.6f,.09f);
   float growing=pages.Max(p=>p.w);
   if(growing<=98||growing>=132)throw new Exception("Expected a progressive hand lift");
   Point(side.cardX,710.6f,.12f);
   var raised=pages.Single(p=>p.w>110);
   if(raised.y<591)throw new Exception("Lifted card obscures a tome title slip");
   if(pages.Count!=4||raised.w!=132||raised.h!=166||raised.y>=pages.Where(p=>p.w<=110).Min(p=>p.y)||
      side.cardX<raised.x||side.cardX>raised.x+raised.w)
    throw new Exception("Hover should lift one card in place");
   Point(side.bookX,side.bookY,.01f);
   Point(side.bookX,side.bookY,.035f);
   bool mine=side.bookY>100;
   var covers=engravings.Where(p=>p.c==(mine?2:0)).Select(p=>p.w).OrderBy(w=>w).ToArray();
   if(covers.Length!=2||(mine?covers[1]<=86:covers[0]<=49))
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
   Point(side.cardX,710.6f,.01f);
   Point(side.cardX,710.6f,.3f);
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
    int x=mine?86+114*c:117+83*c,y=mine?530:65;
    Point(x,y,.01f);
    Point(x,y,.40f);
    if(!pictures.Any(p=>p.asset=="open"+c))throw new Exception("Wrong tome on hover");
    Point(-1,-1,.01f);
    Point(-1,-1,.36f);
    if(TomePopup())throw new Exception("Tome did not close after leaving");
   }
  }
  Point(117,65,.05f,true);
  Point(117,65,.40f);
  if(!pictures.Any(p=>p.asset=="open0"))throw new Exception("Pip’s book should open on tap");
  Point(100,140,.01f,true);
  Point(-1,-1,.5f);
  if(TomePopup()||pages.Count!=4)throw new Exception("Outside tap should dismiss the open tome");
  Point(359,463,.01f,true);
  Point(41,44,.10f,true);
  Point(41,44,.10f);
  if(counters.Single().x!=18)throw new Exception("Only the most recently tapped deck should show its count");
  Point(-1,-1,3);
  Console.WriteLine("Fractional pointer, both tome previews, hand inspection and deck taps passed.");
 }
 void CheckField(){
  Press(-1,-1);
  if(counters.Count!=0)throw new Exception("Deck counter shown without tapping");
  if(pages.Count!=4)throw new Exception("Expected four opening hand pages");
  var sorted=pages.OrderBy(p=>p.x).ToArray();
  for(int i=0;i<pages.Count;i++){
   if(i>0&&sorted[i].x>=sorted[i-1].x+sorted[i-1].w)throw new Exception("Expected overlapping hand");
   // Associate each line with the page being drawn, not its overlapping neighbour.
   var lines=rules.Where(t=>t.page==i).ToList();
   if(lines.Count!=3||lines.Any(l=>string.IsNullOrWhiteSpace(l.text))||
      lines.Select(l=>l.y).Distinct().Count()!=3)throw new Exception("Expected three visible lines of spell rules");
  }
  foreach(var t in labels){
   bool inTomeRow=(t.y>=33&&t.y<91)||(t.y>=490&&t.y<575);
   if(Card.Colours.Contains(t.text)||(inTomeRow&&int.TryParse(t.text,out _)))
    throw new Exception("Unexpected permanent field label: "+t.text);
  }
  foreach(var pile in new[]{(x:359,y:463),(x:41,y:44)}){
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
 void CheckLargeHands(){
  foreach(int count in new[]{7,13}){
   DealTestHand(count);
   Point(-1,-1,.3f);
   var slots=pages.OrderBy(p=>p.x).ToArray();
   var names=cardTitles.ToArray();
   if(slots.Length!=count)throw new Exception("Not all hand cards rendered");
   // Sweep both ways, then tap each resting slot even when its card has lifted.
   foreach(int direction in new[]{1,-1}){
    for(int j=0;j<count;j++){
     int i=direction==1?j:count-j-1;
     var slot=slots[i];
     Point(slot.x+slot.w/2,710,.22f);
     if(cardTitles.Last()!=names[i]||pages.Last().w!=132||pages.Last().h!=166||pages.Last().y<591)
      throw new Exception($"Could not browse {names[i]} in a {count}-card hand");
    }
    Point(-1,-1,.25f);
    for(int j=0;j<count;j++){
     int i=direction==1?j:count-j-1;
     var slot=slots[i];
     float x=slot.x+slot.w/2,y=direction==1?710:slot.y+slot.h*.9f;
     Point(x,y,.02f);
     Point(x,y,.25f);
     if(pages.Count!=count||pages.Last().w<=slot.w||pages.Count(p=>p.w>slot.w)!=1)
      throw new Exception($"Did not lift slot {i} of {count}");
     Point(x,y,.02f,true);
     if(TestPreparedIndex!=i)throw new Exception($"Low tap selected {TestPreparedIndex} instead of {i} of {count}");
     // Remove the pointer. The selected card must remain visible on top.
     Point(-1,-1,.25f);
     if(pages.Last().w<=slot.w)throw new Exception("Lost selected card on pointer exit");
     Point(x,710,.02f,true);
     if(TestPreparedIndex!=-1)throw new Exception("Could not unprepare selected page");
     Point(-1,-1,.25f);
    }
   }
  }
  Console.WriteLine("All cards in 7- and 13-card hands lifted, selected and deselected in both directions.");
 }
 void CheckQuestControls(){
  // The scroll overlay must not expose menu actions or allow taps through
  // to a card. Reopening a quest should still have just one action.
  void OpenQuest(bool own){
   Press(own?313:86,own?372:174,.05f);
   Press(-1,-1,.45f);
   if(TestScreenName!="quests")throw new Exception("Compact quest did not open");
   if(scrolls.Count!=2||scrolls.Count(w=>w>300)!=1)throw new Exception("Duplicate quest scroll while reading");
   if(labels.Any(l=>l.text.Contains("Concede",StringComparison.OrdinalIgnoreCase)))
    throw new Exception("Concede should only be in the menu");
   if(labels.Count(l=>l.text.StartsWith("Abandon"))!=(own?1:0))
    throw new Exception("Unexpected quest action count");
  }
  void ExpectField(bool pending){
   Press(-1,-1,.45f);
   if(TestScreenName!="field"||TestAbandon!=pending||TestPreparedIndex!=-1)
    throw new Exception("Quest overlay left the wrong pending move");
  }
  OpenQuest(false);
  Press(40,100);
  ExpectField(false);
  OpenQuest(true);
  Press(40,100);
  ExpectField(false);
  OpenQuest(true);
  Press(200,598);
  Press(134,625);
  Press(-1,-1);
  if(TestScreenName!="quests"||!labels.Any(l=>l.text=="Abandon quest"))throw new Exception("Keep should cancel abandon");
  Press(40,100);
  ExpectField(false);
  Press(75,710);
  if(TestPreparedIndex!=0)throw new Exception("Failed to prepare before quest change");
  OpenQuest(true);
  Press(200,598);
  Press(263,625);
  ExpectField(true);
  Press(313,372);
  Press(200,598,.45f);
  ExpectField(false);
  Console.WriteLine("Compact quest inspection, dismissal and abandon controls passed.");
 }
 void CheckEngravings(bool empty=false){
  Point(-1,-1,.45f);
  if(engravings.Count!=6)throw new Exception("Expected one engraving on each closed tome");
  if(pictures.Count(p=>p.asset=="slip")!=engravings.Count(t=>t.count>0))
   throw new Exception("Only learned tomes should have paper title slips");
  foreach(bool mine in new[]{true,false})for(int c=0;c<3;c++){
   int x=mine?86+114*c:117+83*c,y=mine?530:65;
   var cover=engravings.Single(t=>t.cx==x&&t.cy==y&&t.c==c);
   if(mine&&(cover.w!=86||cover.h!=79))throw new Exception("Incorrect player tome dimensions");
   if(cover.count!=Learned(mine,c)||empty&&cover.count!=0)
    throw new Exception($"Incorrect learned count on {(mine?"player":"Pip")} tome {c}");
   int topY=mine?568:86;
   var text=labels.Where(t=>Math.Abs(t.cx-x)<(mine?52:40)&&t.y>=topY&&t.y<(mine?591:104))
                  .OrderBy(t=>t.cx).Select(t=>t.text);
   if(!text.SequenceEqual(ExpectedSlip(mine,c)))
    throw new Exception($"Unexpected {(mine?"player":"Pip")} tome {c} title or modifier: {string.Join(", ",text)}");
  }
 }
 void CheckLog(){
  bool Has(string label)=>labels.Any(l=>l.text==label);
  Press(-1,-1);
  if(!Has("Log")||!Has("You")||!Has("Pip"))throw new Exception("Missing spell recap");
  Press(200,710);
  Press(-1,-1);
  if(!Has("Close")||Has("Log")||!Has(TestEvents[0]))throw new Exception("Log did not open");
  for(int i=5;i<TestEvents.Count;i+=5){
   Press(310,658);
   Press(-1,-1);
   if(!Has(TestEvents[i]))throw new Exception("Log did not page forward");
  }
  Press(200,710);
  Press(-1,-1);
  if(!Has("Log")||Has("Close")||!Has("You")||!Has("Pip"))throw new Exception("Recap did not return");
 }
 void CheckDeliberateCast(){
  void RequireNoAttack(){
   if(TestMove.prepare!=TestHandPage||TestMove.into!=0||TestMove.colour!=-1||
      TestMove.cast!=null||ReadyToCast||TestTurn!=1)
    throw new Exception("Learning a page must not choose an attack");
  }
  void QueueFirst(){
   SetUpCastChoice();
   Point(-1,-1,.5f);
   var rest=cardTitles.Zip(pages).ToDictionary(item=>item.First,item=>item.Second);
   Point(75,710,.1f,true);
   Point(-1,-1,.4f);
   RequireNoAttack();
   if(Learned(true,0)!=2||labels.Any(l=>l.text=="Cast"))
    throw new Exception("Preparing a page committed or enabled a cast");
   foreach(var (name,position) in cardTitles.Zip(pages)){
    if(name!=TestHandPage.card.name&&rest[name]!=position)
     throw new Exception("Preparing a card shifted "+name);
   }
   Press(200,790);
   if(TestScreenName!="field")throw new Exception("Cast tap advanced before choosing a tome");
   RequireNoAttack();
  }
  void Open(int colour){
   Press(86+114*colour,530);
   Press(-1,-1,.45f);
   if(TestScreenName!="book")throw new Exception("Tome did not open for cast choice");
   RequireNoAttack();
  }
  void Commit(int colour,Spell choice,int damage){
   Press(-1,-1,.45f);
   if(TestMove.prepare!=TestHandPage||TestMove.into!=0||TestMove.colour!=colour||
      TestMove.cast!=choice||!ReadyToCast||TestTurn!=1||!labels.Any(l=>l.text=="Cast"))
    throw new Exception("Explicit cast choice did not preserve the queued page");
   var queued=TestHandPage;
   Press(200,790);
   if(TestScreenName!="clash"||TestTurn!=2||TestDamage!=damage||Learned(true,0)!=3||
      !TestLearned(queued)||TestRedTop!=(choice??queued))
    throw new Exception("Learning and chosen attack did not resolve together");
  }
  QueueFirst();
  Open(0);
  Press(110,340); // Deliberately cast the new page.
  Commit(0,TestHandPage,15);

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
  Press(274,510); // Turn the page and pick the oldest learned spell.
  Press(110,340);
  Commit(0,TestOldestRed,11);

  QueueFirst();
  Open(2);
  SetEnemyPower(0);
  Press(200,610); // Learn red, attack with blue power only.
  Commit(2,null,10);

  // A former attack cannot silently survive a revised learn choice, even
  // when the two spells could occupy the same tome.
  foreach(bool power in new[]{false,true}){
   QueueFirst();
   Open(power?2:0);
   if(power)Press(200,610);else Press(110,340);
   if(!ReadyToCast)throw new Exception("Should be ready before changing the page");
   Press(164,710);
   Press(-1,-1,.3f);
   if(TestPreparedIndex!=1||TestMove.colour!=-1||TestMove.cast!=null||ReadyToCast||
      labels.Any(l=>l.text=="Cast"))throw new Exception("Revising learn retained an earlier attack");
   Press(200,790);
   if(TestTurn!=1||TestScreenName!="field")throw new Exception("Stale attack committed");
  }
  Console.WriteLine("Learning alone, stable fan, explicit casts, cross-colour power and attack reset passed.");
 }
 void CheckReveal(){
  // Run a red attack against green, blue and red to cover both push
  // directions and a tie. Synthetic staff positions stay fixed between frames.
  foreach(int opponent in new[]{1,2,0}){
   SetUpCastChoice();
   QueueOpponentSpell(opponent);
   Press(75,710);
   Press(86,530);
   Press(110,340,.45f);
   Press(200,790);
   float start=clock;
   void At(float age){
    Press(-1,-1,start+age-clock);
    if(age<2.2f&&TestScreenName!="clash")throw new Exception("Premature result transition");
    if(age<1.6f){
     if(labels.Count(l=>l.text=="80 / 80")!=2||wizards.Any(w=>w.hurt>0)||labels.Any(l=>l.text.EndsWith(" HP")||
        l.text.Contains("/ 80")&&l.text!="80 / 80"))throw new Exception($"Damage leaked at {age}s");
    }
   }
   foreach(float age in new[]{.01f,.36f,.71f}){
    At(age);
    if(beams.Count!=0||wizards.Count!=2||wizards.Any(w=>w.colour!=-1)||
       pages.Count>0||pictures.Any(p=>p.asset.StartsWith("tome"))||
       labels.Any(l=>l.text.Contains("Fireball")||l.text.Contains("Hidden rival")||
         Card.Colours.Any(c=>l.text.Contains(c,StringComparison.OrdinalIgnoreCase))||
         new[]{"Tie","Win","Won","Lost","Victory","Defeat","Draw"}.Any(word=>l.text.Contains(word,StringComparison.OrdinalIgnoreCase))))
     throw new Exception($"Charge revealed a choice or outcome at {age}s");
   }
   if(wizards.Any(w=>w.charge<=0))throw new Exception("No visible charge before release");
   At(.81f);
   if(beams.Count!=2||!beams.Any(b=>b.colour==0&&b.x==137&&b.y==333)||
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
   At(1.74f);
   foreach(var w in wizards){
    bool struck=opponent==0||w.hero==(opponent==2);
    if((w.hurt>0)!=struck)throw new Exception("Incorrect wizard impact reaction");
   }
   At(1.99f);
   if(labels.Count(l=>l.text==(opponent==0?"79 / 80":"65 / 80"))!=(opponent==0?2:1))
    throw new Exception("Wrong visible health after impact");
   At(2.19f);
   At(2.21f);
   if(TestScreenName!="result")throw new Exception("Missing result after reveal");
  }
  Console.WriteLine("Neutral charge, beam release, standoff, impact and result timing passed.");
 }
 void CheckBeamStrength(){
  float previous=0;
  foreach(int rivalPower in new[]{10,20,30}){
   SetUpCastChoice();
   SetRivalPowerStat(rivalPower);
   Press(86,530);
   Press(200,610,.45f); // Red against green, both power-only.
   Press(200,790);
   Press(-1,-1,1.10f); // Same contact frame, before the winning push.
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
 void CheckDrag(){
  void Drag(float x,float y,float endX,float endY,bool consumed){
   Grab(x,y);
   DragTo(endX,endY);
   if(Drop(endX,endY)!=consumed)throw new Exception($"Drag from {x},{y} to {endX},{endY} consumed incorrectly");
   Point(-1,-1,.3f);
  }
  void QueueOnly(int slot,int colour){
   if(TestPreparedIndex!=slot||TestMove.into!=colour||TestMove.colour!=-1||
      TestMove.cast!=null||ReadyToCast||TestTurn!=1||TestScreenName!="field"||
      labels.Any(l=>l.text=="Cast"))
    throw new Exception("Drag must only queue learning in the dropped colour");
  }
  SetUpCastChoice();
  Point(-1,-1,.3f);
  Drag(86,530,314,530,false);  // No board-originated drag.
  Drag(75,710,78,713,false);   // Under six pixels stays a tap.
  Drag(75,710,200,530,true);   // Fireball cannot be learned in green.
  Drag(75,710,210,300,true);   // Dropped on empty ground.
  var resting=pages.ToArray();
  Grab(75,710);
  DragTo(86,530);
  Point(86,530,.08f);
  if(pages.Count!=4||pages.Last().w!=132||pages.Last().y>=530)
   throw new Exception("Dragging should move a single enlarged page");
  if(!Drop(200,530))throw new Exception("Release outside the matching tome should consume the drag");
  Point(-1,-1,.09f);
  if(pages.Count!=4||pages.Last().y<=530||pages.Last().y>=resting[0].y)
   throw new Exception("Invalid drop did not animate back to the hand");
  Point(-1,-1,.2f);
  if(!pages.SequenceEqual(resting)||TestPreparedIndex!=-1)throw new Exception("Invalid drop left a page displaced");
  Grab(75,710);
  DragTo(86,530);
  CancelDrag();
  if(Drop(86,530)||TestPreparedIndex!=-1||TestMove.colour!=-1||ReadyToCast)
   throw new Exception("Cancelled or invalid drag changed the move");
  Drag(75,710,86,530,true);
  QueueOnly(0,0);
  Drag(164,710,314,530,true); // Frostfire Bolt can be learned in either tome.
  QueueOnly(1,2);
  Drag(164,710,86,530,true);
  QueueOnly(1,0);
  Press(314,530);
  Press(200,610,.4f);
  if(!ReadyToCast)throw new Exception("Missing explicit power choice after dragging");
  Drag(75,710,200,530,true);
  Drag(75,710,200,790,true); // Dragging over Cast cannot commit a turn.
  Drag(86,530,200,790,false);
  if(TestPreparedIndex!=1||TestMove.into!=0||TestMove.colour!=2||TestMove.cast!=null||
     !ReadyToCast||TestTurn!=1||TestScreenName!="field")
   throw new Exception("Invalid drop erased or committed prior attack");
  Drag(75,710,86,530,true);
  QueueOnly(0,0);
  Console.WriteLine("Tap threshold, cancelled and invalid drags, dual-colour drops and attack safety passed.");
 }
 void CheckMenu(){
  void TapExpect(int x,int y,string caption){
   Press(x,y,.1f);
   Press(-1,-1,.35f);
   if(!labels.Any(l=>l.text==caption))throw new Exception("Missing menu caption: "+caption);
  }
  SetUpCastChoice();
  Press(75,710);
  Press(314,530);
  Press(200,610,.4f);
  void Unchanged(){
   if(TestTurn!=1||TestMove.prepare!=TestHandPage||TestMove.colour!=2||
      TestMove.cast!=null||Learned(true,0)!=2||!ReadyToCast)
    throw new Exception("Menu or guide changed pending choices");
  }
  TapExpect(355,43,"Resume");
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
  TapExpect(75,710,"Cast"); // Dismissing over the queued page cannot toggle it.
  Unchanged();
  TapExpect(355,43,"Resume");
  TapExpect(200,502,"Concede?");
  TapExpect(262,439,"Duel Pip");
  if(TestScreenName!="home")throw new Exception("Concede should return to home");
  TapExpect(200,718,"Learn a page");
  TapExpect(127,554,"Duel Pip");
  Console.WriteLine("Guide, menu, audio toggle, concede confirmation and preserved choices passed.");
 }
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
  CheckField();
  CheckHover();
  CheckQuestControls();
  for(int i=0;i<100&&!Finished;i++){
   CheckEngravings(i==0);
   Press(75,712);
   if(i==0&&TestPreparedIndex!=0)throw new Exception("No pending spell for engraving test");
   CheckEngravings(i==0);
   Press(314,530);Press(200,610,.4f);Press(200,790);Press(-1,-1);Press(-1,-1);
   CheckLog();
   if(!Finished)Press(201,777);
  }
  if(!Finished)throw new Exception("Duel");
  Press(280,790);
  Press(154,756);
  CheckEngravings(true);
  PopulateTestTomes();
  CheckEngravings();
  Press(75,710);
  CheckEngravings();
  Console.WriteLine("Learned spell counts, signed top spell slips, pending exclusion, log and rematch passed.");
  Console.WriteLine("Create, deck swap, and duel via screen controls passed.");
  CheckDeliberateCast();
  CheckReveal();
  CheckBeamStrength();
  CheckDrag();
  CheckMenu();
  CheckLargeHands();
 }
}

// Only compiled into the headless test executable. Avoid relying on a duel
// lasting enough turns to reach the full hand without preparing any spells.
namespace Tome {
 public abstract partial class GameScreen {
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
  protected void SetRivalPowerStat(int amount)=>pip.power=amount;
  protected void QueueOpponentSpell(int colour){
   var spell=new Spell{card=new Card("Hidden rival","hex",colour,5)};
   pip.hand.Add(spell);
   enemy=new Move{prepare=spell,into=colour,cast=spell,colour=colour};
  }
  protected Spell TestHandPage=>me.hand[0];
  protected Spell TestRedTop=>me.Top(0);
  protected Spell TestOldestRed=>me.books[0][0];
  protected bool TestLearned(Spell s)=>me.books[0].Contains(s)&&!me.hand.Contains(s);
  protected Move TestMove=>play;
  protected int TestTurn=>game.turn;
  protected int TestDamage=>pip.lost;
  protected bool ReadyToCast=>me.Legal(play,game.turn);
  protected void DealTestHand(int count){
   game=new Match(lib,21);
   while(me.hand.Count<count)me.Draw();
   Next();
  }
  protected int TestPreparedIndex=>me.hand.IndexOf(play.prepare);
  protected string TestScreenName=>page;
  protected bool TestAbandon=>play.abandon;
  protected int Learned(bool mine,int colour)=>(mine?me:pip).books[colour].Count;
  protected string[] ExpectedSlip(bool mine,int colour){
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
  protected System.Collections.Generic.IReadOnlyList<string> TestEvents=>game.events;
 }
}

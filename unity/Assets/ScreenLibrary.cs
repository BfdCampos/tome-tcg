using System;
using System.Collections.Generic;
using System.Linq;
using static Tome.Card;

namespace Tome {
public abstract partial class GameScreen {
 protected string[] artwork;
 List<int> draft;
 PageFinish draftFinish;
 bool pickingSleeve;
 int editId,previous,inspected,profile;
 Card edit;
 const int SheetSize=6;
 const string Sepia="48281B",Brown="74462B";
 static readonly string[] schools={"","Pyromancer","Cryomancer","Geomancer","Airomancer","Hydromancer","Somomancer","Astromancer","Pyro / Cryo"};

 void OpenList(bool admin){
  draft=new List<int>(lib.deck);
  draftFinish=lib.finish;
  pickingSleeve=false;
  inspected=0;
  Go(admin?"admin":"deck");
 }

 void LibraryHeader(string title,Action leave,int colour){
  Picture("dark",84,6,236,58);
  T(103,11,198,47,title,23,Gold,true);
  Button(5,14,80,44,"Back",leave);
  if(page=="deck"){
   if(pickingSleeve)return;
   bool over=mouseX>=322&&mouseX<396&&mouseY>=3&&mouseY<69;
   Picture("shadow",335,28,48,26);
   if(over)Picture("glow",321,-9,76,73);
   PageStack(draftFinish,342,over?0:3,33,46);
   T(322,47,74,20,"Sleeves",13,over?Gold:Paper,true);
   Tap(322,3,74,66,()=>pickingSleeve=true);
  }
  else if(colour<0)Picture("plainPage",333,7,43,55);
  else Picture("tome"+colour,328,6,57,57);
 }

 void Sleeves(){
  LibraryHeader("Deck sleeves",()=>pickingSleeve=false,0);
  T(16,163,368,46,"Choose a finish",27,Gold,true);
  T(18,211,364,30,"Tap a stack to dress your pages.",17,Paper);
  for(int i=0;i<3;i++){
   var finish=(PageFinish)i;
   int cx=76+i*124;
   bool current=finish==draftFinish;
   bool hover=Math.Abs(mouseX-cx)<60&&mouseY>=258&&mouseY<488;
   int y=278-(current?10:0)-(hover?5:0);
   if(current||hover)Picture("glow",cx-94,y-27,188,212);
   Picture("shadow",cx-62,y+111,124,58);
   PageStack(finish,cx-54,y,108,152);
   Action choose=()=>{draftFinish=finish;pickingSleeve=false;};
   Tap(cx-60,258,120,230,choose);
   Button(cx-58,440,116,46,finish.ToString(),choose,current,17);
  }
  Picture("scroll",25,541,350,142);
  T(62,577,276,27,draftFinish+" selected",18,Sepia,true);
  T(58,604,284,26,"Save your deck to keep this finish.",15,Brown);
 }

 void Collection(){
  if(pickingSleeve){Sleeves();return;}
  bool admin=page=="admin";
  int first=offset*SheetSize,count=(lib.cards.Count+SheetSize-1)/SheetSize;
  if(inspected<first||inspected>=first+SheetSize)inspected=first;
  var focus=lib.cards[inspected];
  LibraryHeader(admin?"Card atelier":"My deck",()=>Go("home"),focus.colourless?-1:focus.colour);
  T(9,65,382,30,admin?"Tap a spell to edit its page":draft.Count+" / 13 spells    ·    Tap to add or remove",16,Paper);
  for(int i=0;i<SheetSize&&first+i<lib.cards.Count;i++){
   int id=first+i;
   var d=lib.cards[id];
   bool added=draft.Contains(id),current=inspected==id;
   int x=14+i%3*126,y=107+i/3*192;
   if(current)y-=5;
   Tile(d,x,y,120,149,current);
   Picture(!admin&&added?"gold":"dark",x+1,y+145,118,37);
   T(x+12,y+147,96,31,admin?"Edit":added?"In deck":"+ Add",14,!admin&&added?Sepia:Paper,true);
   Tap(x,y,120,182,()=>{
    inspected=id;
    if(admin)BeginEdit(id);
    else if(added)draft.Remove(id);
    else draft.Add(id);
   });
  }

  // The last touched page stays legible even after removing it from the deck.
  Picture("scroll",1,484,398,176);
  int countVariants=BookmarkCount(focus);
  bool triple=countVariants==3;
  T(48,515,304,29,triple&&!string.IsNullOrEmpty(focus.school)?focus.name+" · "+focus.school:focus.name,21,Sepia,true);
  if(!triple&&!string.IsNullOrEmpty(focus.school))T(52,543,296,19,focus.school,13,Brown);
  int line=triple?543:countVariants==2?563:572;
  if(focus.colourless)DescribeVariant(focus,focus.FirstColour,line);
  else for(int c=0;c<3;c++){
   if(!focus.CanLearn(c))continue;
   DescribeVariant(focus,c,line);
   line+=22;
  }
  if(offset>0)Button(9,665,122,45,"Previous",()=>offset--);
  if(offset+1<count)Button(269,665,122,45,"Next",()=>offset++);
  T(134,666,132,42,"Page "+(offset+1)+" / "+count,16,Paper,true);
  if(admin)Bottom("Create spell",()=>BeginEdit(-1));
  else if(draft.Count==13)Bottom("Save deck",()=>{lib.deck=draft;lib.finish=draftFinish;Save(lib);Go("home");});
  else {
   int needed=13-draft.Count;
   string message=(needed>0?"Add ":"Remove ")+Math.Abs(needed)+(Math.Abs(needed)==1?" spell":" spells")+" to save";
   Picture("dark",30,729,340,56);
   T(50,730,300,50,message,17,Gold,true);
  }
 }
 void DescribeVariant(Card card,int colour,int y){
  string line=(card.colourless?"Any tome":Colours[colour])+" "+Plus(card.Value(colour))+"   ·   "+Effects[card.Skill(colour)];
  T(46,y,y>582?252:308,22,line,14,card.colourless?NeutralTone:tone[colour]);
 }

 void BeginEdit(int id){
  previous=offset;
  editId=id;
  profile=0;
  edit=id<0?new Card("New spell "+(lib.cards.Count+1),artwork[0],0,5):lib.cards[id].Copy();
  Go("edit");
 }
 void ReturnToAtelier(){
  Go("admin");
  offset=previous;
 }
 static int Step(int v,int by,int count)=>(v+by+count)%count;
 void InkControl(int y,string label,Action<int> change,string colour=Sepia){
  T(75,y,250,44,label,15,colour);
  T(33,y,45,44,"<",23,Brown,true);
  T(322,y,45,44,">",23,Brown,true);
  Tap(25,y,175,44,()=>change(-1));
  Tap(200,y,175,44,()=>change(1));
  Box(59,y+43,282,1,"52734420",0);
 }
 void ArtOption(int x,int direction){
  int index=Step(Array.IndexOf(artwork,edit.art),direction,artwork.Length);
  SpellPage(artwork[index],edit.FirstColour,edit.BookmarkMask,x+9,87,83,111);
  Button(x,175,101,40,direction<0?"Prev art":"Next art",()=>edit.art=artwork[index],false,13);
 }
 static int BookmarkCount(Card card)=>card.colourless?0:card.third>=0?3:card.alt>=0?2:1;
 int ProfileColour(int index)=>index==0?edit.FirstColour:index==1?edit.alt:edit.third;
 void ResizeBookmarks(int count){
  if(count<0||count>3)return;
  edit.colourless=count==0;
  if(count<3)edit.third=-1;
  if(count<2)edit.alt=-1;
  if(count==2&&edit.alt<0)edit.alt=(edit.colour+1)%3;
  if(count==3)edit.third=3-edit.colour-edit.alt;
  profile=Math.Max(0,count-1);
 }
 void ShiftBookmark(int direction){
  int next=ProfileColour(profile);
  for(int i=0;i<3;i++){
   next=Step(next,direction,3);
   if(!edit.CanLearn(next))break;
  }
  if(edit.CanLearn(next))return;
  if(profile==0)edit.colour=next;
  else edit.alt=next;
 }
 void ProfileControls(){
  int count=BookmarkCount(edit),c=ProfileColour(profile);
  if(count==0||count==3)
   T(48,351,304,44,count==0?"Colourless · Any tome":Colours[c]+" spell",17,count==0?NeutralTone:tone[c],true);
  else InkControl(351,"Colour   ·   "+Colours[c],ShiftBookmark,tone[c]);
  InkControl(395,"Potency   "+Plus(edit.Value(c)),n=>{
   int v=Math.Max(-10,Math.Min(30,edit.Value(c)+n));
   if(profile==0)edit.potency=v;
   else if(profile==1)edit.altPower=v;
   else edit.thirdPower=v;
  });
  InkControl(439,Effects[edit.Skill(c)],n=>{
   int effect=Step(edit.Skill(c),n,Effects.Length);
   if(profile==0)edit.effect=effect;
   else if(profile==1)edit.altEffect=effect;
   else edit.thirdEffect=effect;
  });
  InkControl(483,"Bookmarks   ·   "+count,n=>ResizeBookmarks(count+n));
  if(count<2){
   T(40,548,320,30,count==0?"One effect in every tome.":"Add a bookmark for a second colour.",15,Brown,true);
   return;
  }
  // Display RGB order without rearranging the saved potency/effect slots.
  int x=200-(count-1)*50;
  for(int colour=0;colour<3;colour++){
   if(!edit.CanLearn(colour))continue;
   int slot=colour==edit.colour?0:colour==edit.alt?1:2;
   Button(x-49,541,98,46,Colours[colour],()=>profile=slot,slot==profile,15);
   x+=100;
  }
  T(40,594,320,26,"Select a colour to edit its spell.",14,Brown);
 }
 void Edit(){
  LibraryHeader(editId<0?"Create spell":"Edit spell",ReturnToAtelier,edit.colourless?-1:ProfileColour(profile));
  ArtOption(15,-1);
  ArtOption(284,1);
  Tile(edit,138,68,124,151,false,ProfileColour(profile));
  Button(37,224,326,48,"Rename   ·   "+edit.name,()=>Rename(edit.name,s=>edit.name=s.Trim()));
  Picture("plainPage",10,275,380,410);
  InkControl(307,"School   ·   "+(edit.school==""?"None":edit.school),n=>edit.school=schools[Step(Array.IndexOf(schools,edit.school),n,schools.Length)]);
  ProfileControls();
  bool valid=edit.name.Length>0&&!lib.cards.Where((d,i)=>i!=editId).Any(d=>string.Equals(d.name,edit.name,StringComparison.OrdinalIgnoreCase));
  T(20,684,360,34,valid?"Changes apply to future duels":"Choose a unique spell name",15,Paper);
  if(valid)Bottom("Save spell",()=>{
   if(editId<0){
    inspected=lib.cards.Count;
    previous=inspected/SheetSize;
    lib.cards.Add(edit);
   }else lib.cards[editId]=edit;
   Save(lib);
   ReturnToAtelier();
  });
 }
}
}

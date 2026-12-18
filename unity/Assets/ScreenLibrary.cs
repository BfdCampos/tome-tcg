using System;
using System.Collections.Generic;
using System.Linq;
using static Tome.Card;

namespace Tome {
public abstract partial class GameScreen {
 protected string[] artwork;
 List<int> draft;
 int editId,previous,inspected;
 Card edit;
 const int SheetSize=6;
 const string Sepia="48281B",Brown="74462B";
 static readonly string[] schools={"","Pyromancer","Cryomancer","Geomancer","Airomancer","Hydromancer","Somomancer","Astromancer","Pyro / Cryo"};

 void OpenList(bool admin){
  draft=new List<int>(lib.deck);
  inspected=0;
  Go(admin?"admin":"deck");
 }

 void LibraryHeader(string title,Action leave,int colour){
  Picture("arena",0,0,400,800);
  Box(0,0,400,800,"9B151322",0);
  Picture("dark",84,6,236,58);
  T(103,11,198,47,title,23,Gold,true);
  Button(5,14,80,44,"Back",leave);
  Picture("tome"+colour,328,6,57,57);
 }

 void Collection(){
  bool admin=page=="admin";
  int first=offset*SheetSize,count=(lib.cards.Count+SheetSize-1)/SheetSize;
  if(inspected<first||inspected>=first+SheetSize)inspected=first;
  var focus=lib.cards[inspected];
  LibraryHeader(admin?"Card atelier":"My deck",()=>Go("home"),focus.colour);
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
  T(48,515,304,29,focus.name,21,Sepia,true);
  if(!string.IsNullOrEmpty(focus.school))T(52,543,296,19,focus.school,13,Brown);
  int line=focus.alt>=0?563:572;
  DescribeVariant(focus,focus.colour,line);
  if(focus.alt>=0)DescribeVariant(focus,focus.alt,line+23);
  if(offset>0)Button(9,665,122,45,"Previous",()=>offset--);
  if(offset+1<count)Button(269,665,122,45,"Next",()=>offset++);
  T(134,666,132,42,"Page "+(offset+1)+" / "+count,16,Paper,true);
  if(admin)Bottom("Create spell",()=>BeginEdit(-1));
  else if(draft.Count==13)Bottom("Save deck",()=>{lib.deck=draft;Save(lib);Go("home");});
  else {
   int needed=13-draft.Count;
   string message=(needed>0?"Add ":"Remove ")+Math.Abs(needed)+(Math.Abs(needed)==1?" spell":" spells")+" to save";
   Picture("dark",30,729,340,56);
   T(50,730,300,50,message,17,Gold,true);
  }
 }
 void DescribeVariant(Card card,int colour,int y){
  string line=Colours[colour]+" "+Plus(card.Value(colour))+"   ·   "+Effects[card.Skill(colour)];
  T(46,y,308,23,line,14,tone[colour]);
 }

 void BeginEdit(int id){
  previous=offset;
  editId=id;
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
  Picture("page0",x+9,92,83,87);
  Picture(artwork[index],x+18,102,65,65);
  Button(x,175,101,40,direction<0?"Prev art":"Next art",()=>edit.art=artwork[index],false,13);
 }
 void Edit(){
  LibraryHeader(editId<0?"Create spell":"Edit spell",ReturnToAtelier,edit.colour);
  ArtOption(15,-1);
  ArtOption(284,1);
  Tile(edit,138,68,124,151,false);
  Button(37,224,326,48,"Rename   ·   "+edit.name,()=>Rename(edit.name,s=>edit.name=s.Trim()));
  Picture("page0",10,275,380,410);
  InkControl(307,"School   ·   "+(edit.school==""?"None":edit.school),n=>edit.school=schools[Step(Array.IndexOf(schools,edit.school),n,schools.Length)]);
  InkControl(351,"Primary   ·   "+Colours[edit.colour],n=>{
   edit.colour=Step(edit.colour,n,3);
   if(edit.alt==edit.colour)edit.alt=-1;
  },tone[edit.colour]);
  InkControl(395,"Potency   "+Plus(edit.potency),n=>edit.potency=Math.Max(-10,Math.Min(30,edit.potency+n)));
  InkControl(439,Effects[edit.effect],n=>edit.effect=Step(edit.effect,n,Effects.Length));
  InkControl(483,"Secondary   ·   "+(edit.alt<0?"None":Colours[edit.alt]),n=>{
   do{edit.alt=Step(edit.alt+1,n,4)-1;}while(edit.alt==edit.colour);
  },edit.alt<0?Sepia:tone[edit.alt]);
  if(edit.alt>=0){
   InkControl(527,"Potency   "+Plus(edit.altPower),n=>edit.altPower=Math.Max(-10,Math.Min(30,edit.altPower+n)));
   InkControl(571,Effects[edit.altEffect],n=>edit.altEffect=Step(edit.altEffect,n,Effects.Length));
  }else{
   T(47,552,306,26,"Add a second colour to give this page",14,Brown,true);
   T(47,576,306,26,"another way to cast.",14,Brown,true);
  }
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

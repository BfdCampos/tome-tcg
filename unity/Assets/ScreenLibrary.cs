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
 int editId,inspected,profile;
 Card edit;
 const int GridTop=98,GridHeight=442,RowHeight=192;
 float gridY,gridTarget,gridTime,dragStartY,dragStartX,scrollStart,lastScrollTime,lastScrollY,scrollSpeed;
 bool gridHeld,gridMoved,stopGlide;
 bool InLibrary=>(page=="deck"||page=="admin")&&!pickingSleeve;
 int GridLimit=>Math.Max(0,(lib.cards.Count+2)/3*RowHeight+2-GridHeight);
 float LimitGrid(float y)=>Math.Max(0,Math.Min(GridLimit,y));
 protected virtual void LibraryClip(bool active,float y,float h){}

 void StepGrid(){
  float dt=Math.Max(0,time-gridTime);
  gridTime=time;
  if(gridHeld)return;
  gridY+=(gridTarget-gridY)*(1-(float)Math.Exp(-13*dt));
  if(Math.Abs(gridTarget-gridY)<.35f)gridY=gridTarget;
 }
 public void LibraryWheel(float delta){
  if(!InLibrary||gridHeld)return;
  gridTarget=LimitGrid(gridTarget+delta*RowHeight);
 }
 bool LibraryGrab(float x,float y){
  if(!InLibrary||x<0||x>=400||y<GridTop||y>=GridTop+GridHeight)return false;
  gridHeld=true;
  gridMoved=false;
  stopGlide=Math.Abs(gridTarget-gridY)>6;
  gridTarget=scrollStart=gridY;
  dragStartX=x;
  lastScrollY=dragStartY=y;
  lastScrollTime=time;
  scrollSpeed=0;
  return true;
 }
 bool LibraryDrag(float x,float y){
  if(!gridHeld)return false;
  if(!gridMoved&&Math.Abs(y-dragStartY)<9&&Math.Abs(x-dragStartX)<9)return true;
  gridMoved=true;
  gridY=gridTarget=LimitGrid(scrollStart+dragStartY-y);
  float dt=time-lastScrollTime;
  if(dt>0){
   float speed=Math.Max(-2600,Math.Min(2600,(lastScrollY-y)/dt));
   scrollSpeed+=(speed-scrollSpeed)*(1-(float)Math.Exp(-28*dt));
   lastScrollY=y;
   lastScrollTime=time;
  }
  return true;
 }
 bool LibraryDrop(float x,float y){
  if(!LibraryDrag(x,y))return false;
  gridHeld=false;
  if(gridMoved)gridTarget=LimitGrid(gridY+scrollSpeed*.14f);
  return gridMoved||stopGlide;
 }
 void CancelLibraryDrag(){
  gridHeld=false;
  gridTarget=gridY;
 }
 const string Sepia="48281B",Brown="74462B";
 static readonly string[] schools={"","Pyromancer","Cryomancer","Geomancer","Airomancer","Hydromancer","Somomancer","Astromancer","Pyro / Cryo"};

 void OpenList(bool admin){
  draft=new List<int>(lib.deck);
  draftFinish=lib.finish;
  pickingSleeve=false;
  gridY=0;
  CancelLibraryDrag();
  gridTime=time;
  inspected=0;
  Go(admin?"admin":"deck");
 }

 void LibraryHeader(string title,Action leave,int colour){
  if(!PrintedControl(84,6,236,58,title,false,23)){
   Picture("dark",84,6,236,58);
   T(103,11,198,47,title,23,Gold,true);
  }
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
  StepGrid();
  var focus=lib.cards[inspected];
  LibraryHeader(admin?"Card atelier":"My deck",()=>Go("home"),focus.colourless?-1:focus.colour);
  T(9,65,382,30,admin?"Tap a spell to edit its page":draft.Count+" / 13 spells    ·    Tap to add or remove",16,Paper);
  LibraryClip(true,GridTop,GridHeight);
  for(int i=3*(int)(gridY/RowHeight);i<lib.cards.Count;i++){
   int id=i;
   var d=lib.cards[id];
   bool added=draft.Contains(id),current=inspected==id;
   int x=14+i%3*126,y=107+i/3*RowHeight-(int)Math.Round(gridY);
   if(current)y-=5;
   if(y>=GridTop+GridHeight)break;
   Tile(d,x,y,120,149,current);
   bool gold=!admin&&added;
   string label=admin?"Edit":added?"In deck":"+ Add";
   if(!PrintedControl(x+1,y+145,118,37,label,gold,14)){
    Picture(gold?"gold":"dark",x+1,y+145,118,37);
    T(x+12,y+147,96,32,label,14,gold?Sepia:Paper,true);
   }
   if(ty>=GridTop&&ty<GridTop+GridHeight)Tap(x,y,120,182,()=>{
    inspected=id;
    if(admin)BeginEdit(id);
    else if(added)draft.Remove(id);
    else draft.Add(id);
   });
  }
  LibraryClip(false,GridTop,GridHeight);
  if(GridLimit>0){
   float thumb=GridHeight*GridHeight/(float)(GridHeight+GridLimit);
   Box(391,GridTop,5,GridHeight,"77362314",3);
   Box(392,GridTop+(GridHeight-thumb)*gridY/GridLimit,3,thumb,Gold,2);
  }

  // The last touched page stays legible even after removing it from the deck.
  details.Clear();
  int countVariants=BookmarkCount(focus);
  bool triple=countVariants==3;
  bool school=!string.IsNullOrEmpty(focus.school);
  details.Add((triple&&school?focus.name+" · "+focus.school:focus.name,school||triple?46:56,21,Sepia));
  if(!triple&&school)details.Add((focus.school,69,13,Brown));
  int line=triple?70:countVariants==2?(school?90:84):100;
  if(focus.colourless)DescribeVariant(focus,focus.FirstColour,line);
  else for(int c=0;c<3;c++){
   if(!focus.CanLearn(c))continue;
   DescribeVariant(focus,c,line);
   line+=22;
  }
  LibraryScroll(1,542);
  if(admin)Bottom("Create spell",()=>BeginEdit(-1));
  else if(draft.Count==13)Bottom("Save deck",()=>{lib.deck=draft;lib.finish=draftFinish;Save(lib);Go("home");});
  else {
   int needed=13-draft.Count;
   string message=(needed>0?"Add ":"Remove ")+Math.Abs(needed)+(Math.Abs(needed)==1?" spell":" spells")+" to save";
   if(!PrintedControl(30,729,340,56,message,false,17)){
    Picture("dark",30,729,340,56);
    T(50,730,300,50,message,17,Gold,true);
   }
  }
 }
 protected readonly List<(string text,int y,int size,string ink)> details=new(4);
 protected virtual void LibraryScroll(int x,int y){
  Picture("scroll",x,y,398,176);
  foreach(var row in details)
   T(x+45,y+row.y-14,row.y>104?238:308,28,row.text,row.size,row.ink,row.size==21);
 }
 void DescribeVariant(Card card,int colour,int y){
  string line=(card.colourless?"Any tome":Colours[colour])+" "+Plus(card.Value(colour))+"   ·   "+Effects[card.Skill(colour)];
  details.Add((line,y,14,card.colourless?NeutralTone:tone[colour]));
 }

 void BeginEdit(int id){
  CancelLibraryDrag();
  editId=id;
  profile=0;
  edit=id<0?new Card("New spell "+(lib.cards.Count+1),artwork[0],0,5):lib.cards[id].Copy();
  Go("edit");
 }
 void ReturnToAtelier(){
  Go("admin");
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
    lib.cards.Add(edit);
    gridY=gridTarget=GridLimit;
   }else lib.cards[editId]=edit;
   Save(lib);
   ReturnToAtelier();
  });
 }
}
}

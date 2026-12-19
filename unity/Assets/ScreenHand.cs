using System;

namespace Tome {
public abstract partial class GameScreen {
 const float LiftTime=.18f,SettleTime=.21f;
 const int LiftedY=678+PlayerDrop, LiftedHeight=166;
 float[] lift=Array.Empty<float>();
 float handTime;
 int front=-1;
 void ResetHand(){
  grabbed=dragged=returning=flying=null;
  front=-1;
  handTime=time;
  lift=new float[me.hand.Count];
 }
 Spell grabbed,dragged,returning;
 Spell flying;
 float flightStart,flightDuration;
 int fromTome;
 void FlyToHand(Spell spell,int school,float duration=.32f){
  flying=spell;
  fromTome=school;
  flightStart=time;
  flightDuration=duration;
 }
 // This page owns its hand slot throughout the flight. Follow the spell
 // instance, since the next draw can have exactly the same face.
 void FlyBack(){
  if(flying==null)return;
  int i=me.hand.IndexOf(flying);
  if(i<0){flying=null;return;}
  float t=Unit((time-flightStart)/flightDuration);
  float e=EaseBook(t),lift=Wave(t*3.141593f);
  float x=LooseX(fromTome),y=LooseY(fromTome);
  x+=(Centre(i)-x)*e+(fromTome==2?-1:1)*17*lift;
  y+=(RestY(i)-y)*e-29*lift;
  float angle=LooseAngle*(1-e)+Arc(i)*10*e+13*lift;
  float w=LooseW+(98-LooseW)*e+12*lift,h=LooseH+(134-LooseH)*e+16*lift;
  Rotate(angle,x,y);
  Picture("shadow",x-w*.68f,y-h*.26f+lift*8,w*1.36f,h*.96f);
  var card=flying.card;
  int effect=card.Skill(t<.5f?fromTome:card.FirstColour);
  PrintedPage(card,effect,faceRules[effect],x-w*.5f,y-h*.5f,w,h);
  Rotate(-angle,x,y);
 }
 float downX,downY,dragX,dragY,lean,releaseAt;
 protected int infusion=-1;
 protected float infusionStrength;
 float enteredTome;
 int dropTarget=-1,releasedInto=-1;
 static float FanStep(int count)=>Math.Min(90,288f/Math.Max(1,count-1));
 // The rules still own the original hand until both players commit. Keep
 // lift, drag and return keyed by those stable indices, not the visible fan.
 int QueuedIndex=>play?.prepare==null?-1:me.hand.IndexOf(play.prepare);
 static float FanX(int slot,int count)=>200+(slot-(count-1)*.5f)*FanStep(count);
 float Centre(int i){
  int hidden=QueuedIndex;
  if(hidden<0)return FanX(i,me.hand.Count);
  return FanX(i>hidden?i-1:i,me.hand.Count-1);
 }
 float Arc(int i)=>(Centre(i)-200)/125;
 float RestY(int i)=>LiftedY+6+14*Arc(i)*Arc(i);
 int HandSlot(float x,float y){
  if(page!="field"||me.hand.Count==0)return -1;
  // The action row begins just below the raised page. Even the outer
  // cards of a wide fan must leave Cast and the colour switch clear.
  if(y>=LiftedY+LiftedHeight/2)return -1;
  int hidden=QueuedIndex;
  int n=me.hand.Count-(hidden<0?0:1);
  if(n==0)return -1;
  float step=FanStep(n),first=FanX(0,n);
  if(x<first-49||x>400-first+49)return -1;
  int slot=Math.Max(0,Math.Min(n-1,(int)Math.Floor((x-first)/step+.5f)));
  if(hidden>=0&&slot>=hidden)slot++;
  float d=y-RestY(slot);
  if(d>=-68&&d<=72)return slot;
  if(front>=0&&front!=hidden&&lift[front]>.05f&&Math.Abs(x-Centre(front))<68&&y>=LiftedY-LiftedHeight/2)return front;
  return -1;
 }
 public void Grab(float x,float y){
  if(ScrollGrab(x,y)||LibraryGrab(x,y)||LeafGrab(x,y))return;
  if(page=="field"&&play.prepare!=null&&Math.Abs(x-LooseX(play.into))<=25&&Math.Abs(y-LooseY(play.into))<=33){
   grabbed=play.prepare;returning=null;
   downX=dragX=x;downY=dragY=y;lean=0;
   return;
  }
  int i=HandSlot(x,y);
  if(i<0)return;
  grabbed=me.hand[i];returning=null;
  if(grabbed==flying)flying=null;
  downX=dragX=x;downY=dragY=y;lean=0;
 }
 public void DragTo(float x,float y){
  if(ScrollDrag(x,y)||LibraryDrag(x,y)||LeafDrag(x,y))return;
  if(grabbed==null)return;
  if(dragged==null&&(x-downX)*(x-downX)+(y-downY)*(y-downY)<36)return;
  dragged=grabbed;
  lean=.65f*lean+.35f*Math.Min(11,Math.Max(-11,(x-dragX)*.8f));
  dragX=x;dragY=y;
  int previous=dropTarget;
  dropTarget=-1;
  for(int c=0;c<3;c++){
   if(!dragged.card.CanLearn(c))continue;
   // Accept the entire socket and title slip, up to the next slot's midpoint.
   float reach=(SlotX(1)-SlotX(0))*.5f;
   if(x>=SlotX(c)-reach&&x<SlotX(c)+reach&&y>=SlotY(c)-reach&&y<SlipY(c)+SlipHeight(c)+9)dropTarget=c;
  }
  if(dropTarget!=previous)enteredTome=time;
 }
 public bool Drop(float x,float y){
  if(ScrollDrop(x,y)||LibraryDrop(x,y)||LeafDrop(x,y))return true;
  DragTo(x,y);
  bool consumed=dragged!=null;
  if(consumed&&dragged==play.prepare&&dropTarget<0){
   if(y>=645){
    CancelQueued();
    flying=null; // ReleasePage continues from the actual pointer position.
   }else dropTarget=play.into;
  }else if(consumed&&dropTarget>=0){
   Prepare(dragged,dropTarget);
   dismissed=dropTarget;
   Sound(0);
  }
  ReleasePage(dropTarget);
  return consumed;
 }
 public void CancelDrag(){
  CancelScrollDrag();
  CancelLibraryDrag();
  CancelLeafDrag();
  ReleasePage(dragged!=null&&dragged==play.prepare?play.into:-1);
 }
 void ReleasePage(int destination){
  if(dragged!=null){
   returning=dragged;releaseAt=time;releasedInto=destination;
  }
  grabbed=dragged=null;dropTarget=-1;
 }
 void FloatingPage(){
  var s=dragged??returning;
  if(s==null)return;
  int i=me.hand.IndexOf(s);
  if(i<0)return;
  int target=dragged!=null?dropTarget:releasedInto;
  float t=dragged!=null?0:Unit((time-releaseAt)/SettleTime);
  float e=1-(1-t)*(1-t)*(1-t);
  float cx=Math.Max(26,Math.Min(374,dragX));
  float cy=Math.Max(46,Math.Min(787,dragY-42));
  bool accepted=target>=0;
  float endX=accepted?LooseX(target):Centre(i),endY=accepted?LooseY(target):RestY(i);
  cx+=(endX-cx)*e;cy+=(endY-cy)*e;
  float angle=lean*(1-e)+e*(accepted?LooseAngle:Arc(i)*10);
  int w=(int)Math.Round(132-e*(accepted?132-LooseW:34)),h=(int)Math.Round(LiftedHeight-e*(accepted?LiftedHeight-LooseH:32));
  int colour=accepted?target:s.card.FirstColour;
  Rotate(angle,cx,cy);
  Picture("shadow",cx-w*.66f,cy-h*.33f,w*1.34f,h*1.18f);
  if(dragged!=null&&accepted){
   infusion=target;
   infusionStrength=Unit((time-enteredTome)/(target==1?.38f:.24f));
  }
  if(infusion==1)PageVines((int)cx-w/2,(int)cy-h/2,w,h,infusionStrength,false);
  if(w>102)Tile(s.card,(int)cx-w/2,(int)cy-h/2,w,h,true,colour);
  else {
   int effect=s.card.Skill(colour);
   PrintedPage(s.card,effect,faceRules[effect],cx-w*.5f,cy-h*.5f,w,h);
  }
  if(infusion==1)PageVines((int)cx-w/2,(int)cy-h/2,w,h,infusionStrength,true);
  infusion=-1;
  infusionStrength=0;
  Rotate(-angle,cx,cy);
  if(accepted&&t>0){
   float r=Wave(t*3.14159f)*42;
   Picture("glow",endX-r,endY-r,r*2,r*2);
  }
 }
 // Hit slots stay still as the pages move. A continuous swipe in either direction
 // can therefore cross the fan without the expanded page taking over its neighbours.
 void Hand(){
  int n=me.hand.Count;
  if(n==0)return;
  if(lift.Length!=n)ResetHand();
  if(flying!=null&&(time-flightStart>=flightDuration||flying==play.prepare))flying=null;
  if(returning!=null&&(time-releaseAt>=SettleTime||releasedInto>=0&&(returning!=play.prepare||releasedInto!=play.into)))returning=null;
  int hidden=QueuedIndex;
  if(hidden>=0){
   lift[hidden]=0;
   if(front==hidden)front=-1;
  }
  int tapped=HandSlot(tx,ty);
  if(tapped>=0){
   var chosen=me.hand[tapped];
   action=()=>Prepare(chosen,chosen.card.FirstColour);
  }
  int focus=dragged==null?HandSlot(mouseX,mouseY):-1;
  if(focus>=0&&me.hand[focus]==flying)focus=-1;
  float delta=Unit((time-handTime)/LiftTime);
  handTime=time;
  if(focus>=0)front=focus;
  for(int i=0;i<n;i++){
   if(i==hidden)continue;
   lift[i]=Unit(lift[i]+(i==focus?delta:-delta));
   if(i!=front)DrawPage(i);
  }
  if(front>=0){
   DrawPage(front);
   if(lift[front]==0)front=-1;
  }
  FlyBack();
  if(page=="field")DrawDeckFlights();

  void DrawPage(int i){
   var s=me.hand[i];
   if(s==dragged||s==returning||s==flying)return;
   if(page=="field"&&IsArriving(s))return;
   float t=lift[i],e=t*t*(3-2*t);
   float angle=Arc(i)*10*(1-e);
   float cx=Centre(i),cy=RestY(i);
   cx+=e*(Math.Max(80,Math.Min(320,cx))-cx);
   cy+=e*(LiftedY-cy);
   int w=(int)Math.Round(98+34*e),h=(int)Math.Round(134+(LiftedHeight-134)*e);
   Rotate(angle,cx,cy);
   Tile(s.card,(int)Math.Round(cx-w*.5f),(int)Math.Round(cy-h*.5f),w,h,false);
   Rotate(-angle,cx,cy);
  }
 }
}
}

using System;
namespace Tome {
public abstract partial class GameScreen {
 // Neutral light drawn identically around each gem. No elemental particles before release.
 void Gather(float x,float y,float age){
  float k=Unit(age/.56f);
  Picture("glow",x-46*k,y-46*k,92*k,92*k);
  for(int i=0;i<14;i++){
   float t=(age*1.65f+i*.38197f)%1;
   float a=i*2.4f+t*.6f;
   float d=(1-t)*(1-t)*49+3;
   float r=Wave(3.14159f*t)*k*1.6f;
   float px=x+Wave(a)*d,py=y+Wave(a+1.571f)*d;
   Rotate(90-57.296f*a,px,py);
   Box(px-r*2,py-r*.5f,r*4,r,i%3==0?"DBD7CBFF":"F8FFFFFF",r*.5f);
   Rotate(57.296f*a-90,px,py);
  }
  Flare(x,y,k*(13+Wave(age*43)*2));
 }
 void Flare(float x,float y,float radius){
  if(radius<.1f)return;
  Picture("glow",x-radius*2,y-radius*2,radius*4,radius*4);
  for(int i=0;i<4;i++){
   float angle=i*45+time*41;
   float r=radius*(i%2==0?1:.51f);
   Rotate(angle,x,y);
   Box(x-r,y-r*.042f,r*2,r*.084f,"E3FFFFFF",1);
   Rotate(-angle,x,y);
  }
  Sphere(x,y,radius*.23f,"FFFFFF");
 }
 // The beam's two endpoints are the actual moving staff tip and its advancing front.
 protected virtual void Beam(float x1,float y1,float x2,float y2,int colour,float intensity){}
 // Read the pre-resolution power. A quest reward earned by this clash
 // only strengthens the next beam. Match resolution never reads this curve.
 static float BeamWidth(int power){
  float growth=Unit((power-10)/20f);
  return .47f+growth*(1.60f+1.40f*growth);
 }
 void BeamClash(float age,float hx,float hy,float px,float py,int us,int them){
  if(age>=StrikeAt+.12f)return;
  float meetX=(hx+px)*.5f,meetY=(hy+py)*.5f;
  float growth=Unit((age-LaunchAt)/(CollideAt-LaunchAt));
  float pressure=Unit((age-CollideAt)/(PushAt-CollideAt));
  float advance=Unit((age-PushAt)/(StrikeAt-PushAt));
  float push=advance*advance*(2-advance);
  float strength=(.81f+.28f*pressure+.06f*Wave(age*56))*Unit((StrikeAt+.12f-age)/.12f);
  // The meeting point shivers under pressure without favouring either side.
  float tremor=Wave(age*94)*1.3f*pressure*(1-push);
  meetX+=tremor;meetY-=tremor*.8f;
  float heroWidth=BeamWidth(mineBefore.power),enemyWidth=BeamWidth(pipBefore.power);
  void Ray(float width,int c,float x,float y,float targetX,float targetY,int result){
   bool losing=result<0;
   float p=losing?Unit(push*1.75f):push;
   float tx=meetX+((losing?x:targetX)-meetX)*p;
   float ty=meetY+((losing?y:targetY)-meetY)*p;
   if(losing&&p>=1)return;
   float brightness=width*strength*(losing?1-p:1+.33f*p);
   Beam(x,y,x+(tx-x)*growth,y+(ty-y)*growth,c,brightness);
   Flare(x,y,10*(float)Math.Sqrt(brightness));
  }
  Ray(heroWidth,us,hx,hy,290,225,game.result);
  Ray(enemyWidth,them,px,py,109,HeroTargetY,-game.result);
  if(age<CollideAt||push>.82f)return;
  float cx=meetX+((game.result>0?290:game.result<0?109:meetX)-meetX)*push;
  float cy=meetY+((game.result>0?225:game.result<0?HeroTargetY:meetY)-meetY)*push;
  float magnitude=(heroWidth+enemyWidth)*.5f;
  float scale=(1-push)*(.72f+.23f*magnitude)*(.85f+.38f*pressure);
  Flare(cx,cy,scale*(26+Wave(age*72)*3));
  for(int i=0;i<10+6*magnitude;i++){
   float t=((age-CollideAt)*3.9f+i*.618f)%1;
   float a=2.4f*i+.5f*Wave(age*17+i),r=6+t*42*scale;
   float x=cx+r*Wave(a),y=cy+r*Wave(a+1.571f);
   float length=(1-t)*15*scale;
   float angle=90-57.296f*a;
   Rotate(angle,x,y);
   Box(x,y-.85f,length,1.7f,i%3==0?"FFFFFF":spellLight[i%2==0?us:them],1);
   Rotate(-angle,x,y);
  }
 }
}
}

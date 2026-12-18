#ifndef TOME_CORNERWORK_INCLUDED
#define TOME_CORNERWORK_INCLUDED

// Distances are in units of a single corner fitting, in the plane of the
// leather. Each arm is forged from the same blank before its tip is shaped.
float GiltJoin(float a,float b,float radius){
 float t=saturate(.5+.5*(b-a)/radius);
 return lerp(b,a,t)-radius*t*(1-t);
}
float GiltArm(float2 p,float school){
 float x=p.x;
 if(school<.5){
  // Flame: a swept lance and a shorter, recurved tongue.
  float t=saturate((x-.31)*1.45);
  float axis=.135+.20*t*t*t+.025*sin(6.28*t);
  float tip=max(abs(p.y-axis)-(.13-.118*t*t),x-1);
  float u=saturate((x-.32)*2.19);
  float tongue=max(abs(p.y-.295-.25*u*u)-(.109-.102*u),x-.78);
  return min(tip,tongue);
 }
 if(school<1.5){
  // Leaf: the two convex cuts meet at a sharp point on the stem.
  float t=saturate((x-.34)/.65);
  float axis=.14+.16*t*t;
  float blade=max(abs(p.y-axis)-.145*sin(3.14159*t),abs(x-.665)-.325);
  float stem=max(abs(p.y-.147)-.072,x-.59);
  return min(stem,blade);
 }
 // Wave: the end of the arm rolls back around a cut-out eye.
 float2 delta=p-float2(.756,.267);
 float r=length(delta);
 float curl=abs(r-.177)-(.069+.062*delta.x);
 curl=max(curl,min(delta.x+.045,.065-delta.y));
 float lip=length(p-float2(.697,.412))-.082;
 float rail=max(abs(p.y-.095)-.066,x-.756);
 return min(rail,min(lip,curl));
}

float3 GiltCorners(float2 uv,float school,float3 leather){
 float2 scale=float2(.216,.177);
 float2 p=(min(uv,1-uv)-float2(.009,.0074))/scale;
 float2 dx=ddx(uv)/scale,dy=ddy(uv)/scale;
 float aa=clamp(.48*max(length(dx),length(dy)),.006,.044);
 // Scalloped corner plate with a rounded outer heel.
 float2 heel=max(.105-p,0);
 float body=max(length(heel)-.105,max(p.x,p.y)-.65);
 body=max(body,.531-length(p-.793));
 float arms=min(GiltArm(p,school),GiltArm(p.yx,school));
 float d=GiltJoin(body,max(arms,.01-min(p.x,p.y)),.042);
 float2 centre=p-.214;
 float boss=length(centre);
 float detail=1;
 if(school<.5){
  float2 k=float2(abs(p.x-p.y)*.7071,(p.x+p.y)*.7071);
  float t=saturate((k.y-.45)*2.35);
  detail=max(k.x-(.071+.043*sin(5*t))*(1-t),abs(k.y-.658)-.211);
 }else if(school<1.5){
  float2 k=float2(abs(p.x-p.y)*.7071,(p.x+p.y)*.7071);
  detail=length(float2(k.x,k.y-.651)+float2(.165,0))-.294;
 }else{
  detail=length(p-.463)-.109;
 }
 d=GiltJoin(d,detail,.021);

 // Reconstruct the surface gradient in cover space. Reflections obey a
 // single light direction even on the mirrored corners of a tipped cover.
 float relief=min(.062,-d);
 relief+=.083*sqrt(saturate(1-dot(centre,centre)/.0104));
 relief+=.031*saturate(-detail/.074);
 float groove=1;
 if(school>.5&&school<1.5){
  float2 leaf=float2(max(p.x,p.y),min(p.x,p.y));
  float t=saturate((leaf.x-.34)/.65);
  groove=max(abs(leaf.y-.135-.16*t*t),abs(leaf.x-.641)-.21);
  groove=min(groove,max(abs(p.x-p.y)*.707,abs(p.x+p.y-.86)*.707-.183));
  relief-=.019*(1-smoothstep(.006,.034,groove));
 }
 float det=dx.x*dy.y-dx.y*dy.x;
 float2 slope=(ddx(relief)*float2(dy.y,-dy.x)+ddy(relief)*float2(-dx.y,dx.x))
             *sign(det)/max(abs(det),1e-8);
 float3 n=normalize(float3(-slope*1.38,1));
 float3 lamp=normalize(float3(-.47,.81,.68));
 float reflected=pow(saturate(dot(n,normalize(lamp+float3(0,0,1)))),14);
 float glimmer=.073*sin(uv.x*48+uv.y*33)+.047*sin(uv.y*95-uv.x*27);
 float lit=.23+.56*dot(n,lamp)+glimmer;
 float3 bronze=float3(.418,.167,.032);
 float3 gold=lerp(bronze,float3(1,.692,.182),saturate(lit*1.46));
 gold=lerp(gold,float3(1,.96,.683),saturate(reflected+.55*smoothstep(.67,.93,lit)));
 gold*=1-.43*(1-smoothstep(.005,.028,groove));
 // Recess around the stud, a thin polished edge and a soft contact shadow.
 gold*=1-.57*(1-smoothstep(.006,.025,abs(boss-.119)));
 gold+=float3(.17,.12,.055)*(1-smoothstep(.005,.022,abs(d+.067)));
 float shadow=1-smoothstep(.01,.094,d);
 float3 under=leather*(1-.48*shadow);
 float3 rim=lerp(under,float3(.226,.075,.018),1-smoothstep(-aa,aa,d-.013));
 return lerp(rim,gold,1-smoothstep(-aa,aa,d+.021));
}
#endif

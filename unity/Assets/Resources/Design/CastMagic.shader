Shader "Tome/CastMagic" {
 Properties {
  _MainTex("Source",2D)="white"{}
  _School("School",Float)=0
  _Moment("Seconds since ignition",Float)=0
  _Strength("Intensity",Range(0,1))=1
  _Aspect("Width over height",Float)=3.4
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float _School,_Moment,_Strength,_Aspect;

   float seed(float2 p){
    float3 h=frac(p.xyx*float3(.1031,.1030,.0973));
    h+=dot(h,h.yzx+33.33);
    return frac((h.x+h.y)*h.z);
   }
   float noise2(float2 p){
    float2 i=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(seed(i),seed(i+float2(1,0)),f.x),
                lerp(seed(i+float2(0,1)),seed(i+1),f.x),f.y)-.5;
   }
   float inside(float d){
    float aa=max(.003,.62*fwidth(d));
    return smoothstep(-aa,aa,d);
   }
   float4 over(float4 bg,float3 rgb,float a){
    float under=bg.a*(1-a);
    return float4((rgb*a+bg.rgb*under)/max(.00001,under+a),under+a);
   }

   float4 fire(float2 uv,float strength){
    float t=_Moment;
    float x=uv.x-.5,r=abs(x);
    float ignite=smoothstep(-.08,.10,t-r*.76);
    float edge=smoothstep(.295,.392,r);
    float baseY=.648-.264*edge;
    float rise=uv.y-baseY;
    float2 wind=float2(x*19+4.1,uv.y*5-t*3.7);
    float eddy=noise2(wind*.71);
    float wisps=noise2(wind*1.74+float2(.45*eddy,t));
    float bend=(eddy*.87+wisps*.23+.18*sin(uv.y*18-t*8+x*31))*saturate(rise*5);
    // Two scales of tapered tongues share a moving root of hot coals.
    float cell=x*18+.5+bend;
    float id=floor(cell);
    float taper=1-abs(frac(cell)*2-1);
    float height=.10+.105*seed(float2(id,31))+.04*sin(id*2.4+t*8);
    float small=1-abs(frac(cell*1.83+.24*eddy)*2-1);
    float crown=max(height*taper,.105*small*small);
    float heart=exp2(-x*x*550);
    float foot=.102+.026*eddy+.063*edge+.042*heart;
    float top=(foot+crown+.034*wisps)*ignite*(.55+.45*strength);
    float margin=.397-r+.016*eddy+.011*wisps-.061*rise;
    float d=min(top-rise,min(margin*_Aspect,rise+.037));
    float heat=top-rise+.038*eddy+.012*wisps;
    float3 colour=lerp(float3(.96,.09,.016),float3(1,.39,.01),smoothstep(.005,.052,heat));
    colour=lerp(colour,float3(1,.83,.025),smoothstep(.046,.108,heat));
    colour=lerp(colour,float3(1,.995,.61),smoothstep(.093,.187,heat));
    float halo=.57*exp2(18*min(0,d))+.25*exp2(-53*rise*rise);
    float4 result=over(float4(1,.315,.022,halo),colour,inside(d));
    result.a*=ignite*(1-smoothstep(.389,.434,r));

    // One drifting ember per interval, with staggered launch times.
    float slot=floor(x*10+.5);
    float h=seed(float2(slot,12));
    float life=frac(t*(1.13+.37*h)+h*6.2);
    float2 p=float2((x-.1*slot)*_Aspect-.041*sin(6*life+9*h),
                    uv.y-(.72-.17*edge+.33*life));
    p.x+=p.y*.38*cos(6*life+9*h);
    float spark=length(p*float2(1,.56));
    float gain=4*life*(1-life)*ignite*(1-smoothstep(.408,.447,r));
    result=over(result,float3(1,.30,.02),gain*.63*exp2(-51*spark));
    return over(result,float3(1,1,.45),gain*inside(.012+.005*h-spark));
   }

   // A fan of spray with a hollow, translucent centre. Only the foot of
   // the splash stays attached. The foamy edge separates as it moves out.
   float4 water(float2 uv,float strength){
    float side=step(.5,uv.x);
    float t=_Moment+.31*side;
    float start=smoothstep(0,.23,_Moment);
    float2 p=float2((abs(uv.x-.5)-.316)*_Aspect,uv.y-.51);
    float reach=.169*_Aspect;
    float u=p.x/reach;
    float4 splash=0;
    if(u>-.37){
     float pulse=.5+.5*sin(9*t-5*u);
     float2 moving=float2(u*4.7-t*5.5,p.y*10-1.4*sin(u*5-t*5));
     float flow=noise2(moving);
     float froth=noise2(moving*2.84+float2(t,-2*t));
     float lace=noise2(moving*5.7);
     float surf=.56*flow+.33*froth+.18*lace;
     float travel=lerp(.12,.70,start)+.12*pulse+.15*flow;
     float height=(.17+.075*pulse+.13*flow+.085*froth)*start;
     float lip=.035+height-1.04*(u-.39)*(u-.39);
     float base=-.074-.10*u+.034*flow+.11*froth;
     float margin=min(min(lip-p.y,p.y-base),min((travel-u)*reach,(u+.15)*reach));
     float rim=1-smoothstep(.006,.060,margin);
     float edge=smoothstep(.13,.78,u);
     float gaps=smoothstep(-.27,.01,surf-.22*edge+.12*(1-rim));
     float glaze=smoothstep(-.03,.06,margin);
     float coverage=inside(margin)*gaps*(.84-.35*edge-.15*glaze);
     float through=saturate(.51+p.y+surf*.97);
     float3 aqua=lerp(float3(.025,.37,.84),float3(.17,.95,1),through);
     float bubbles=smoothstep(.095,.30,froth+.72*lace);
     float fizz=saturate(.8*rim+.64*bubbles+.35*flow);
     float3 white=lerp(aqua,float3(.91,1,1),fizz);
     splash=over(float4(.14,.86,1,.24*exp2(22*min(margin,0))),white,coverage);
     float foam=inside(margin)*rim*smoothstep(-.14,.11,lace+.9*froth)*gaps;
     splash=over(splash,float3(.84,.995,1),foam);
     // Short broken highlights travel through the spray, then drop away.
     float closest=1;
     float2 local=0;
     [unroll] for(int j=0;j<25;j++){
      float id=j+side*29;
      float h=frac(.273+id*.618034);
      float life=frac(t*(1.29+.54*h)+id*.419);
      float rise=(.046+.42*frac(id*.381+.21))*start;
      float speed=reach*(.26+.79*h);
      float2 centre=float2(.021+speed*life,.015+4*rise*life*(1-life)-.30*life);
      float2 velocity=float2(speed,4*rise*(1-2*life)-.30);
      float2 delta=p-centre;
      delta-=velocity*dot(velocity,delta)*.31/(.28+dot(velocity,velocity));
      float radius=(.010+.019*frac(id*.477+.32))*smoothstep(.06,.32,life)*(1-smoothstep(.70,.98,life));
      float dist=length(delta)-radius;
      if(dist<closest&&radius>.003){
       closest=dist;
       local=delta/radius;
      }
     }
     float3 bead=lerp(float3(.024,.48,.89),float3(.26,.96,1),saturate(1.18-dot(local,local)));
     float flash=1-smoothstep(.16,.82,length(local-float2(lerp(.27,-.27,side),.34)));
     splash=over(splash,lerp(bead,float3(1,1,1),flash),1-smoothstep(-.005,.005,closest));
    }
    splash.a*=smoothstep(-.18,.09,u)*(1-smoothstep(.78,1.07,u));
    return splash;
   }
   fixed4 frag(v2f_img i):SV_Target{
    float strength=saturate(_Strength);
    float2 uv=i.uv;
    float4 effect=_School<1?fire(uv,strength):water(uv,strength);
    float2 margin=min(uv,1-uv);
    effect.a*=strength*smoothstep(0,.034,margin.x)*smoothstep(0,.042,margin.y);
    #ifndef UNITY_COLORSPACE_GAMMA
     effect.rgb=GammaToLinearSpace(saturate(effect.rgb));
    #endif
    return effect;
   }
   ENDCG
  }
 }
}

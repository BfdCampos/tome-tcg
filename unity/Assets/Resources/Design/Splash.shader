Shader "Tome/Splash" {
 Properties {
  _MainTex("Source",2D)="white"{}
  _Moment("Time",Float)=0
  _Progress("Burst",Range(0,1))=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float _Moment,_Progress;

   // Each cut of the crown is concave on both sides of a pointed crest.
   float crest(float delta,float width){
    float s=saturate(1-abs(delta)/width);
    return s*s*(.76+.24*s);
   }
   float hole(float2 p,float2 centre,float radius){
    return length((p-centre)*float2(1.08,.9))-radius;
   }
   float4 crown(float2 p,float t){
    float rise=t/.43;
    float lift=max(.07,rise*(2-rise));
    float spread=1-saturate(1-t/.53)*saturate(1-t/.53);
    float2 q=p/float2(.13+.87*spread,lift);
    float r=length(q);
    float flick=sin(9*t+_Moment*3);
    float a=atan2(q.x,q.y+.001)+.07*sin(q.y*.135+3*t)+.029*flick;
    // Broad, unequal lobes separated by scooped valleys. The upper
    // edges flare out as the sheet lifts free of the binding.
    float edge=22+4*cos(a*2.6)+1.7*sin(11*a+6*t);
    edge+=14*crest(a+1.25,.39)+20*crest(a+.79,.43);
    edge+=25*crest(a+.21,.55)+11*crest(a-.23,.34);
    edge+=21*crest(a-.66,.52)+16*crest(a-1.18,.43);
    edge+=.53*sin(34*a+_Moment*6);
    float d=min(edge-r,q.y+3.5-.016*q.x*q.x);

    // Pockets open in the moving water and break the fan into spray.
    float split=smoothstep(.32,.83,t);
    d=min(d,r-(-6+39*split+1.5*sin(8*a)));
    d=min(d,hole(q,float2(-13,13),1.5+13*split));
    d=min(d,hole(q,float2(9,15),-.8+17*split));
    d=min(d,hole(q,float2(22,14),1+9*split));
    d=min(d,hole(q,float2(-4,31),1.2+12*split));
    d=min(d,hole(q,float2(-23,20),-.5+11*split));
    // Convert radial distance to screen distance for a fine, even rim.
    float sd=d/max(.95,length(float2(ddx(d),ddy(d)))*2.22);
    float foam=1-smoothstep(.6,2.2+.64*sin(24*a+5*t),sd);
    float u=saturate(r/max(1,edge));
    float light=.16+.56*u+.11*sin(9*a+r*.09)+.12*sin(18*a-r*.14+7*t);
    float3 water=lerp(float3(.012,.251,.783),float3(.035,.933,1),saturate(light));
    float glint=smoothstep(.73,.98,sin(5*a+r*.48+4*t))*smoothstep(.38,.82,u);
    water+=float3(.29,.15,.07)*glint;
    water=lerp(water,float3(.91,1,1),foam*(.42+.58*u));
    water=lerp(float3(.014,.395,.753),water,smoothstep(-.19,.65,sd));
    float opacity=lerp(.64+.14*u,.99,foam);
    return float4(water,opacity*smoothstep(-.46,.46,sd)*(1-smoothstep(.56,.82,t)));
   }

   // Ballistic droplets separate from the tips, round off at their
   // apex, then stretch along the direction of the fall.
   float4 spray(float2 p,float t){
    float nearest=50;
    float2 local=0;
    float size=1;
    [unroll]
    for(int j=0;j<17;j++){
     float id=j;
     float side=(id-8)*.125;
     float seed=frac((id+1)*.618034);
     float h=54-33*abs(side)-12*frac((id+2)*.38192);
     float f=saturate((t-.13*seed)*(1.07+.22*frac(id*.471)));
     float vx=side*40+4*(seed-.5);
     float2 centre=float2(vx*f*(2-f),4*h*f*(1-f));
     float2 velocity=float2(2*vx*(1-f),4*h*(1-2*f));
     float radius=(.88+1.36*frac(id*.327+.42))*smoothstep(.06,.24,f)*(1-smoothstep(.68,1,f));
     float2 delta=p-centre;
     float2 axis=velocity*rsqrt(dot(velocity,velocity)+.001);
     delta-=axis*dot(delta,axis)*min(.36,length(velocity)*.0026);
     float dist=length(delta)-radius;
     if(dist<nearest&&radius>.12){
      nearest=dist;
      size=radius;
      local=delta;
     }
    }
    float2 uv=local/size;
    float3 colour=lerp(float3(.016,.36,.85),float3(.045,.93,1),saturate(.94-dot(uv,uv)));
    colour=lerp(colour,float3(1,1,1),1-smoothstep(.13,.58,length(uv-float2(-.26,.39))));
    return float4(colour,1-smoothstep(-.5,.5,nearest));
   }
   fixed4 frag(v2f_img i):SV_Target{
    float2 p=(i.uv-float2(.5,.16))*float2(86,72);
    float t=saturate(_Progress);
    float4 water=crown(p,t);
    float4 drops=spray(p,t);
    float fade=smoothstep(0,.068,t)*(1-smoothstep(.88,1,t));
    float alpha=water.a+(1-water.a)*drops.a;
    return float4(lerp(water.rgb,drops.rgb,drops.a/max(.001,alpha)),alpha*fade);
   }
   ENDCG
  }
 }
}

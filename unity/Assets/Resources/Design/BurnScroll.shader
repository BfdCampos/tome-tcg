Shader "Tome/BurnScroll" {
 Properties {
  _MainTex("Rolled parchment",2D)="white"{}
  _Progress("Burn",Range(0,1))=0
  _Seed("Turbulence",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZTest Always ZWrite Off
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Progress,_Seed;

   float hash(float2 p){
    float3 h=frac(p.xyx*float3(.1031,.11369,.13787));
    h+=dot(h,h.yzx+19.19);
    return frac((h.x+h.y)*h.z);
   }
   float grain(float2 p){
    float2 k=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),
                lerp(hash(k+float2(0,1)),hash(k+1),f.x),f.y);
   }
   // Composite in premultiplied colour; the GUI samples straight alpha.
   void over(inout float4 c,float3 rgb,float a){
    c=c*(1-a)+float4(rgb,1)*a;
   }

   float4 frag(v2f_img i):SV_Target {
    // Local coordinates in units of scroll width, up from the roller seam.
    float2 p=i.uv*float2(1.2,.8)-float2(.6,.22);
    float t=_Progress;
    float4 paper=tex2D(_MainTex,float2(i.uv.x,.5+.5*p.y));
    float2 fibre=p+_Seed;
    // Fixed fibres make the edge recede continuously instead of boiling.
    float coarse=grain(fibre*float2(15,24));
    float fine=grain(fibre*float2(55,83));
    float grit=grain(fibre*164);
    float front=.558-.82*t;
    float d=front-abs(p.x)+.094*(coarse-.5)+.043*(fine-.5)+.017*(grit-.5);
    float fire=smoothstep(0,.085,t)*(1-smoothstep(.64,.79,t));
    float heat=exp2(-abs(d)*31)*fire;
    float charred=fire*(1-smoothstep(.014,.086,d));
    float3 crust=float3(.19,.083,.046)*(.48+fine)+.1*grit;
    float3 sheet=lerp(paper.rgb,crust,charred);
    sheet+=float3(1.6,.24,.012)*heat;
    sheet+=float3(.8,.93,.42)*smoothstep(.51,.93,heat);
    float coverage=paper.a*smoothstep(-.008,.004,d);
    float4 c=float4(sheet*coverage,coverage);

    // The coal seam sheds short, wind-bent tongues of flame. The hot core
    // remains attached to the edge while cooler tips climb into the air.
    float up=max(0,p.y);
    float2 wind=float2(p.x,p.y-t*.74)+_Seed;
    float eddy=grain(wind*float2(16,7));
    float wick=grain(wind*float2(44,13)+eddy*1.8);
    float bend=(eddy-.5)*(.05+.55*up);
    float x=abs(p.x+bend)-max(0,front)-up*.25;
    float level=abs(x)*1.5+max(0,p.y-.074)*.88+max(0,-p.y-.087)*1.85;
    float halo=fire*exp2(-level*14);
    over(c,float3(1,.43,.027),.55*halo);
    float flame=.067+.067*(wick-.5)+.11*(eddy-.5)-level;
    float3 hot=lerp(float3(1,.19,.008),float3(1,.85,.14),smoothstep(-.008,.042,flame));
    hot=lerp(hot,float3(1,1,.82),smoothstep(.041,.079,flame));
    over(c,hot,fire*smoothstep(-.011,.008,flame)*(.98-.48*coverage));

    // Three staggered rows of flakes lift from the newly consumed strip.
    // Evaluate one flake per row, independent of the number on screen.
    [unroll] for(int j=0;j<3;j++){
     float2 q=p;
     q.x+=.029*sin(17*p.y-11*t+j*8)+.025*sin(10*t+j*3);
     float lane=floor(q.x*11+.31*j);
     float2 key=float2(lane+_Seed,11+j);
     float a=hash(key),b=hash(key+5);
     float origin=(lane+.5-.31*j)/11;
     float start=(.543-abs(origin))/.82+.07*(a-.5);
     float age=saturate((t-start)/(.27+.24*b));
     q.x-=origin;
     q.y-=lerp(-.119,.101,(j+a)/3)+age*(.14+.27*a);
     float spin=5*a+age*8;
     float2 dir=float2(cos(spin),sin(spin));
     float2 s=float2(dot(q,dir),dot(q,float2(-dir.y,dir.x)));
     float life=smoothstep(0,.12,age)*(1-smoothstep(.52,1,age));
     float size=(.007+.012*b)*(1-.55*age);
     float dist=abs(s.x+.19*s.y)+abs(s.y)*(.85+abs(sin(spin)))-size;
     float alpha=life*(1-smoothstep(.48,.535,abs(origin)));
     float ember=1-smoothstep(.11,.63,age-.26*b);
     float3 ash=lerp(float3(.19,.112,.082),float3(.62,.48,.37),a);
     over(c,float3(1,.42,.04),alpha*ember*.6*exp2(-length(q)*77));
     over(c,lerp(ash,float3(1,.20+.71*b,.036),ember),alpha*(1-smoothstep(-.003,.003,dist)));
    }
    float fade=(1-smoothstep(.55,.60,abs(p.x)))*(1-smoothstep(.49,.57,p.y))*
         smoothstep(-.22,-.18,p.y)*(1-smoothstep(.87,1,t));
    return float4(saturate(c.rgb/max(.0001,c.a)),c.a*fade);
   }
   ENDCG
  }
 }
}

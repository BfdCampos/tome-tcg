Shader "Tome/Seals" {
 Properties {
  _MainTex("Base",2D)="white"{}
  _Rival("Rival",Float)=0
  _Sign("Mark",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZTest Always ZWrite Off
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Rival,_Sign;

   float inside(float d){return 1-smoothstep(-.013,.013,d);}
   float edge(float d,float r){return 1-smoothstep(.0,r,abs(d));}
   float heart(float2 p){
    p.x=abs(p.x);
    float arc=length(p-float2(.24,-.195))-.292;
    return p.y+.195>(p.x-.24)*.86 ? (p.x+.86*p.y-.457)*.758 : arc;
   }
   float4 stamp(float2 p){
    float theta=atan2(p.y,p.x);
    float r=length(p);
    float rim=r-.92-.023*sin(7*theta)-.021*cos(5*theta+.42)-.017*sin(11*theta+1.3);
    float d=r-.708+.009*sin(3*theta);
    float sun=saturate(.44-.46*p.y-.24*p.x);
    float gleam=edge(rim+.12,.115)*sun;
    float3 shade=lerp(float3(.27,.074,.023),float3(.155,.036,.128),_Rival);
    float3 dye=lerp(float3(.83,.266,.012),float3(.424,.095,.538),_Rival);
    float3 gold=float3(.996,.685,.288);
    float3 wax=dye*(.67+.5*sun)+gold*gleam*.9;
    wax=lerp(wax,shade,inside(d));
    wax=lerp(wax,dye*(.56+.5*sun),inside(d+.056));
    wax+=edge(d-.012,.034)*gold*sun;
    wax+=edge(d+.092,.055)*gold*(1-sun)*.54;
    wax=lerp(shade,wax,inside(rim+.062));
    float h=heart(p+float2(.0,.005));
    wax=lerp(wax,shade,inside(h-.055));
    float3 cream=lerp(float3(1,.69,.245),float3(1,.99,.82),saturate(.52-p.y));
    wax=lerp(wax,cream,inside(h));
    wax+=edge(h+.036,.052)*sun*.35;
    return float4(wax,inside(rim));
   }
   float4 buckler(float2 p){
    float x=abs(p.x);
    float d=max(max(x-.805+p.y*.078,-p.y-.925+.34*x),p.y-.93+.72*x);
    float light=saturate(.6-.6*p.y-.23*p.x);
    float3 metal=lerp(float3(.57,.30,.084),float3(1,.94,.64),light);
    float3 steel=lerp(float3(.29,.35,.44),float3(.83,.92,.98),saturate(.46-p.y*.5-.32*sign(p.x)));
    float3 ink=float3(.145,.08,.072);
    float3 col=lerp(ink,metal,inside(d+.10));
    col=lerp(col,ink,inside(d+.228));
    col=lerp(col,steel,inside(d+.30));
    col+=edge(d+.355,.046)*light*.46;
    return float4(col,inside(d));
   }
   fixed4 frag(v2f_img i):SV_Target{
    float2 p=float2(i.uv.x,1-i.uv.y)*2-1;
    float4 ink=_Sign<.5?stamp(p):buckler(p);
    #ifndef UNITY_COLORSPACE_GAMMA
     ink.rgb=GammaToLinearSpace(ink.rgb);
    #endif
    return ink;
   }
   ENDCG
  }
 }
}

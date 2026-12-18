Shader "Tome/Turn" {
 Properties {
  _Front("Recto",2D)="white"{}
  _Back("Verso",2D)="white"{}
  _Direction("Reading direction",Float)=1
  _Progress("Turn",Range(0,1))=0
  _Height("Page aspect",Float)=1.4
 }
 SubShader {
  Tags { "DisableBatching"="True" }
  Cull Off
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _Front,_Back;
  float _Direction,_Progress,_Height;

  // The first few degrees roll just the upper outside corner over a
  // diagonal cylinder. Its tangent joins the unturned part continuously.
  float Corner(float2 uv){
   return (uv.x-1+(uv.y-1)*_Height+.44)*.70710678;
  }
  float Curl(){
   return smoothstep(0,.07,_Progress)*(1-smoothstep(.11,.42,_Progress));
  }
  float Turn(){
   return saturate((_Progress-.07)/.93);
  }
  float3 Sheet(float2 uv){
   float2 p=float2(uv.x,(uv.y-.5)*_Height);
   float run=max(0,Corner(uv));
   float curvature=10.7*Curl()+.0001;
   float angle=run*curvature;
   p+=.70710678*(sin(angle)/curvature-run);
   float rise=(1-cos(angle))/curvature;

   // Integrate a changing tangent along the width so the printed surface
   // keeps its length. The top leads the bottom across the spine.
   float t=Turn(),lift=sin(t*UNITY_PI);
   float sweep=UNITY_PI*t+.31*lift*(uv.y-.5);
   float bend=1.63*lift;
   float start=sweep-.5*bend;
   float endAngle=start+bend*p.x;
   float halfArc=.5*bend*p.x;
   float lengthScale=halfArc<.001?1:sin(halfArc)/max(.00001,halfArc);
   float2 arc=p.x*lengthScale*float2(cos(start+halfArc),-sin(start+halfArc));
   arc-=rise*float2(sin(endAngle),cos(endAngle));
   return float3(arc.x*_Direction,p.y,arc.y);
  }
  ENDCG

  // The raised corner casts a small moving shadow onto the revealed sheet.
  Pass {
   ZWrite Off
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex shadowVert
   #pragma fragment shadowFrag
   struct ShadowOut {
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
    float rise:TEXCOORD1;
   };
   ShadowOut shadowVert(appdata_base v){
    ShadowOut o;
    o.uv=v.vertex.xy;
    float3 p=Sheet(o.uv);
    o.rise=max(0,-p.z);
    p.xy+=float2(.18,-.115)*o.rise;
    o.pos=UnityObjectToClipPos(float3(p.xy,.02));
    return o;
   }
   fixed4 shadowFrag(ShadowOut i):SV_Target{
    float2 edge=min(i.uv,1-i.uv)*float2(1,_Height);
    float feather=smoothstep(0,.045+.095*i.rise,min(edge.x,edge.y));
    return fixed4(.14,.045,.012,.42*feather*smoothstep(0,.095,i.rise));
   }
   ENDCG
  }
  Pass {
   ZWrite On
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   struct LeafOut {
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float3 view:TEXCOORD2;
   };
   LeafOut vert(appdata_base v){
    LeafOut o;
    o.uv=v.vertex.xy;
    float3 p=Sheet(o.uv);
    float3 tangent=Sheet(o.uv+float2(.001,0))-p;
    float3 up=Sheet(o.uv+float2(0,.001))-p;
    o.normal=normalize(cross(up,tangent)*_Direction);
    o.view=ObjSpaceViewDir(float4(p,1));
    o.pos=UnityObjectToClipPos(p);
    return o;
   }
   fixed4 frag(LeafOut i):SV_Target{
    float3 n=normalize(i.normal);
    float3 view=normalize(i.view);
    bool front=dot(n,view)>=0;
    float2 uv=float2(_Direction>0?i.uv.x:1-i.uv.x,i.uv.y);
    float4 page=front?tex2D(_Front,uv):tex2D(_Back,float2(1-uv.x,uv.y));
    clip(page.a-.025);
    if(!front)n=-n;
    float turn=sin(Turn()*UNITY_PI);
    float curl=Curl();
    float grazing=1-saturate(dot(view,n));
    float crease=Corner(i.uv);
    float shadow=curl*exp2(-abs(crease-.014)*19);
    float edge=curl*exp2(-abs(crease-.112)*33);
    float light=saturate(dot(n,normalize(float3(-.42,.45,-.8))));
    float weight=max(turn,curl*smoothstep(-.08,.1,crease));
    float spine=turn*exp2(-i.uv.x*12);
    page.rgb*=1+weight*(.36*(light-.8)-.115*grazing)-.29*shadow-.22*spine;
    page.rgb+=float3(1,.82,.5)*(.14*edge+.085*grazing*weight);
    return page;
   }
   ENDCG
  }
 }
}

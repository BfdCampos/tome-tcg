Shader "Tome/Cloth" {
 Properties { _Color("Color", Color)=(1,1,1,1) _Glow("Glow",Float)=0 }
 SubShader {
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Color;
   float _Glow;
   struct v2f {float4 pos:SV_POSITION;float3 normal:TEXCOORD0;float3 objectPos:TEXCOORD1;};
   v2f vert(appdata_base v){
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.objectPos=v.vertex.xyz;
    return o;
   }
   fixed4 frag(v2f i):SV_Target{
    float3 n=normalize(i.normal);
    float3 view=normalize(UNITY_MATRIX_V[2].xyz);
    if(dot(n,view)<0)n=-n;
    float3 sun=normalize(float3(-.62,.95,-.48));
    float d=dot(n,sun);
    float3 shade=lerp(float3(.46,.39,.60),float3(.89,.80,.81),smoothstep(-.28,.1,d));
    shade+=max(0,d)*float3(.23,.24,.16);
    float rim=pow(1-saturate(dot(n,view)),3);
    float sunward=saturate(dot(n,normalize(float3(-.84,.45,.16))));
    float3 rimLight=lerp(float3(.13,.13,.29),float3(.85,.58,.28),sunward);
    float3 col=_Color.rgb*shade+rimLight*rim;
    float spec=pow(saturate(dot(n,normalize(sun+view))),18);
    col+=spec*float3(.15,.095,.062);
    float grain=frac(sin(dot(floor(i.objectPos.xy*270),float2(113.5,83.13)))*43758.55);
    col+=(grain-.5)*.035;
    return fixed4(lerp(col,_Color.rgb,_Glow),1);
   }
   ENDCG
  }
 }
}

Shader "Tome/CastFace" {
 Properties {
  _MainTex("Carved button",2D)="white"{}
  _Region("Face",Vector)=(0,0,1,1)
  _School("Element",Float)=0
  _Strength("Activation",Float)=0
  _Moment("Time since hover",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Region;
   float _School,_Strength,_Moment;
   fixed4 frag(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float4 texel=tex2D(_MainTex,_Region.xy+uv*_Region.zw);
    float3 raw=texel.rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
     raw=LinearToGammaSpace(raw);
    #endif
    float light=dot(raw,float3(.27,.56,.17));
    float trim=smoothstep(-.02,.085,raw.r-raw.b);
    float3 neutral=light*float3(.95,1.08,1.20)+float3(.03,.04,.055);
    float3 metal=lerp(light*float3(1.11,1.06,.97),raw,.25+.70*_Strength);
    float3 dye=_School<.5?float3(.96,.16,.055):
               _School<1.5?float3(.045,.70,.26):float3(.035,.48,.99);
    float2 p=abs(uv-.5)*2;
    float rim=pow(saturate(p.y*1.44),4)*.18+.12*p.x;
    float sweep=exp2(-60*pow(abs(p.x-1.4*saturate(_Moment*1.4)),2));
    float3 coloured=dye*(.17+light*1.94+rim+.16*sweep)+light*.21;
    float3 result=lerp(lerp(neutral,coloured,_Strength),metal,trim);
    #ifndef UNITY_COLORSPACE_GAMMA
     result=GammaToLinearSpace(result);
    #endif
    return fixed4(result,texel.a);
   }
   ENDCG
  }
 }
}

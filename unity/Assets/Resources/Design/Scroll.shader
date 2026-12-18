Shader "Tome/QuestScroll" {
 Properties {
  _MainTex("Illuminated parchment",2D)="white"{}
  _Rule("Ink flourish",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Rule;
   struct Varyings {
    float4 position:SV_POSITION;
    float2 uv:TEXCOORD0;
    float2 detail:TEXCOORD1;
    float3 normal:TEXCOORD2;
   };
   Varyings vert(appdata_full v){
    Varyings o;
    o.position=UnityObjectToClipPos(v.vertex);
    o.uv=v.texcoord.xy;
    o.detail=v.texcoord1.xy;
    o.normal=UnityObjectToWorldNormal(v.normal);
    return o;
   }
   // Two fine, tapered pen strokes, with a lozenge at each nib.
   // UV coordinates keep the ornaments fixed to the curling vellum.
   float flourish(float2 uv){
    float full=step(1.5,_Rule);
    float x=abs(uv.x-.5)*1024;
    float y=abs(uv.y*768-lerp(284,517,full));
    float start=lerp(110,0,full);
    float t=saturate((x-start)/195);
    float stroke=max(y-lerp(5,0,t),start-x);
    float diamond=abs(x-start)+1.25*y-14;
    float mark=min(diamond,stroke+max(0,x-start-192));
    return 1-smoothstep(-3,3,mark);
   }
   fixed4 frag(Varyings i):SV_Target{
    float4 sheet=tex2D(_MainTex,i.uv);
    clip(sheet.a-.31);
    if(_Rule>.5&&i.detail.x<.5)
     sheet.rgb*=lerp(float3(1,1,1),float3(.52,.29,.16),flourish(i.uv));
    float3 n=normalize(i.normal);
    float3 lamp=normalize(float3(-.42,.65,-1));
    float diffuse=saturate(dot(lamp,n));
    float gloss=pow(saturate(dot(n,normalize(lamp+float3(0,0,-1)))),26);
    float brightness=lerp(.81+.23*diffuse,.57+.5*diffuse,i.detail.x);
    sheet.rgb*=brightness*(1-.31*i.detail.y);
    sheet.rgb+=float3(.24,.19,.105)*gloss*i.detail.x;
    return fixed4(sheet.rgb,1);
   }
   ENDCG
  }
 }
}

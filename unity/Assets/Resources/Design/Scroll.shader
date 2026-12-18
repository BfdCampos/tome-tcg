Shader "Tome/QuestScroll" {
 Properties {
  _MainTex("Illuminated parchment",2D)="white"{}
  _Rule("Ink flourish",Float)=0
  _BakeHeight("Paper bake",Float)=0
  _Roll("Past, future, opening, pitch",Vector)=(0,0,0,256)
 }
 SubShader {
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Rule,_BakeHeight;
   float4 _Roll;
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
    float x=abs(uv.x-.5)*1024;
    float y=abs(uv.y-284);
    float start=110;
    float t=saturate((x-start)/195);
    float stroke=max(y-lerp(5,0,t),start-x);
    float diamond=abs(x-start)+1.25*y-14;
    float mark=min(diamond,stroke+max(0,x-start-192));
    return 1-smoothstep(-3,3,mark);
   }
   fixed4 frag(Varyings i):SV_Target{
    // Bake one continuous strip. Reflect only the empty middle band of
    // parchment, retaining the two original rollers and a single wax seal.
    if(_BakeHeight>0){
     float y=i.uv.y*_BakeHeight;
     float extra=_BakeHeight-768;
     if(y>446+extra)y-=extra;
     else if(y>446)y=318+abs(frac((y-318)/256+.5)-.5)*256;
     return tex2D(_MainTex,float2((10+649*i.uv.x)/1536,(12+501*y/768)/1024));
    }
    // The end panels ride their rollers. The fixed middle window exposes
    // neighbouring goals one at a time, without moving the current goal.
    float2 feed=_Roll.xy*_Roll.w;
    float height=768+feed.x+feed.y;
    float y=i.uv.y*768;
    float anchor=382+feed.y;
    float middle=y+feed.y;
    bool upper=y>382;
    float endY=y+(upper?feed.x+feed.y-feed.x*_Roll.z:feed.y*_Roll.z);
    float margin=abs(y-382)-(upper?feed.x:feed.y)*_Roll.z;
    float panel=smoothstep(52,59,margin);
    if(i.detail.x>.5){
     middle=endY=y+(upper?feed.x+feed.y:0);
     panel=1;
    }
    float4 sheet=lerp(tex2D(_MainTex,float2(i.uv.x,middle/height)),
                      tex2D(_MainTex,float2(i.uv.x,endY/height)),panel);
    clip(sheet.a-.31);
    if(_Rule>.5&&i.detail.x<.5){
     float x=i.uv.x-.5;
     float ruling=flourish(float2(i.uv.x,endY))*panel;
     float dy=middle-anchor;
     float crossY=abs(dy-round(dy/_Roll.w)*_Roll.w-12*x-2*sin(12*x));
     float crossed=step(120,dy)*(1-panel)*(1-smoothstep(.32,.36,abs(x)))
                  *(1-smoothstep(3,7,crossY));
     sheet.rgb*=lerp(float3(1,1,1),float3(.52,.29,.16),max(ruling,crossed));
    }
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

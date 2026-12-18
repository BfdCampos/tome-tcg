Shader "Tome/QuestScroll" {
 Properties {
  _MainTex("Illuminated parchment",2D)="white"{}
  _Atlas("Roller artwork",2D)="white"{}
  _Rule("Ink flourish",Float)=0
  _BakeHeight("Paper bake",Float)=0
  _Roll("Past, future, strike, pitch",Vector)=(0,0,0,256)
  _Rival("Rival seal",Float)=0
  _Wrapped("Two line objective",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Atlas;
   float _Rule,_BakeHeight,_Rival,_Wrapped;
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
   float ribbon(float2 p,float2 root,float2 tip){
    float2 v=tip-root;
    float t=saturate(dot(p-root,v)/dot(v,v));
    return length(p-root-v*t)-lerp(6,8,t);
   }
   float waxMask(float2 p){
    float wax=length(p-float2(526,878))-42;
    float tails=min(ribbon(p,float2(504,899),float2(459,926)),
                    ribbon(p,float2(512,904),float2(493,943)));
    return 1-smoothstep(-1,2,min(wax,tails));
   }
   float4 tintSeal(float4 c,float2 p){
    // Change only the red pigment within the seal silhouette, leaving
    // its highlights, shadows and neighbouring vellum intact.
    float pigment=smoothstep(.016,.126,c.r-c.g-.97*(c.g-c.b));
    float3 plum=float3(.62*c.r+.38*c.b,.75*c.g+.16*c.r+.09*c.b,.86*c.r+.14*c.b);
    c.rgb=lerp(c.rgb,plum,_Rival*waxMask(p)*pigment);
    return c;
   }
   float4 atlas(float2 p){
    return tintSeal(tex2D(_MainTex,float2(p.x,1024-p.y)/float2(1536,1024)),p);
   }
   fixed4 frag(Varyings i):SV_Target{
    float2 feed=_Roll.xy*_Roll.w;
    // The seal is imprinted once beside the counter. Beyond the wax,
    // mirror only clean paper fibres into the extra length of the roll.
    if(_BakeHeight>0){
     float src=i.uv.y*_BakeHeight-feed.y;
     float paperY=318+abs(frac((src-318)/256+.5)-.5)*256;
     if(feed.y>0&&src<318){
      // The illustrated seal straddles the original spindle. Transfer
      // its wax and both ribbon tails onto the unbroken paper beneath.
      float2 p=float2(10+649*i.uv.x,1012-501*src/768);
      float4 ground=tex2D(_MainTex,float2(p.x,12+501*paperY/768)/float2(1536,1024));
      return lerp(ground,atlas(p),waxMask(p));
     }
     if(feed.x>0&&src>446)src=paperY;
     return atlas(float2(10+649*i.uv.x,1012-501*src/768));
    }
    float height=768+feed.x+feed.y;
    float y=i.uv.y*768;
    // The ink coordinates never depend on release. Each spindle uncovers
    // more of this same strip as the two mesh boundaries advance.
    float4 sheet=tex2D(_MainTex,float2(i.uv.x,(y+feed.y)/height));
    if(i.detail.x>.5){
     float2 px=float2(10,12)+i.uv*float2(649,501);
     if(feed.y>0&&px.y<155)px.x-=94*smoothstep(435,452,px.x)*(1-smoothstep(519,545,px.x));
     sheet=tintSeal(tex2D(_Atlas,px/float2(1536,1024)),float2(px.x,1024-px.y));
     // A narrow glint travels round the wound leaf with its painted grain.
     float fold=abs(frac(i.uv.y*9.3+i.uv.x*.13)-.5);
     sheet.rgb*=1+i.detail.y*(.33*exp(-fold*20)-.28*exp(-abs(fold-.13)*25));
    }else if(_Rule>.5){
     float x=i.uv.x-.5;
     float ruling=flourish(float2(i.uv.x,y));
     float dy=y-382-76;
     float crossY=abs(dy-round(dy/_Roll.w)*_Roll.w-12*x-2*sin(12*x));
     float crossed=step(120,dy)*(1-smoothstep(.32,.36,abs(x)))
                  *(1-smoothstep(3,7,crossY));
     sheet.rgb*=lerp(float3(1,1,1),float3(.52,.29,.16),max(ruling,crossed));
     // Sweep a nib across the same fixed ink coordinates as the task.
     // Both strokes track the type baselines for a wrapped objective.
     float nib=lerp(-.37,.37,_Roll.z);
     float strokeY=abs(abs(y-382-12*x-2*sin(12*x))-27.3*_Wrapped);
     float stroke=(1-smoothstep(3,7,strokeY))*(1-smoothstep(.32,.36,abs(x)));
     stroke*=1-smoothstep(nib-.008,nib+.008,x);
     sheet.rgb*=lerp(float3(1,1,1),float3(.46,.22,.12),stroke);
    }
    clip(sheet.a-.31);
    float3 n=normalize(i.normal);
    float3 lamp=normalize(float3(-.42,.65,-1));
    float diffuse=saturate(dot(lamp,n));
    float gloss=pow(saturate(dot(n,normalize(lamp+float3(0,0,-1)))),26);
    float brightness=lerp(.81+.23*diffuse,.57+.5*diffuse,i.detail.x);
    sheet.rgb*=brightness*(1-.31*i.detail.y*(1-i.detail.x));
    sheet.rgb+=float3(.24,.19,.105)*gloss*i.detail.x;
    return fixed4(sheet.rgb,1);
   }
   ENDCG
  }
 }
}

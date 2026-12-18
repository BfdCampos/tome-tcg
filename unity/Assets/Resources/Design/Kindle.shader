Shader "Tome/Kindle" {
 Properties {
  _MainTex("Source",2D)="white"{}
  _Moment("Seconds",Float)=0
  _Spread("Page turn",Range(0,1))=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"

   float _Moment,_Spread;

   float hash21(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
   }
   float brush(float2 p){
    float2 cell=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(hash21(cell),hash21(cell+float2(1,0)),f.x),
                lerp(hash21(cell+float2(0,1)),hash21(cell+1),f.x),f.y)-.5;
   }
   float merge(float a,float b,float softness){
    // Smooth maximum of the two heat fields: keep the hotter tongue.
    float join=saturate(.5+.5*(b-a)/softness);
    return lerp(a,b,join)+softness*join*(1-join);
   }
   // Each lick has a broad root, a bending waist and an independently
   // fluttering tip. The signed heat field is continuous across the roots.
   float lick(float2 p,float root,float width,float height,float lean,float phase,float t){
    float pulse=t*7.5+phase;
    height*=1+.094*sin(pulse)+.047*sin(pulse*1.77);
    float u=max(0,p.y)/height;
    float v=saturate(u);
    float axial=root+v*lean+width*v*(.47*sin(7*v-pulse)+.26*sin(12*v-1.29*pulse));
    float taper=(1-u)*(.91+.21*sin(7*v-pulse*.78));
    float sides=abs(p.x-axial)/width;
    return (taper-sides)*.41;
   }
   float coverage(float d){
    float w=max(.014,.6*fwidth(d));
    return smoothstep(-w,w,d);
   }
   float spark(float2 p,float seed,float root,float height,float t){
    float age=frac(seed+t*1.63);
    float2 q=p-float2(root+.086*sin(seed*37+age*5),height+.29*age);
    q.x+=q.y*.48*cos(seed*12+age*6);
    float size=4*age*(1-age);
    return coverage(.031*size-length(q*float2(.92,.55)))*size;
   }

   float4 frag(v2f_img i):SV_Target{
    float t=_Moment,s=saturate(_Spread);
    float2 size=lerp(float2(17.5,75),float2(45,45),s);
    float2 p=(i.uv-float2(.5,.10))*float2(110,90)/size;
    // Advect the brush strokes upward through the silhouette. The base
    // stays pinned to the cover while the tips roll in the air above it.
    float2 wind=p*float2(2.8+1.9*s,3.1)-float2(t*.47,t*3.6);
    float swell=brush(wind);
    float fibres=brush(wind*2.43+float2(7,t*.9));
    float2 q=p;
    q.x+=(.21*swell+.065*fibres)*saturate(p.y*2.4);
    q.y+=.065*swell+.021*fibres;

    float middle=lick(q,-.06,.55-.16*s,.94-.14*s,.12,1.4,t);
    float left=lick(q,-.43,.39-.08*s,.54+.37*s,-.10,4.3,t);
    float right=lick(q,.45,.41-.08*s,.72-.09*s,.09,.2,t);
    float flame=merge(merge(middle,left,.17),right,.14);
    float farLeft=lick(q,-.76,.21,.32+.11*s,-.06,2.4,t);
    float farRight=lick(q,.74,.24,.38+.14*s,.092,5.2,t);
    flame=merge(flame,max(farLeft,farRight),.11);
    // A molten ribbon connects the tongues where they meet the book.
    float foot=.37-.37*p.x*p.x-1.39*q.y;
    flame=merge(flame,foot,.105);
    flame+=.049*swell+.036*fibres;
    float lower=p.y+.041-.057*p.x*p.x+.023*swell+.012*fibres;
    float boundary=min(flame,lower*2.8);
    float body=coverage(boundary);

    float heat=flame+.065*swell+.028*fibres-.074*p.y;
    float3 paint=lerp(float3(.94,.095,.015),float3(1,.29,.014),smoothstep(.002,.094,heat));
    paint=lerp(paint,float3(1,.61,.016),smoothstep(.075,.16,heat));
    paint=lerp(paint,float3(1,.905,.085),smoothstep(.15,.22,heat));
    paint=lerp(paint,float3(1,.995,.63),smoothstep(.255,.39,heat));
    // Small detached flecks follow the rising air, rather than all
    // sprouting at the same instant as the page opens.
    float sparks=max(spark(p,.17,-.76,.39,t),spark(p,.64,.78,.53,t));
    sparks=max(sparks,spark(p,.97,-.32,.64,t));
    paint=lerp(paint,float3(1,.8,.095),sparks);
    body=max(body,sparks);

    float2 radius=p*float2(.96,1.37)-float2(0,.16);
    float glow=.44*exp2(-2.75*dot(radius,radius))+.37*exp2(10*min(0,boundary));
    float halo=glow*(1-body);
    float3 color=(paint*body+float3(1,.32,.024)*halo)/max(body+halo,.00001);
    float2 margin=min(i.uv,1-i.uv);
    float fade=smoothstep(0,.055,min(margin.x,margin.y));
    return float4(color,(body+halo)*fade);
   }
   ENDCG
  }
 }
}

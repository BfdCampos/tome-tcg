Shader "Tome/Frontispiece" {
 Properties {
  _MainTex("Woven playmat",2D)="white"{}
  _Moment("Elapsed seconds",Float)=0
  _Deal("Opening hand",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Moment, _Deal;

   // Distances in screen widths, measured in from the edge of the painting.
   float cloud(float2 p,float drift){
    p.x+=drift;
    float d=length(p-float2(-.025,.022))-.155;
    d=min(d,length(p-float2(.099,-.012))-.107);
    d=min(d,length(p-float2(.202,-.043))-.069);
    d=min(d,length(p-float2(.254,-.061))-.043);
    float2 tail=(p-float2(.164,-.087))*float2(.22,1);
    d=min(d,length(tail)-.049);
    float wash=1-smoothstep(-.030,.033,d);
    float rim=1-smoothstep(-.016,.008,d);
    return (wash*.68+rim*.32)*smoothstep(-.146,-.025,p.y);
   }

   float glints(float2 p,float t){
    float2 cell=floor(p);
    float seed=frac(dot(frac(cell*float2(.731,.613)),float2(27.13,19.72)));
    float2 centre=.24+.52*frac(seed*float2(31.94,11.2));
    float2 v=abs(frac(p)-centre-.052*sin(t*float2(.51,.68)+seed*17));
    float pulse=saturate(.5+.5*cos(seed*51+t*(1.6+seed)));
    float scale=.72+.46*pulse;
    float r=length(v);
    float star=r+4.6*min(v.x,v.y*.8);
    float dust=1-smoothstep(.004,.026,r);
    float ray=1-smoothstep(.059*scale,.113*scale,star);
    return pulse*pulse*max(dust,ray*step(.64,seed));
   }

   fixed4 frag(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float x=uv.x, y=uv.y, t=_Moment;
    float2 p=uv*float2(1,2.168);
    float3 paper=tex2D(_MainTex,uv).rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
     paper=LinearToGammaSpace(paper);
    #endif
    float fibre=clamp(paper.g-.265,-.12,.12)*(1-smoothstep(-.05,.17,paper.r-paper.b));
    float vignette=saturate(dot(uv-.5,uv-.5)*1.75);
    float3 mist=float3(.886,.953,.985);
    float3 warm=float3(1,.985,.917);
    float3 sky=lerp(float3(.96,.987,1),float3(.48,.798,.963),smoothstep(.63,1.075,y));
    float2 sun=(p-float2(.32,1.58))*float2(1,1.38);
    sky=lerp(sky,warm,.57*exp2(-7*dot(sun,sun)));
    float airy=cloud((p-float2(0,1.812))*1.13,.033*sin(t*.18));
    airy+=cloud((float2(1-p.x,p.y)-float2(0,1.701))*.91,.04*cos(t*.134));
    airy+=.52*cloud((float2(1-p.x,p.y)-float2(0,2.033))*1.51,.055*sin(t*.156));
    sky=lerp(sky,float3(1,.998,.975),saturate(airy)*.79);
    float3 colour;
    if(_Deal>.5){
     float3 vellum=lerp(float3(.962,.983,.997),float3(.784,.904,.97),vignette);
     colour=lerp(vellum,sky,.24);
     colour=lerp(colour,warm,.23*(1-vignette));
    }else{
     // Broad, receding washes of turquoise. The sunlit ridge stays above
     // both pairs of feet, leaving an uninterrupted slope for their shadows.
     float farHill=.69+.023*cos(x*6.8+.54)+.011*sin(x*18.9)+.004*cos(x*29);
     float nearHill=.652+.031*cos(x*5.25+1.24)+.006*cos(x*16.7);
     float ridge=.621+.023*x+.012*cos(x*4.88+.49);
     float3 farBank=lerp(float3(.846,.953,.94),float3(.647,.848,.889),smoothstep(.617,.733,y));
     float3 nearBank=lerp(float3(.875,.965,.872),float3(.552,.803,.79),smoothstep(.568,.685,y));
     colour=lerp(sky,farBank,1-smoothstep(-.009,.01,y-farHill));
     colour=lerp(colour,nearBank,1-smoothstep(-.006,.007,y-nearHill));
     float3 field=lerp(float3(.64,.851,.773),float3(.899,.961,.744),smoothstep(.406,.649,y+.018*cos(x*7.4)));
     float light=.5+.5*sin(x*6.9+y*32+.53*sin(x*8-y*4));
     field+=float3(.032,.021,.009)*light;
     field=lerp(field,warm,.38*exp2(-100*abs(y-ridge)));
     colour=lerp(colour,field,1-smoothstep(-.004,.003,y-ridge));
     float3 veil=lerp(mist,warm,.50*(1-vignette));
     colour=lerp(veil,colour,smoothstep(.283,.488,y+.015*sin(x*5)));
     colour+=glints(p*5.75,t)*float3(.46,.36,.22)*smoothstep(.34,.47,y);
    }
    colour+=fibre*float3(.112,.103,.086);
    #ifndef UNITY_COLORSPACE_GAMMA
     colour=GammaToLinearSpace(saturate(colour));
    #endif
    return fixed4(saturate(colour),1);
   }
   ENDCG
  }
 }
}

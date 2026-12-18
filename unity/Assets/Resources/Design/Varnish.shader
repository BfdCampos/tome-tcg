Shader "Tome/Varnish" {
 Properties {
  _MainTex("Page stack",2D)="white"{}
  _Style("Plain, sun, moon",Float)=0
  _Moment("Seconds",Float)=0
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
   float _Style,_Moment;

   float mark(float d,float aa){return 1-smoothstep(-aa,aa,d);}
   float ring(float r,float radius,float width,float aa){
    return mark(abs(r-radius)-width,aa);
   }
   float star(float2 p,float size,float aa){
    float2 a=abs(p)*float2(1.16,.86);
    float cut=max(a.x,a.y)+2.25*min(a.x,a.y);
    return mark((cut-size)*.45,aa);
   }
   // Long compass needles are shaded on one side like an engraved plate.
   float needle(float2 p,float lengthY,float aa){
    float y=p.y-27;
    float side=abs(p.x)+abs(y)*2.9/lengthY;
    float outline=mark(side-2.9,aa);
    float hatch=mark(max(side-2.13,-p.x),aa);
    return outline*(1-.81*hatch);
   }
   float compass(float2 p,float r,float a,float aa){
    float2 q=abs(p);
    float dial=max(ring(r,25.5,.32,aa),ring(r,28.1,.51,aa));
    float ticks=max(abs(r-26.8)-.83,abs(sin(32*a))-.21);
    dial=max(.80*dial,.72*mark(ticks,aa));
    float winds=max(needle(q,11.4,aa),needle(q.yx,6.2,aa));
    float dotR=length(q-19.85);
    dial*=smoothstep(2,3,dotR);
    float bearings=max(ring(dotR,1.68,.37,aa),mark(.01+dotR-.81,aa));
    return max(max(dial,winds),max(bearings,mark(length(q-float2(0,41))-.96,aa)));
   }
   float sun(float2 p,float r,float a,float aa){
    float ink=compass(p,r,a,aa);
    // Eight straight rays and eight swept rays around a pierced sun disk.
    float t=saturate((r-11)/11.8);
    float pointed=abs(sin(4*a))*r*.25-2.51*(1-t);
    float swept=abs(cos(4*a+.69*sin(4.6*t)))*r*.25-1.76*(1-1.18*t);
    float rays=mark(max(max(11.2-r,r-22.8),min(pointed,swept)),aa);
    ink=max(ink,max(rays,ring(r,11.53,.73,aa)));
    float disk=mark(r-9.55,aa);
    float etch=ring(r,7.48,.29,aa)+.49*mark(abs(sin(18*a))-.23,aa)*smoothstep(7.7,9,r);
    etch=max(etch,star(p,5.33,aa)*(1-mark(r-1.06,aa)));
    return max(ink,disk*(1-.93*saturate(etch)));
   }
   float moon(float2 p,float r,float a,float aa){
    float2 q=abs(p);
    float orbit=ring(length(float2(.84*p.x+.54*p.y,(-.54*p.x+.84*p.y)*2.25)),31,.41,aa);
    float halo=ring(r,25.7,.48,aa);
    float dots=mark(length(float2(r-28.8,1.6*sin(16*a)))-.66,aa);
    float ink=max(.81*halo,max(.72*dots,orbit*smoothstep(21,23,r)));
    float2 local=p+float2(1.8,.27);
    float outer=length(local),bite=length(local-float2(9.7,5.5));
    float crescent=mark(max(outer-18.7,16.4-bite),aa);
    float fine=max(ring(outer,16.92,.34,aa),ring(bite,18.02,.32,aa));
    float pinholes=.58*mark(length(float2(outer-15.1,1.92*sin(a*13)))-.59,aa);
    ink=max(ink,crescent*(1-.81*max(fine,pinholes)));
    float stars=max(star(p-float2(7.2,5.6),7.3,aa),star(p-float2(15,-5),3.9,aa));
    stars=max(stars,star(p-float2(2.7,16.7),2.62,aa));
    float pole=star(float2(q.x,q.y-35.5),6.73,aa);
    pole=max(pole,mark(length(q-float2(8.6,32.7))-.96,aa));
    return max(ink,max(stars,pole));
   }
   float4 frag(v2f_img i):SV_Target{
    float4 page=tex2D(_MainTex,i.uv);
    if(_Style<.5)return page;
    // Coordinates relative to the front sheet, clear of both folded corners.
    float2 p=(i.uv-float2(.495,.515))*float2(100,142);
    float aa=max(.052,.61*max(length(ddx(p)),length(ddy(p))));
    float r=length(p),a=atan2(p.y,p.x+.00001);
    float ink=_Style<1.5?sun(p,r,a,aa):moon(p,r,a,aa);
    float3 stain=_Style<1.5?float3(.59,.263,.068):float3(.29,.199,.176);
    float grain=sin(13*p.x+4*p.y)*sin(p.x*5.41-p.y*15.9);
    float sweep=dot(p,float2(.89,.455))-63*sin(_Moment*.84)+.68*grain;
    float amber=.36*exp(-.013*sweep*sweep)+.40*exp(-.18*sweep*sweep);
    float3 varnish=lerp(page.rgb*stain,float3(1,.8,.32),amber);
    page.rgb=lerp(page.rgb,varnish,ink*(.94+.052*grain));
    return page;
   }
   ENDCG
  }
 }
}

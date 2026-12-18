Shader "Tome/Vitality" {
 Properties {
  _MainTex("Source",2D)="white"{}
  _Rival("Rival",Float)=0
  _Life("Health",Range(0,1))=1
  _Lag("Damage trail",Range(0,1))=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float _Rival,_Life,_Lag;

   float hash(float2 cell){
    float3 q=frac(cell.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
   }
   float mottling(float2 p){
    float2 a=floor(p),s=frac(p);
    s=s*s*(3-2*s);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),s.x),
                lerp(hash(a+float2(0,1)),hash(a+1),s.x),s.y);
   }
   float panel(float2 q,float2 halfSize,float radius){
    float2 d=abs(q)-halfSize+radius;
    return length(max(d,0))+min(max(d.x,d.y),0)-radius;
   }
   float cover(float d){
    float w=max(.115,.56*fwidth(d));
    return 1-smoothstep(-w,w,d);
   }
   float ridge(float d,float width){
    return exp2(-d*d/(width*width));
   }
   // A rolled brass lip catches the window above the left shoulder. A
   // darker outside edge and a fine reflected line define its thickness.
   float3 brass(float2 p,float depth,float facing,float wear){
    float streak=p.x-.57*p.y;
    float window=.5+.5*cos(streak*.16+.51*sin(streak*.29));
    float shine=ridge(streak-32,3)+ridge(streak-119,5)+ridge(streak-149,1.8);
    float soft=saturate(.34+.22*facing+.24*window+.16*wear);
    float3 metal=lerp(float3(.40,.16,.065),float3(1,.78,.31),soft);
    float glint=ridge(depth-.39+.12*facing,.21);
    metal+=float3(.42,.46,.42)*glint*(.78+.24*facing+.47*shine);
    metal+=float3(.18,.13,.08)*ridge(depth-.78,.11)*window;
    metal*=1-.29*smoothstep(.72,.96,depth);
    return saturate(metal+float3(.20,.18,.12)*shine);
   }

   float3 tray(float2 p,float outline,float wear){
    float2 q=p-float2(86,36.5);
    float3 rim=brass(p,-outline*.52,-q.y*.094,wear);
    float3 frame=lerp(float3(.19,.085,.052),rim,cover(outline+.54));
    float inset=panel(q,float2(43.25,8.85),6.35);
    float grain=mottling(float2(p.x*.14,p.y*1.1+.58*sin(p.x*.18)));
    float3 leather=lerp(float3(.21,.114,.086),float3(.168,.094,.155),_Rival);
    leather+=float3(.048,.034,.025)*(wear+grain-.5);
    leather*=.57+.43*smoothstep(.2,3.2,-inset);
    leather+=float3(.075,.046,.015)*ridge(q.y-6.8,.55);
    // A recessed joint between the two settings, with a gilt bevel.
    float cut=abs(q.x+1.3);
    float joint=1-smoothstep(3.7,7.7,abs(q.y));
    leather*=1-.47*cover(cut-.76)*joint;
    leather+=float3(.38,.21,.067)*ridge(q.x+.92,.36)*joint;
    frame=lerp(frame,leather,cover(inset));
    return frame*(.43+.57*smoothstep(26,31,p.y));
   }

   float3 enamel(float2 p,float d,float front,float wear){
    float y=(p.y-9)/15;
    float bounce=ridge(y-.83,.16);
    float light=.13+.73*(1-smoothstep(.02,.93,y))+.23*bounce;
    light+=.023*wear+.035*cos(p.x*.115+.8*y);
    float3 dark=lerp(float3(.89,.375,.022),float3(.305,.062,.552),_Rival);
    float3 bright=lerp(float3(1,.893,.245),float3(.72,.348,.96),_Rival);
    float3 fill=lerp(dark,bright,saturate(light));
    // Internal refraction follows the curved glass ends as well as the level.
    float inside=max(d,front);
    fill*=.78+.22*smoothstep(.05,1.65,-inside);
    float lip=ridge(inside+1.22,.58);
    float sheen=lip*(.39+.61*(1-smoothstep(.12,.48,y)));
    sheen+=.26*ridge(y-.175,.11)*(.62+.38*cos(p.x*.081));
    sheen+=.22*ridge(p.x-.38*p.y-38,2.7)*ridge(y-.19,.22);
    fill=lerp(fill,float3(1,.985,.80),.63*saturate(sheen));
    fill+=float3(.085,.062,.035)*bounce;
    return saturate(fill);
   }

   float4 frag(v2f_img i):SV_Target{
    float2 p=float2(i.uv.x,1-i.uv.y)*float2(170,52);
    float2 q=p-float2(89.5,16.5);
    float plate=panel(p-float2(86,36.5),float2(45,10.5),8.2);
    float frame=panel(q,float2(75.5,10.5),10.5);
    float glass=panel(p-float2(90,16.5),float2(73,7.5),7.5);
    float wear=.62*(mottling(p*.69)-.5)+.38*(mottling(p*2.3)-.5);
    float3 lower=tray(p,plate,wear);
    float3 metal=brass(p,-frame/2.53,-q.y*.09,wear);
    float3 bar=lerp(float3(.228,.097,.057),metal,cover(frame+.57));
    bar=lerp(bar,float3(.19,.069,.049),cover(glass-.54));
    float3 recess=lerp(float3(.255,.102,.071),float3(.185,.09,.203),_Rival);
    recess*=.5+.5*smoothstep(.2,3.7,-glass);
    recess+=float3(.096,.052,.024)*ridge(q.y-5.9,.7);

    float life=saturate(_Life),lag=saturate(_Lag);
    // Keep a slim rounded meniscus, with no minimum width on a lethal hit.
    float curve=1.95*pow(saturate(abs(q.y)/7.5),2.6);
    float front=p.x-17-146*life+curve;
    float trail=p.x-17-146*lag+curve;
    float3 impact=lerp(float3(.94,.29,.065),float3(1,.865,.58),saturate(.56-.053*q.y));
    float3 liquid=lerp(recess,impact,cover(trail)*step(.0001,lag));
    liquid=lerp(liquid,enamel(p,glass,front,wear),cover(front)*step(.0001,life));
    bar=lerp(bar,liquid,cover(glass));

    float a=cover(frame),b=cover(plate)*(1-a);
    float alpha=a+b;
    return float4((a*bar+b*lower)/max(.00001,alpha),alpha);
   }
   ENDCG
  }
 }
}

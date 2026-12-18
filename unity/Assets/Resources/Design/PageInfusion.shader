Shader "Tome/PageInfusion" {
 Properties {
  _MainTex("Composed spell page",2D)="white"{}
  _Element("Element",Float)=0
  _Strength("Infusion",Range(0,1))=1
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
   float _Element,_Strength,_Moment;

   float hash21(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
   }
   float field(float2 p){
    float2 b=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(hash21(b),hash21(b+float2(1,0)),f.x),
                lerp(hash21(b+float2(0,1)),hash21(b+1),f.x),f.y);
   }
   // Integrate missing paper in the last 24 source pixels, including fibres
   // and notches. A slightly filtered read keeps the liquid meniscus smooth.
   float hem(float x){
    float gap=0;
    [unroll] for(int k=0;k<8;k++){
     gap+=1-tex2Dlod(_MainTex,float4(x/288.,(k+.5)*3/416.,0,1)).a;
    }
    return gap*3;
   }
   float4 over(float4 baseCol,float3 dye,float opacity){
    float remain=baseCol.a*(1-opacity);
    float a=opacity+remain;
    return float4((dye*opacity+baseCol.rgb*remain)/max(a,.00001),a);
   }

   float4 ignite(float4 page,float2 p,float h,float strength){
    float t=_Moment;
    float flank=smoothstep(84,130,abs(p.x-144));
    float reach=(.48+.52*strength)*(1+.78*flank);
    // Advect broad swirls upward. A second current shears them into curling tips.
    float2 current=float2(p.x/19,p.y/33-t*2.8);
    current.x+=.85*(field(current*.62+3)-.5)+.18*sin(p.y*.14-t*6);
    float eddy=field(current);
    float grain=field(current*2.35+float2(7,t));
    float heat=.72*eddy+.28*grain;
    float crest=.82*(6+44*heat*heat)*reach;
    float d=(h-crest)/.82;
    float burn=1-smoothstep(0,10,d);
    float coal=1-smoothstep(1,8,d+4*grain);
    page.rgb=lerp(page.rgb,float3(.69,.24,.08),burn*strength*.85);
    page.rgb=lerp(page.rgb,float3(.24,.065,.03),coal*strength);

    float foot=h+4+4*grain;
    float body=smoothstep(-2,1,foot)*(1-smoothstep(-3,1,d));
    float core=saturate((crest-h)/(crest+2)+.22*(grain-.5));
    float3 flame=lerp(float3(1,.15,.018),float3(1,.64,.035),smoothstep(.02,.58,core));
    flame=lerp(flame,float3(1,1,.72),smoothstep(.53,.94,core));
    float halo=exp2(-.17*max(-foot,d));
    page=over(page,float3(1,.35,.025),.42*saturate(halo)*strength);
    page=over(page,flame,body*strength);

    // Two rising embers peel away at the outside corners, clear of the ink.
    float right=step(144,p.x);
    float life=frac(t*1.24+right*.52);
    float2 spark=float2(lerp(26,262,right)+9*sin(life*5+right*3),18+life*62);
    float dist=length((p-spark)*float2(1,.61));
    float flicker=strength*4*life*(1-life);
    page=over(page,float3(1,.31,.02),.7*exp2(-.32*dist)*flicker);
    return over(page,float3(1,.99,.55),(1-smoothstep(1,2.7,dist))*flicker);
   }

   float4 soak(float4 page,float2 p,float h,float strength){
    float t=_Moment;
    float wave=field(float2(p.x*.055,t*.9));
    float stain=h-10-16*wave-4*sin(.16*p.x+t*3);
    float3 wet=page.rgb*float3(.47,.83,.96)+float3(.01,.09,.18);
    page.rgb=lerp(page.rgb,wet,strength*(1-smoothstep(-8,9,stain)));
    float ripple=1-smoothstep(.2,2.4,abs(stain+6));
    page.rgb+=float3(.42,.41,.31)*ripple*wave*strength;

    // Each bead grows against its own fixed fibre. After the neck pinches
    // shut, the rounded drop accelerates independently of the torn outline.
    float lane=floor(p.x/48);
    float seed=hash21(float2(lane,13));
    float root=lane*48+15+18*seed;
    float phase=frac(t*(.57+.32*seed)+lane*.618);
    float grow=smoothstep(0,.64,phase);
    float fall=saturate((phase-.64)/.36);
    float radius=(5+3.3*seed)*grow*(.64+.36*strength);
    float dx=p.x-root;
    float depth=hem(root)-p.y;
    float center=3+grow*12+fall*fall*130;
    float2 q=float2(dx,(depth-center)*.86)/max(radius,.1);
    float cap=length(q)-1;
    float tail=saturate(-q.y*.6);
    float drop=cap+tail*abs(q.x)*.85;
    float bead=drop*max(radius,.1);
    float bridge=abs(dx)-radius*(.30+.44*saturate(1-depth/10));
    bridge=max(bridge,max(-depth-3,depth-center));
    bridge+=smoothstep(.61,.72,phase)*13;
    float stream=min(bead,bridge);
    float pool=abs(h-1.4)-4-2*wave;
    float join=saturate(.5+.5*(pool-stream)/4);
    float dist=lerp(pool,stream,join)-4*join*(1-join);
    float alpha=1-smoothstep(-.8,.8,dist);
    float3 water=lerp(float3(.025,.30,.67),float3(.055,.72,.98),smoothstep(.1,3,-dist));
    float glint=1-smoothstep(.09,.34,length(q+float2(.32,.35)));
    float rim=smoothstep(.15,.78,q.y)*(1-smoothstep(.7,1,cap+1));
    float gleam=(1-smoothstep(.2,1.9,abs(h-3-2*wave)))*(.47+.53*sin(p.x*.18+t*4));
    water=lerp(water,float3(.91,1,1),saturate(gleam+glint+.78*rim));
    return over(page,water,alpha*strength*.96*smoothstep(-102,-83,p.y));
   }

   float4 frag(v2f_img i):SV_Target{
    // Page pixels measured upward from its bottom. The extra 104 pixels
    // below it stay transparent apart from light and falling water.
    float2 uv=float2(i.uv.x,(i.uv.y-.2)*1.25);
    float2 p=uv*float2(288,416);
    float4 page=tex2Dlod(_MainTex,float4(uv.x,max(uv.y,.5/416.),0,0));
    if(p.y<0)page=0;
    if(p.y>110 || _Strength<=0)return page;
    float edge=hem(p.x);
    float strength=saturate(_Strength)*smoothstep(1,10,min(p.x,288-p.x))
                  *(1-smoothstep(17,24,edge))*(1-smoothstep(90,110,p.y));
    if(_Element<.5)return ignite(page,p,p.y-edge,strength);
    if(_Element>1.5)return soak(page,p,p.y-edge,strength);
    return page;
   }
   ENDCG
  }
 }
}

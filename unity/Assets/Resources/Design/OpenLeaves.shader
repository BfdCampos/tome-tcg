Shader "Tome/OpenLeaves" {
 Properties {
  _Side("Left or right",Float)=0
  _School("Element",Float)=0
  _Rival("Rival",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float _Side,_School,_Rival;
   struct Leaf {
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
    float3 normal:TEXCOORD1;
   };
   Leaf vert(appdata_base v){
    Leaf o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.texcoord.xy;
    o.normal=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
    return o;
   }
   float grain(float2 p){
    float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
    v+=dot(v,v.yzx+33.33);
    return frac((v.x+v.y)*v.z)-.5;
   }
   float noise(float2 p){
    float2 k=floor(p),t=frac(p);
    t=t*t*(3-2*t);
    return lerp(lerp(grain(k),grain(k+float2(1,0)),t.x),
                lerp(grain(k+float2(0,1)),grain(k+1),t.x),t.y);
   }
   float ink(float d,float aa){return 1-smoothstep(-aa,aa,d);}
   float3 gold(float light){
    float3 g=lerp(float3(.48,.202,.035),float3(.98,.66,.112),saturate(light*1.46));
    return lerp(g,float3(1,.967,.635),smoothstep(.62,1,light));
   }
   // A pair of curled tendrils springs from each corner of the gold rule.
   float flourish(float2 p){
    float2 q=float2(max(p.x,p.y),min(p.x,p.y));
    float stem=max(abs(q.y-.34*q.x)-.025,abs(q.x-.19)-.19);
    float2 c=q-float2(.442,.158);
    float r=length(c);
    float arc=max(abs(r-.112)-.025,min(c.x,-c.y-.025));
    float bud=length(c-float2(-.087,.048))-.045;
    float lozenge=abs(q.y)+.71*abs(q.x-.946)-.049;
    float spur=max(abs(q.y)-.023,abs(q.x-.46)-.47);
    float bead=min(length(q)-.041,length(q-.284)-.027);
    return min(min(stem,min(arc,bud)),min(bead,min(lozenge,spur)));
   }
   float cut(float2 p){
    float x=abs(p.x);
    if(_School<.5)return max(x-.5,(p.y-1.35-.80*x)*.78);
    if(_School<1.5)return max(x-.5,(p.y-1.75+1.15*x)*.66);
    return length(float2(x,max(0,p.y-1.25)))-.5;
   }
   // Local emblem coordinates are upright, in units of the ribbon width.
   float emblem(float2 p){
    if(_School<.5){
     float t=saturate((p.y+.38)/.83);
     float flame=abs(p.x-.081*sin(t*7))-.185*(1-t*t);
     float2 q=float2(abs(p.x),p.y);
     float fork=length((q-float2(.197,-.09))*float2(1.05,.56))-.096;
     float toe=length(float2(p.x,(p.y+.147)*1.04))-.253;
     float d=min(min(toe,fork),max(flame,max(-p.y-.353,p.y-.45)));
     return max(d,.083-length((p-float2(.01,-.286))*float2(1,.61)));
    }
    if(_School<1.5){
     float2 q=float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);
     float leaf=length(float2(abs(q.x)+.336,q.y))-.536;
     float stem=max(abs(q.x)-.021,abs(q.y+.375)-.12);
     float vein=max(abs(q.x)-.018,abs(q.y+.026)-.27);
     float veinlet=max(abs(q.y-.70*abs(q.x)+.042)-.024,abs(q.x)-.153);
     return min(stem,max(leaf,-min(vein,veinlet)));
    }
    float bowl=length(p-float2(0,-.125))-.257;
    float taper=max((abs(p.x)+.535*p.y-.224)*.88,-p.y-.015);
    return min(bowl,taper);
   }
   float3 bookmark(float3 paper,float2 uv,float aa,float fleck,float spec){
    float2 p=float2(uv.x-.8,1-uv.y)/.12;
    float shadow=cut(p-float2(.045,.082));
    paper*=1-.38*(1-smoothstep(-.03,.118,shadow));
    float d=cut(p);
    float3 dye=_School<.5?float3(.757,.051,.036):
               _School<1.5?float3(.18,.423,.062):float3(.029,.268,.707);
    dye*=lerp(float3(1,1,1),float3(.92,.83,.98),_Rival);
    float fold=.81+.13*cos(p.x*9)+.23*exp(-p.y*8)+fleck*.185;
    float3 thread=gold(.69+.2*sin(14*p.x+5*p.y)+fleck*.17+.18*spec);
    float3 fabric=lerp(float3(.24,.091,.016),thread,ink(d+.022,aa));
    fabric=lerp(fabric,dye*fold,ink(d+.104,aa));
    float2 local=float2(p.x,.69-p.y);
    float signet=emblem(local);
    float gleam=exp(-38*dot(local-float2(-.114,.035),local-float2(-.114,.035)));
    float3 stamped=gold(.60+.34*gleam+.21*local.y+.17*spec+.14*sin(17*local.x-5*local.y));
    fabric*=1-.67*ink(signet-.041,aa);
    fabric=lerp(fabric,stamped,ink(signet,aa));
    return lerp(paper,fabric,ink(d,aa));
   }
   fixed4 frag(Leaf i):SV_Target{
    float2 uv=i.uv;
    float2 edges=min(uv,1-uv);
    float spine=lerp(1-uv.x,uv.x,_Side);
    float margin=min(edges.x,edges.y);
    float aa=max(.00035,max(fwidth(uv.x),fwidth(uv.y))*.54);
    float2 seed=uv+float2(.81*_Side,.71*_Rival);
    float pulp=noise(seed*8)+.55*noise(seed*32)+.31*noise(seed*96);
    float fibre=noise(float2(seed.x*139+seed.y*112,seed.y*383));
    float fleck=grain(floor(seed*480));
    float3 n=normalize(i.normal);
    if(n.z<0)n=-n;
    float light=dot(n,normalize(float3(-.49,.61,1)));
    float spec=pow(saturate(dot(n,normalize(float3(-.19,.24,1)))),19);
    float3 basePaper=lerp(float3(1,.916,.748),float3(.993,.887,.759),_Rival);
    float weather=(1-smoothstep(.002,.109+.027*pulp,margin))*(.69+.39*pulp);
    float3 paper=basePaper-float3(.104,.218,.309)*weather;
    paper+=float3(.62,.88,1)*(.046*pulp+.036*fibre+.031*fleck);
    paper+=float3(.04,.063,.081)*exp(-abs(margin-.009)*283);

    float2 p=edges-.048;
    float reach=lerp(.118,.178,smoothstep(.15,.70,spine));
    float ornament=flourish(p/reach)*reach;
    float border=abs(min(p.x,p.y))-.00138;
    float d=min(border,ornament);
    float3 bronze=gold(.38+.15*sin(42*uv.x+17*uv.y)+.14*spec+.12*fleck);
    paper=lerp(paper,bronze,ink(d,aa)*lerp(.62,1,ink(ornament,aa)));
    if(_Side>.5&&uv.x>.69&&uv.x<.92&&uv.y>.734)
     paper=bookmark(paper,uv,aa/.12,fleck,spec);

    // Grazing light follows the bent mesh; the binding is deepest at the join.
    float gutter=.27*exp(-spine*68)+.13*exp(-spine*16);
    paper*=float3(1,1,1)-gutter*float3(.82,1,1.16);
    paper*=.874+.143*light+.022*spec;
    #ifndef UNITY_COLORSPACE_GAMMA
     paper=GammaToLinearSpace(saturate(paper));
    #endif
    return fixed4(paper,1);
   }
   ENDCG
  }
 }
}

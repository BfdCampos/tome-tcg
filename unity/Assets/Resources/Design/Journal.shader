Shader "Tome/Journal" {
 Properties {
  _MainTex("Source",2D)="white"{}
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"

   float hash(float2 p){
    float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
    v+=dot(v,v.yzx+33.33);
    return frac((v.x+v.y)*v.z)-.5;
   }
   float noise(float2 p){
    float2 i=floor(p), f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
   }
   float plate(float2 p){
    float2 q=abs(p)-float2(158,59.5);
    return length(max(q,0))+min(max(q.x,q.y),0)-14;
   }
   float inside(float d){return 1-smoothstep(-.38,.38,d);}
   float3 leafGold(float light){
    float3 gold=lerp(float3(.392,.147,.033),float3(.96,.638,.215),saturate(light*1.58));
    return lerp(gold,float3(1,.96,.717),smoothstep(.58,1,light));
   }
   float3 binding(float2 p,float d,float light,float tooth){
    float2 q=abs(p);
    float glint=.12*sin(.12*p.x+.17*p.y)+.08*sin(.43*p.x-.38*p.y);
    float luster=.53+.25*light+glint+.27*tooth;
    float3 dark=float3(.19,.068,.033);
    float3 hide=float3(.485,.203,.078)*(.91+.23*light+tooth*.33);
    // The repeating stamp is confined to the narrow leather welt.
    float along=q.x-158>q.y-59.5?p.y:p.x;
    float stamp=abs(frac(along/5+.5)-.5)*3+abs(d+3.2);
    hide*=1-.34*inside(stamp-.93);
    hide+=float3(.22,.119,.058)*inside(stamp-.48+light*.28);
    // Folded corner fittings and a fine burnished lip.
    float corner=inside(219-q.x-q.y);
    float3 metal=leafGold(luster+.17*cos(3.9*(d+1.2)));
    float3 band=lerp(dark,metal,inside(d+.58));
    band=lerp(band,hide,inside(d+1.87)*(1-corner));
    band=lerp(band,dark,inside(d+4.25));
    band=lerp(band,leafGold(luster-.32*light),inside(d+4.82));
    return band;
   }
   float3 vellum(float2 p,float edge,float grain,float light){
    // Fibres and warm variations in the pulp stay quiet behind small text.
    float pulp=noise(p*.031)+.54*noise(p*.095)+.28*noise(p*.26);
    float fibre=noise(float2(p.x*.31+p.y*.23,p.y*1.36));
    float tone=.071*pulp+.026*fibre+.033*grain;
    float2 q=p/float2(170,72);
    float warmth=.19*dot(q,q)+.08*q.y-tone;
    float3 paper=float3(1,.922,.753)-float3(.079,.215,.303)*warmth;
    paper+=float3(.49,.89,1)*tone;
    // Uneven oxidation, a rolled highlight, then the contact shadow.
    float wear=(1-smoothstep(0,13+11*pulp,edge))*(.55+.33*pulp+.26*grain);
    paper-=float3(.105,.234,.332)*wear;
    paper+=float3(.034,.06,.071)*(1-smoothstep(.2,1.7,abs(edge-3.1)));
    paper*=lerp(.64-.12*light,1,smoothstep(0,2.4+.95*light,edge));
    return paper;
   }
   fixed4 frag(v2f_img i):SV_Target{
    float2 p=float2(i.uv.x,1-i.uv.y)*float2(352,157)-float2(176,76);
    float d=plate(p);
    float shadow=plate(p-float2(0,3.1));
    float alpha=.31*(1-smoothstep(-.9,3.9,shadow))+.22*inside(shadow+.8);
    float3 umber=float3(.138,.053,.029);
    if(d>.4)return fixed4(umber,alpha);
    float light=dot(float2(ddx(d),ddy(d)),float2(-.414,-.91));
    float grain=hash(floor(p*2));
    float tooth=noise(p*.79)+grain*.54;
    float edge=-d-5.84+noise(p*.21)*1.03+tooth*.46;
    float3 col=edge<.4?binding(p,d,light,tooth):0;
    if(edge>-.4)col=lerp(col,vellum(p,edge,grain,light),inside(-edge));
    float mask=inside(d);
    return fixed4(lerp(umber,col,mask),lerp(alpha,1,mask));
   }
   ENDCG
  }
 }
}

Shader "Tome/Relic" {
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

   float inside(float d){return 1-smoothstep(-.29,.29,d);}
   float grain(float2 p){
    float3 q=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z)-.5;
   }
   float chamfer(float2 delta,float2 halfSize,float cut){
    float2 q=abs(delta)-halfSize;
    return max(max(q.x,q.y),(q.x+q.y+cut)*.707107);
   }
   float3 gilt(float2 p,float light,float tooth){
    // Broad reflections broken by fine hammer marks on the leaf gold.
    float sheen=.10*sin(.26*p.x+.34*p.y)+.07*sin(.61*p.x-.13*p.y);
    float v=saturate(light+sheen+tooth*.23);
    float3 metal=lerp(float3(.32,.136,.055),float3(.94,.605,.214),saturate(v*1.55));
    return lerp(metal,float3(1,.95,.677),smoothstep(.57,1,v));
   }

   float3 jewel(float2 p,float edge){
    float y=(p.y-9)/15;
    // Broad central table for the inscription, with cut facets along the rim.
    float bevel=saturate((edge+3.1)*.41);
    float facet=abs(frac((p.x+abs(y-.5)*8)/18)-.5)*2;
    float3 face=lerp(float3(1,.753,.129),float3(.459,.128,.715),_Rival);
    float3 top=lerp(float3(1,.979,.638),float3(.888,.6,1),_Rival);
    float3 base=lerp(float3(.85,.339,.035),float3(.22,.036,.429),_Rival);
    float3 col=lerp(face,base,.27*saturate(y*2-1));
    col=lerp(col,top,.23*saturate(1-2*y));
    col=lerp(col,y<.5?top:base,bevel*(.51+.49*facet));
    col+=max(0,1-abs(edge+1.2)*1.5)*float3(.27,.27,.20)*(.4+.6*facet);
    return col;
   }

   fixed4 frag(v2f_img i):SV_Target{
    float2 p=float2(i.uv.x,1-i.uv.y)*float2(170,52);
    float2 q=p-float2(89.5,16.5);
    float2 b=p-float2(86,36.5);
    float2 tip=p-float2(163,16.5);
    float rail=chamfer(q,float2(75.5,10.5),5.4);
    float tab=chamfer(b,float2(45,10.5),5.3);
    float gem=abs(tip.x)+abs(tip.y)*.74-6;
    float silhouette=min(rail,min(tab,gem*.804));
    if(silhouette>3.6)return 0;
    float grainFine=grain(floor(p*2.2));
    float tooth=grain(floor(p*float2(.91,1.3)))+.54*grainFine;
    float3 ink=float3(.151,.059,.038);

    // The stitched leather tongue sits behind the stone setting.
    float3 hide=lerp(float3(.253,.117,.068),float3(.16,.075,.116),_Rival);
    float pocket=smoothstep(26,32,p.y)*smoothstep(.6,4,-tab);
    float3 col=hide*(.52+.54*pocket+.19*tooth+.18*grainFine);
    col=lerp(col,ink,inside(tab+1.05));
    float seam=abs(tab+2.24)-.36;
    float stitch=abs(frac((p.x+min(abs(b.x),41)*.1)/4)-.5)-.30;
    col=lerp(col,float3(.77,.51,.274),.77*inside(seam)*saturate(-stitch*8));
    // Two short corner caps leave the bottom stitching visible.
    float cap=inside(42-abs(b.x)-max(0,b.y-4)*.84)*inside(tab+.58);
    col=lerp(col,gilt(p,.53-.035*b.y,tooth),cap*inside(-tab-3));
    col*=.66+.34*smoothstep(26.5,30.7,p.y);

    // A dark welt and two bevels frame the inset crystal.
    float3 rim=lerp(ink,hide*1.42,inside(rail+1));
    float bright=q.y<0?.84:.39;
    float3 gold=gilt(p,bright+.3*inside(rail+1.53),tooth);
    rim=lerp(rim,gold,inside(rail+.72));
    rim=lerp(rim,ink,inside(rail+2.14));
    float socket=chamfer(p-float2(90,16.5),float2(73,7.5),4);
    float endX=17+146*saturate(_Life);
    float endLag=17+146*saturate(_Lag);
    float3 empty=lerp(float3(.165,.066,.053),float3(.098,.043,.143),_Rival);
    empty*=.77+.29*smoothstep(9,16,p.y)+.11*tooth;
    float3 trail=lerp(float3(1,.34,.118),float3(1,.434,.696),_Rival);
    float3 stone=lerp(empty,trail,inside(p.x-endLag));
    stone=lerp(stone,jewel(p,max(socket,p.x-endX)),inside(p.x-endX));
    rim=lerp(rim,stone,inside(socket));
    col=lerp(col,rim,inside(rail));

    // A diamond ferrule closes the far end of the rail.
    float3 ferrule=lerp(ink,gilt(p,tip.y<0?.92:.53,tooth),inside(gem+1));
    float3 accent=lerp(float3(.75,.283,.015),float3(.389,.059,.524),_Rival);
    accent+=(tip.x<0?.13:0)+(tip.y<0?.25:0);
    ferrule=lerp(ferrule,ink,inside(gem+2.65));
    ferrule=lerp(ferrule,accent,inside(gem+3.42));
    col=lerp(col,ferrule,inside(gem));

    float mask=inside(silhouette);
    float shadow=.36*(1-smoothstep(0,3.6,silhouette));
    return fixed4(lerp(float3(.1,.043,.027),col,mask),max(mask,shadow));
   }
   ENDCG
  }
 }
}

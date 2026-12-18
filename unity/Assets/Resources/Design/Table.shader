Shader "Tome/Table" {
 Properties {
  _MainTex("Equipment",2D)="white"{}
  _Region("Scroll rectangle",Vector)=(0,0,1,1)
  _Shape("Shape, angle, selected, own",Vector)=(0,0,0,0)
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Region,_Shape;
   float stroke(float x,float halfWidth){return 1-smoothstep(halfWidth,halfWidth+.009,abs(x));}
   fixed4 socket(float2 uv){
    float2 p=uv*2-1;
    p.x/=1-.105*p.y;
    float2 q=abs(p);
    // Clipped brass corners with a narrow reflected highlight on the lower lip.
    float d=max(max(q.x-.702,q.y-.734),(q.x+q.y-1.325)*.707);
    float rim=stroke(d,.010);
    float bevel=stroke(d-.036,.009);
    float corners=smoothstep(1.0,1.28,q.x+q.y);
    float shine=.55+.42*saturate(.55-p.y)+.16*sin(p.x*8+p.y*5);
    float3 brass=lerp(float3(.72,.50,.25),float3(1,.86,.49),_Shape.z)*shine;
    float3 ink=lerp(float3(.075,.048,.136),float3(.035,.086,.113),_Shape.w);
    float3 felt=ink*(1.24-smoothstep(-.17,0,d)*.72);
    float tracing=max(rim*(.4+.49*corners),bevel*corners);
    float jewel=abs(q.x-.605)+abs(q.y-.635);
    tracing=max(tracing,1-smoothstep(.035,.051,jewel));
    float shadow=.52*(1-smoothstep(0,.13,d));
    float3 color=lerp(felt,brass,saturate(tracing*(1+_Shape.z)));
    float alpha=max(shadow,max(tracing,(1-smoothstep(-.01,.01,d))*.76));
    if(_Shape.z>.5){
     float light=exp(-abs(d)*12);
     color+=light*float3(1,.56,.095);
     alpha=max(alpha,light);
    }
    return fixed4(color,alpha);
   }
   fixed4 frag(v2f_img i):SV_Target{
    if(_Shape.x<.5)return socket(i.uv);
    // Preserve the two raised rollers and bow the lighter parchment between them.
    float2 p=i.uv-.5;
    float angle=_Shape.y;
    p.y/=1+.16*angle*p.x;
    p.y+=abs(angle)*(.5-2*p.x*p.x)*.045;
    p.x/=1-.10*abs(angle)*p.y;
    p+=.5;
    fixed4 paper=tex2D(_MainTex,_Region.xy+saturate(p)*_Region.zw);
    float2 margin=min(p,1-p);
    paper.a*=smoothstep(0,.008,min(margin.x,margin.y));
    float arch=cos(6.283*(p.y-.51));
    paper.rgb*=1+abs(angle)*(.105*arch-.018)+angle*(p.x-.5)*.22;
    return paper;
   }
   ENDCG
  }
 }
}

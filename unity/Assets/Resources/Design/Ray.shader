Shader "Tome/Ray" {
 Properties {
  _MainTex("Source",2D)="white"{}
  _Edge("Aura",Color)=(1,0,0,1)
  _Light("Core",Color)=(1,1,1,1)
  _Phase("Flow",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Edge,_Light;
   float _Phase;
   fixed4 frag(v2f_img i):SV_Target{
    float x=i.uv.x,y=i.uv.y*2-1;
    float phase=x*12-_Phase*23;
    float flutter=sin(phase)*.022+sin(phase*3.4)*.011+sin(phase*6.9)*.006;
    float p=abs(y+flutter);
    float width=.26+.03*cos(phase)+.055*sin(x*3.1416);
    float rim=1-smoothstep(width-.06,width+.03,p);
    float energy=1-smoothstep(.035,.15,p);
    float corona=exp(-4*p*p);
    float streak=1-smoothstep(.001,.039,abs(abs(y+.084*sin(phase*.71))-.365));
    streak*=pow(saturate(.5+.5*cos(phase*1.74+4*y)),3);
    float3 rgb=lerp(_Edge.rgb,_Light.rgb,rim*(1-smoothstep(.05,width,p)));
    rgb=lerp(rgb,float3(1,1,1),energy);
    rgb+=streak*.44;
    float alpha=max(rim,.61*corona+.42*streak);
    // A broad halo must fade gradually along the beam as well as across it.
    float end=min(x,1-x);
    float envelope=smoothstep(0,.035+.33*p,end);
    return fixed4(rgb,alpha*envelope*(1-smoothstep(.67,.98,p)));
   }
   ENDCG
  }
 }
}

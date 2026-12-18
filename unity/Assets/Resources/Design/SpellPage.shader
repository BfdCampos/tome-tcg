Shader "Tome/SpellPage" {
 Properties {
  _MainTex("Illustration",2D)="white"{}
  _Pages("Parchment",2D)="white"{}
  _Region("Page rectangle",Vector)=(0,0,1,1)
  _Ribbon("Tab centre, half width, element",Vector)=(.8,.07,0,0)
  _Fan("Fanned hand",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex, _Pages;
   float4 _Region,_Ribbon;
   float _Fan;
   fixed4 frag(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float2 p=float2(uv.x,1-uv.y);
    float2 atlasUV=_Region.xy+uv*_Region.zw;
    fixed4 paper=tex2D(_Pages,atlasUV);
    // Use the original paper silhouette, turned corner and stitched fabric.
    float centre=lerp(_Ribbon.x,.65,_Fan);
    float x=abs(p.x-centre)/_Ribbon.y;
    float tip=_Ribbon.z<.5?.135+.044*x:
              _Ribbon.z<1.5?.178-.053*x:.121+.048*sqrt(saturate(1-x*x));
    float tab=(1-smoothstep(.98,1.08,x))*(1-smoothstep(tip,tip+.008,p.y));
    if(_Fan>.5){
     // Replace the old ribbon root above the illustration with a clean
     // section of the torn edge, without moving the folded corner.
     float old=(1-smoothstep(.082,.088,abs(p.x-_Ribbon.x)))
               *(1-smoothstep(.875,.88,p.x))*(1-smoothstep(.05,.07,p.y));
     fixed4 seam=tex2D(_Pages,atlasUV-float2(.24*_Region.z,0));
     fixed4 fabric=tex2D(_Pages,atlasUV+float2((_Ribbon.x-centre)*_Region.z,0));
     paper=lerp(lerp(paper,seam,old),fabric,tab);
    }
    float fold=1-smoothstep(.006,.024,p.y-(p.x-.88)*.84);
    float fibres=.007*sin(uv.x*22)+.004*sin(uv.x*46)+.002*sin(uv.x*132);
    float lower=1-smoothstep(.527+fibres,.582+fibres,p.y);
    float edge=smoothstep(.025,.05,min(min(p.x,1-p.x),p.y));
    float2 delta=_Region.zw*float2(.014,.012);
    edge*=min(tex2D(_Pages,atlasUV+float2(delta.x,0)).a,tex2D(_Pages,atlasUV-float2(delta.x,0)).a);
    edge*=tex2D(_Pages,atlasUV+float2(0,delta.y)).a;
    float2 artUV=float2(uv.x,1-(p.y-.023)/.57);
    fixed3 art=tex2D(_MainTex,saturate(artUV)).rgb;
    float paint=lower*edge*(1-max(tab,fold));
    return fixed4(lerp(paper.rgb,art,paint),paper.a);
   }
   ENDCG
  }
 }
}

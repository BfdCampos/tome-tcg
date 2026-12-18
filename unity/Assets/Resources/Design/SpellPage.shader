Shader "Tome/SpellPage" {
 Properties {
  _MainTex("Illustration",2D)="white"{}
  _Pages("Parchment",2D)="white"{}
  _Region("Page rectangle",Vector)=(0,0,1,1)
  _Slots("Fixed red, green and blue positions",Vector)=(-1,-1,-1,0)
  _PaperOnly("Blank sheet",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex, _Pages;
   float4 _Region,_Slots;
   float _PaperOnly;
   float4 _Stamps[3],_Dyes[3];
   // Sample the original stitched artwork. Each tab keeps its own end shape.
   fixed4 ribbon(fixed4 page,float2 p,float centre,float source,float element){
    float delta=(p.x-centre)/.062;
    float x=abs(delta);
    float tip=element<.5?.135+.044*x:
              element<1.5?.178-.053*x:.121+.048*sqrt(saturate(1-x*x));
    float mask=(1-smoothstep(.94,1.04,x))*(1-smoothstep(tip-.003,tip+.002,p.y));
    float2 uv=float2((source+delta*32)/1536,1-(150+776*p.y)/1024);
    fixed4 cloth=tex2D(_Pages,uv);
    return lerp(page,cloth,mask);
   }
   fixed4 frag(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float2 p=float2(uv.x,1-uv.y);
    float2 atlasUV=_Region.xy+uv*_Region.zw;
    fixed4 paper=tex2D(_Pages,atlasUV);
    // Replace the baked-in tab with clean paper from the same torn edge.
    float erase=smoothstep(.696,.716,p.x)*(1-smoothstep(.876,.887,p.x))*(1-smoothstep(.18,.20,p.y));
    fixed4 clean=tex2D(_Pages,atlasUV-float2(.235*_Region.z,0));
    paper=lerp(paper,clean,erase);
    if(_PaperOnly>.5)return paper;
    float fold=1-smoothstep(.006,.024,p.y-(p.x-.88)*.84);
    float fibres=.007*sin(uv.x*22)+.004*sin(uv.x*46)+.002*sin(uv.x*132);
    float lower=1-smoothstep(.527+fibres,.582+fibres,p.y);
    float edge=smoothstep(.025,.05,min(min(p.x,1-p.x),p.y));
    float2 delta=_Region.zw*float2(.014,.012);
    edge*=min(tex2D(_Pages,atlasUV+float2(delta.x,0)).a,tex2D(_Pages,atlasUV-float2(delta.x,0)).a);
    edge*=tex2D(_Pages,atlasUV+float2(0,delta.y)).a;
    float2 artUV=float2(uv.x,1-(p.y-.023)/.57);
    fixed3 art=tex2D(_MainTex,saturate(artUV)).rgb;
    fixed4 page=fixed4(lerp(paper.rgb,art,lower*edge*(1-fold)),paper.a);
    page=ribbon(page,p,_Slots.x,413,0);
    page=ribbon(page,p,_Slots.y,901,1);
    page=ribbon(page,p,_Slots.z,1421,2);
    if(_Stamps[0].z>0){
     // A fine tapered rule ends in a lozenge, printed into the fibres.
     float2 inset=abs(p-float2(.50,.790))-float2(.435,.130);
     float room=(1-smoothstep(-.006,.012,max(inset.x,inset.y)))*(1-smoothstep(.85,.92,p.y));
     page.rgb=lerp(page.rgb,page.rgb*float3(.99,.939,.85),room);
     float2 offset=(p-float2(.50,.657))*float2(288,416);
     float strokeInk=(1-smoothstep(.35,1.7,abs(offset.y)))*(1-smoothstep(80,128,abs(offset.x)));
     float diamond=1-smoothstep(2.4,4,abs(offset.x)+abs(offset.y));
     page.rgb=lerp(page.rgb,page.rgb*float3(.47,.24,.11),max(strokeInk,diamond)*.8);
     [unroll] for(int j=0;j<3;j++){
      float4 box=_Stamps[j];
      if(box.z<=0)continue;
      float2 q=(abs(p-box.xy-box.zw*.5)-box.zw*.5)*float2(288,416)+12;
      float edgeDistance=length(max(q,0))+min(max(q.x,q.y),0)-12;
      float3 brass=float3(1,.855,.537);
      #ifndef UNITY_COLORSPACE_GAMMA
       brass=GammaToLinearSpace(brass);
      #endif
      float3 badge=lerp(_Dyes[j].rgb,brass,smoothstep(-.65,.65,edgeDistance));
      page.rgb=lerp(badge,page.rgb,smoothstep(1.8,3.1,edgeDistance));
     }
    }
    return page;
   }
   ENDCG
  }
 }
}

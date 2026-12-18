Shader "Tome/Focus" {
 Properties {
  _MainTex("Scene",2D)="white"{}
 }
 SubShader {
  Cull Off ZWrite Off ZTest Always

  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float4 _MainTex_TexelSize;

  // A normalized 17-tap Gaussian (sigma 2.7). Bilinear filtering
  // combines adjacent samples on each side into four texture reads.
  float4 pairAt(float2 uv,float2 delta){
   return tex2D(_MainTex,uv-delta)+tex2D(_MainTex,uv+delta);
  }
  float4 gaussian(float2 uv,float2 axis){
   float4 sum=tex2D(_MainTex,uv)*.147984995;
   sum+=pairAt(uv,axis*1.44874039)*.250653925;
   sum+=pairAt(uv,axis*3.38222621)*.129212697;
   sum+=pairAt(uv,axis*5.31985067)*.039168629;
   sum+=pairAt(uv,axis*7.26331554)*.006972252;
   return sum;
  }
  float4 horizontal(v2f_img i):SV_Target{
   return gaussian(i.uv,float2(_MainTex_TexelSize.x,0));
  }
  float4 vertical(v2f_img i):SV_Target{
   return gaussian(i.uv,float2(0,_MainTex_TexelSize.y));
  }
  ENDCG

  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment horizontal
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment vertical
   ENDCG
  }
 }
}

Shader "Tome/Ink" {
 Properties { _MainTex("Model",2D)="white"{} }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   fixed4 frag(v2f_img i):SV_Target{
    // Keep line weight proportional to the character at every resolution.
    const float radius=.00285;
    float2 uv=i.uv,dx=float2(radius,0),dy=float2(0,radius);
    fixed4 main=tex2D(_MainTex,uv);
    fixed4 a=tex2D(_MainTex,uv+dx), b=tex2D(_MainTex,uv-dx);
    fixed4 c=tex2D(_MainTex,uv+dy), d=tex2D(_MainTex,uv-dy);
    float alpha=max(max(a.a,b.a),max(c.a,d.a));
    float2 e=(dx+dy)*.7071,f=(dx-dy)*.7071;
    float diag=max(max(tex2D(_MainTex,uv+e).a,tex2D(_MainTex,uv-e).a),
                   max(tex2D(_MainTex,uv+f).a,tex2D(_MainTex,uv-f).a));
    alpha=max(alpha,diag);
    float edge=length(abs(a.rgb-b.rgb)+abs(c.rgb-d.rgb));
    float3 ink=float3(.18,.075,.13);
    float3 shaded=lerp(main.rgb,ink,.34*smoothstep(.28,.96,edge));
    return fixed4(lerp(ink,shaded,main.a),max(main.a,alpha*.92));
   }
   ENDCG
  }
 }
}

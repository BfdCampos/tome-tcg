Shader "Tome/Sky" {
 Properties {
  _MainTex("Woven playmat",2D)="white"{}
  _Moment("Elapsed seconds",Float)=0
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
   float _Moment;

   float lineAt(float distanceToLine,float radius,float aa){
    return 1-smoothstep(radius-aa,radius+aa,abs(distanceToLine));
   }

   // A shallow stamped lip catches cool light along one side and
   // a pearl thread along the other. All distances are in mat widths.
   float3 medallion(float3 fabric,float2 p,float aa,float shine){
    float r=length(p);
    float lip=r-.419;
    float inside=1-smoothstep(-.023,.001,lip);
    float bevel=lineAt(lip,.0045,aa);
    float light=saturate(.5+dot(p,float2(-.7,.98)));
    fabric+=float3(.009,.005,.002)*inside;
    fabric-=float3(.026,.018,.009)*lineAt(lip+.009,.014,aa);
    fabric+=bevel*(light-.52)*float3(.072,.053,.033);
    float rim=lineAt(lip,.00125,aa);
    float inlay=lineAt(lip+.023,.00085,aa);
    // Fold the circle into eighths for small lozenges set into the rim.
    float2 q=abs(p);
    float tangent=min(min(q.x,q.y),abs(q.x-q.y)*.707107);
    float lozenge=abs(lip+.0115)+1.7*tangent;
    float jewel=1-smoothstep(.014-aa,.014+aa,lozenge);
    float pearl=lineAt(lozenge-.019,.001,aa);
    float3 foil=lerp(float3(.748,.822,.87),float3(1,.995,.968),light*.75+shine*.23);
    fabric=lerp(fabric,foil,saturate(.34*rim+.43*jewel+.30*pearl));
    return lerp(fabric,float3(.703,.806,.87),inlay*.24);
   }

   fixed4 frag(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float2 mat=uv*float2(1,2.168);
    float2 p=(uv-float2(.5,.655))*float2(1,2.168);
    float aa=max(.00045,fwidth(mat.x)*.68);
    float3 source=tex2D(_MainTex,uv).rgb;
    // The palette and thread separation use the painted sRGB values.
    #ifndef UNITY_COLORSPACE_GAMMA
     source=LinearToGammaSpace(source);
    #endif
    float foil=smoothstep(-.04,.24,source.r-source.b);
    float grain=clamp(source.g-.265,-.11,.11)*(1-foil);
    float vignette=saturate(1.72*dot(uv-.5,uv-.5));
    float sky=saturate(.16+.68*uv.y+.23*(1-uv.x)-.58*vignette);
    float3 cloth=lerp(float3(220,238,251)/255.0,float3(239,248,255)/255.0,sky);
    cloth+=float3(.058,.046,.032)*grain;
    // Fade the warp and weft before the display can resolve a moire pattern.
    float2 warp=float2(mat.x+mat.y,mat.y-mat.x)*138;
    float weave=cos(warp.x*6.283)*cos(warp.y*6.283);
    cloth+=.003*weave*(1-smoothstep(.2,.47,fwidth(warp.x)));
    float moving=sin(mat.x*5.4+mat.y*3.1+_Moment*.41+.64*sin(mat.y*4-_Moment*.27));
    float shine=pow(saturate(.5+.5*moving),6);
    cloth+=shine*float3(.004,.003,.001);
    cloth=medallion(cloth,p,aa,shine);
    // Preserve the original hand-painted corner leaves and double piping.
    float3 braid=lerp(float3(.66,.762,.832),float3(1,.988,.945),smoothstep(.22,.96,source.r));
    braid=lerp(braid,float3(1,1,.99),.12*shine);
    cloth=lerp(cloth,braid,foil*.50);

    #ifndef UNITY_COLORSPACE_GAMMA
     cloth=GammaToLinearSpace(saturate(cloth));
    #endif
    return fixed4(saturate(cloth),1);
   }
   ENDCG
  }
 }
}

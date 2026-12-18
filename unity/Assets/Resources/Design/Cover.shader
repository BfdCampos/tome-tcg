Shader "Tome/Cover" {
 Properties {
  _MainTex("Tome atlas",2D)="white"{}
  _Region("Cover rectangle",Vector)=(0,0,1,1)
  _Digits("Numeral impressions",2D)="white"{}
  _Count("Learned",Float)=-1
  _Pitch("Incline",Range(0,1))=1
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Digits;
   float4 _Region;
   float _Pitch,_Count;
   float glyph(float2 p){
    float digit=_Count;
    if(_Count>=10){
     digit=p.x<0?1:_Count-10;
     p.x-=p.x<0?-.48:.48;
    }
    float2 uv=saturate(p+.5);
    return tex2D(_Digits,float2((digit+uv.x)*.1,uv.y)).a;
   }
   fixed3 impression(float2 p,fixed3 leather){
    // Recess the gilded type into the leather below the element.
    float2 pos=(p-float2(.565,.447))/float2(.199,.218);
    float middle=glyph(pos);
    float upper=glyph(pos+float2(.028,-.049));
    float lower=glyph(pos-float2(.028,-.049));
    float shadow=max(upper,lower);
    float illumination=.82+.17*cos(pos.y*6)+.12*pos.x;
    fixed3 foil=fixed3(1,.85,.44)*illumination;
    foil+=(lower-upper)*.39;
    return lerp(lerp(leather,fixed3(.13,.04,.012),shadow),foil,middle);
   }
   fixed4 frag(v2f_img i):SV_Target{
    float2 p=i.uv;
    float depth=1-.21*_Pitch*p.y;
    p=float2((p.x-.5)/depth+.5,p.y*(1-.21*_Pitch)/depth);
    fixed4 cover=tex2D(_MainTex,_Region.xy+saturate(p)*_Region.zw);
    if(_Count>=0){
     // Refit only the tooling on the leather, leaving the gold hardware,
     // spine, bookmark and page block untouched.
     float2 centre=float2(.565,.605);
     float2 d=p-centre;
     float inside=(1-smoothstep(.234,.254,abs(d.x)))*(1-smoothstep(.28,.305,abs(d.y)));
     float2 sampleUV=float2(centre.x+d.x*1.38,.606+(p.y-.73)*1.68);
     float2 grain=float2(.30+.014*sin(p.x*26),.42+.33*p.y+.018*cos(p.x*33));
     fixed3 skin=tex2D(_MainTex,_Region.xy+grain*_Region.zw).rgb;
     fixed3 tooling=tex2D(_MainTex,_Region.xy+saturate(sampleUV)*_Region.zw).rgb;
     float crest=(1-smoothstep(.24,.266,abs(sampleUV.x-centre.x)))*(1-smoothstep(.256,.289,abs(sampleUV.y-.61)));
     cover.rgb=lerp(cover.rgb,lerp(skin,tooling,crest),inside);
     cover.rgb=impression(p,cover.rgb);
    }
    cover.a*=smoothstep(0,.008,min(p.x,1-p.x));
    cover.rgb*=1+_Pitch*(.16*p.y-.09);
    return cover;
   }
   ENDCG
  }
 }
}

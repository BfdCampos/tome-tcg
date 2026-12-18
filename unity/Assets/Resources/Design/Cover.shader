Shader "Tome/Cover" {
 Properties {
  _MainTex("Tome atlas",2D)="white"{}
  _Open("Opening",Float)=0
  _School("Element",Float)=0
  _Part("Surface",Float)=0
  _Digits("Numeral impressions",2D)="white"{}
  _Count("Learned",Float)=-1
  _Rival("Opponent palette",Float)=0
 }
 SubShader {
  // The spine trim is clipped in object space while the cover rotates.
  Tags { "DisableBatching"="True" }
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma target 3.0
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Digits;
   #include "Cornerwork.cginc"
   #include "Hide.cginc"
   float _Part,_School,_Count,_Rival,_Open;
   struct Varying {
    float4 position:SV_POSITION;
    float2 uv:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float3 local:TEXCOORD2;
   };
   Varying vert(appdata_full i){
    Varying o;
    o.position=UnityObjectToClipPos(i.vertex);
    o.uv=i.texcoord.xy;
    o.normal=UnityObjectToWorldNormal(i.normal);
    o.local=i.vertex.xyz;
    return o;
   }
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
    float2 pos=(p-float2(.5,.299))/float2(.235,.231);
    float middle=glyph(pos);
    float upper=glyph(pos+float2(.028,-.049));
    float lower=glyph(pos-float2(.028,-.049));
    float shadow=max(upper,lower);
    float illumination=.82+.17*cos(pos.y*6)+.12*pos.x;
    fixed3 foil=fixed3(1,.85,.44)*illumination;
    foil+=(lower-upper)*.39;
    return lerp(lerp(leather,fixed3(.13,.04,.012),shadow),foil,middle);
   }
   fixed4 violet(fixed4 original){
    // Lift dark leather towards plum. Only parchment and highlights
    // receive the full lavender wash, keeping each school recognizable.
    float3 c=original.rgb;
    float light=dot(c,float3(.28,.56,.16));
    float3 lavender=lerp(float3(.22,.07,.38),float3(.92,.80,1),light);
    float neutral=min(c.r,min(c.g,c.b));
    float amount=.24+.54*smoothstep(.43,.83,neutral);
    original.rgb=lerp(c,lavender,amount);
    original.b+=.12*light;
    return original;
   }
   float grain(float2 uv){
    float3 v=frac(float3(uv.xyx)*float3(.102,.119,.097));
    v+=dot(v,v.yzx+31.31);
    return frac((v.x+v.y)*v.z)-.5;
   }
   float3 emblem(float2 uv,float3 dye){
    // Use only the flame, leaf and centre drop from the painted art.
    float2 centre=_School<.5?float2(311,198):_School<1.5?float2(796,205):float2(1281,198);
    float2 delta=uv-float2(.5,_Count<0?.5:.658);
    float2 refSize=_School<.5?float2(222,259):_School<1.5?float2(207,268):float2(143,229);
    float height=_Count<0?.57:.406;
    float2 p=delta/float2(height*refSize.x/refSize.y*1.22,height);
    float2 src=centre+p*float2(refSize.x,-refSize.y);
    float3 paint=tex2D(_MainTex,float2(src.x/1536.,1-src.y/1024.)).rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
     paint=LinearToGammaSpace(paint);
    #endif
    float mask=1-smoothstep(.46,.5,max(abs(p.x),abs(p.y)));
    float tool=mask*smoothstep(.42,.68,paint.r)*smoothstep(.285,.43,paint.g);
    float bevel=clamp((ddx(tool)+ddy(tool))*1.7,-1,1);
    return lerp(dye*(1-.22*abs(bevel)),paint*.92+.035,tool)+.145*bevel;
   }
   fixed4 frag(Varying i):SV_Target{
    if(_Rival>1.5)return violet(tex2D(_MainTex,i.uv));
    if(_Open>.01)clip(i.local.x+.855-.162*_Open);
    float3 n=normalize(i.normal);
    float3 light=normalize(float3(-.36,.71,-.72));
    float diffuse=saturate(dot(n,light));
    float shine=pow(saturate(dot(n,normalize(light+float3(0,0,-1)))),25);
    float wear=grain(floor((i.local.xy+i.local.z*.6)*114));
    float3 dye=_School<.5?float3(.70,.109,.062):_School<1.5?float3(.085,.41,.205):float3(.082,.276,.636);
    float3 leather=GrainedHide(i.local.xy,dye,diffuse,shine);
    float3 material=leather;
    if(_Part<.5){
     float2 uv=i.uv;
     float edge=min(min(uv.x,1-uv.x),min(uv.y,1-uv.y));
     leather*=.38+.62*smoothstep(.012,.16,edge);
     leather+=float3(.20,.124,.042)*(1-smoothstep(.001,.006,abs(edge-.077)));
     leather*=.93+.07*smoothstep(.04,.25,uv.x);
     material=emblem(uv,leather);
     if(_Count>=0)material=impression(uv,material);
     material=GiltCorners(uv,_School,material);
    }else if(_Part>3.5){
     material=float3(.115,.053,.025);
    }else if(_Part>2.5){
     float metal=saturate(.10+.78*diffuse+.24*n.x+.55*shine+.064*wear);
     material=lerp(float3(.36,.145,.026),float3(1,.68,.185),metal);
     material+=shine*float3(.28,.42,.49);
    }else if(_Part>1.5){
     float v=i.uv.y;
     float sheet=sin(v*41+.54*sin(i.uv.x*109));
     float occlusion=smoothstep(0,.16,min(v,1-v));
     material=lerp(float3(.48,.26,.117),float3(1,.844,.54),.28+.68*occlusion);
     material*=.89+.21*sheet+.07*wear;
    }
    if(_Rival>.5)material=violet(float4(material,1)).rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
     material=GammaToLinearSpace(material);
    #endif
    return fixed4(material,1);
   }
   ENDCG
  }
 }
}

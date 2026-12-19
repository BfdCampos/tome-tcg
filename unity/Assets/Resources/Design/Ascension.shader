Shader "Tome/Ascension" {
 Properties {
  _MainTex("Source",2D)="white"{}
  _Moment("Seconds since reward",Range(0,1.8))=0
  _Complete("Final objective",Range(0,1))=0
  _Rival("Violet light",Range(0,1))=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float _Moment,_Complete,_Rival;

   // A luminous stroke with a narrow ivory centre and a softer amber wake.
   float filament(float d){
    return .79*(1-smoothstep(.25,1.5,d))+.45*exp2(-.87*d);
   }
   float glint(float2 p,float r){
    float2 a=abs(p);
    float crossDistance=(a.x*1.28+a.y)+a.x*a.y*1.7;
    return 1.7*(1-smoothstep(.68,r,crossDistance))+.34*exp2(-length(p)*.43);
   }
   float seed(float k){
    float3 h=frac(k*float3(.1031,.11369,.13787));
    h+=dot(h,h.yzx+19.19);
    return frac((h.x+h.y)*h.z);
   }
   float halo(float2 p,float radius,float pitch,float phase,float outside){
    float2 q=p/float2(radius,pitch);
    float len=max(.001,length(q));
    float2 dir=q/len;
    // Convert the implicit ellipse to a distance in logical pixels, even
    // at the two ends where its projected curvature is greatest.
    float d=abs(len-1)/max(.001,length(dir/float2(radius,pitch)));
    float nearArc=smoothstep(-.15,.18,-dir.y);
    float mask=lerp(outside,1,nearArc);
    float gleam=pow(saturate(dot(dir,float2(cos(phase),sin(phase)))),18);
    return mask*((.56+.54*gleam)*filament(d)+.16*exp2(-d*.21));
   }

   float4 frag(v2f_img input):SV_Target {
    float2 p=(input.uv-float2(.5,.18))*float2(226,246);
    float t=_Moment,full=_Complete;
    float fade=smoothstep(0,.10,t)*(1-smoothstep(1.06+.23*full,1.64+.16*full,t));
    float edges=(1-smoothstep(94,112,abs(p.x)))*smoothstep(-43,-24,p.y)
               *(1-smoothstep(131,151,p.y));
    // The back of the enchantment disappears behind the robe and hat.
    float outside=smoothstep(.78,1.12,length((p-float2(-4,58))/float2(50,79)));
    float light=0;

    // Warm columns split and sway as they climb away from the foot ring.
    float rise=smoothstep(0,.52,t);
    float v=saturate(p.y/145);
    float shaft=smoothstep(-7,10,p.y)*(1-smoothstep(rise*145-30,rise*145+8,p.y));
    float col=(p.x+4*v)/(1+.13*v);
    float flutes=.5+.5*sin(.31*col+.7*sin(.18*col+t*3)+.9*t);
    float bands=.5+.5*sin(.79*col+.6*cos(.29*col-t*2));
    float ray=pow(flutes,6)*(.17+.23*full)+pow(bands,14)*.15;
    light+=shaft*(.23+.77*outside)*(.10+ray)*(1-smoothstep(52,84,abs(col)))
           *(1-.53*v)*(.88+.12*sin(4*t+col*.1));

    // An expanding seal remains at the boots while two hoops lift off.
    float r=lerp(30,68+9*full,1-pow(1-saturate(t/.35),3));
    light+=halo(p,r,.228*r,t*5,outside)*(.93-.47*smoothstep(.52,1.34,t));
    light+=.36*halo(p,.86*r,.196*r,2-t*4,outside);
    light+=.24*exp2(-abs(p.y)*.085)*(1-smoothstep(r-9,r+6,abs(p.x)));
    [unroll] for(int i=0;i<2;i++){
     float u=saturate((t-.11-i*.29)/1.14);
     float y=132*u*(1.45-.45*u);
     float w=60+full*12-13*u+4*sin(6*u+i);
     float power=smoothstep(0,.12,u)*(1-smoothstep(.62,1,u))*(i==0?.84:.28+.55*full);
     float2 q=p-float2(-5*u,y);
     float arc=halo(q,w,w*.195,t*5+i*3,outside);
     light+=power*arc*lerp(.24,1,outside);
    }

    // Staggered rising flecks. The larger ones open into four-point stars.
    [unroll] for(int j=0;j<16;j++){
     float a=seed(j+11),b=seed(j+31);
     float u=saturate((t-.54*b)/(.81+.57*a));
     float x=(j%2==0?-1:1)*(32+50*a+6*sin(5*u+j*2));
     float2 q=p-float2(x,-5+u*(110+44*b));
     float glow=smoothstep(0,.16,u)*(1-smoothstep(.68,1,u));
     float twinkle=.6+.4*sin(t*(8+6*b)+j*3.7);
     float spark=j<6?glint(q,2+(5+3*full)*twinkle):filament(length(q*float2(1.35,.71)));
     light+=glow*spark*(.77+.46*full)*(.18+.82*outside);
    }

    float3 base=lerp(float3(1,.53,.07),float3(.44,.09,.86),_Rival);
    float3 rim=lerp(float3(1,.88,.28),float3(.82,.53,1),_Rival);
    float3 color=lerp(base,rim,saturate(light*1.35));
    color=lerp(color,lerp(float3(1,.99,.85),float3(1,.92,1),_Rival),smoothstep(.68,1.5,light));
    return float4(color,saturate(light*(.94+.21*full))*edges*fade);
   }
   ENDCG
  }
 }
}

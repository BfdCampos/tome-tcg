#ifndef TOME_GRAINED_HIDE
#define TOME_GRAINED_HIDE

float HideSeed(float2 cell){
    float3 h=frac(cell.xyx*float3(.1031,.1030,.0973));
    h+=dot(h,h.yzx+33.33);
    return frac((h.x+h.y)*h.z);
}

// Smooth interpolated dye, centred at zero.
float HideWash(float2 p){
    float2 cell=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(HideSeed(cell),HideSeed(cell+float2(1,0)),f.x),
                lerp(HideSeed(cell+float2(0,1)),HideSeed(cell+1),f.x),f.y)-.5;
}

// Object-space coordinates keep the grain on the leather as the board turns.
// All paint and reflected light are mixed in the same gamma space as the foil.
float3 GrainedHide(float2 p,float3 dye,float diffuse,float shine){
    float2 centre=p-float2(.0775,0);
    float2 bias=float2(.81*p.x+.586*p.y,.81*p.y-.586*p.x);
    float2 q=bias+float2(13.5,7.2)+dye.rg*5.4;
    float wash=HideWash(q*3.6);
    q+=.095*float2(wash,HideWash(q*5.1+7));
    float pull=HideWash(q*float2(6,16));
    float wrinkle=HideWash(q*float2(15,30)+pull*.52);
    float grain=HideWash(q.yx*float2(49,34)+wrinkle*.49);
    float pixel=max(length(ddx(p)),length(ddy(p)));
    float fine=1-smoothstep(.009,.032,pixel);
    float pores=HideWash(q*float2(79,112));

    // The fold catches warm light on one lip and retains dark dye inside.
    float relief=wrinkle+.35*grain+.14*pores*fine;
    float furrow=abs(relief+.31*pull);
    float crack=1-smoothstep(.008,.075,furrow);
    float lip=1-smoothstep(.022,.098,abs(relief+.31*pull-.105));
    float worn=smoothstep(-.19,.31,pull+.55*wash+.29*grain);
    float creases=(.28+.72*worn)*(.37+.63*fine);
    float roll=1-smoothstep(.33,.91,length(centre*float2(1.15,.94)));
    float dyeDepth=.39+.53*diffuse+.11*p.y+.14*roll
                  +.39*wash+.26*pull+.18*wrinkle+.17*grain+.14*pores*fine;
    float3 hide=dye*dyeDepth*(1-.28*crack*creases);

    // Narrow, broken abrasion marks on the high parts of the hide. A few
    // fibres expose the lighter tan beneath the coloured surface.
    float fibre=HideWash(q*float2(14,96)+float2(0,1.12*wrinkle));
    float rub=smoothstep(.19,.43,fibre+grain*.36)*worn;
    float3 warm=float3(1,.73,.39);
    hide+=warm*(rub*.19*(.45+.55*fine)+lip*creases*.081)*(.49+.65*diffuse);

    // A broad patch of wax catches the light over the upper left board.
    float2 hotspot=(centre-float2(-.27,.36))*float2(1.6,1.9);
    float wax=exp2(-2.4*dot(hotspot,hotspot))*(.54+.55*worn+.66*grain);
    hide+=float3(1,.88,.68)*(.084*wax*diffuse+.16*shine*(.68+.58*worn));
    return saturate(hide);
}
#endif

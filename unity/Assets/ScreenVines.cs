using System;

namespace Tome {
public abstract partial class GameScreen {
    // Inward and upward distances from the lower corner. Depth changes at
    // the outermost points, where a stem can pass around the torn edge.
    static readonly float[] vineIn={57,43,23,6,-5,-1,7,5,-2,-7,-2,5};
    static readonly float[] vineUp={-1,6,10,7,-1,9,17,24,30,40,49,58};
    static float StemCurve(float[] knots,int i,float u){
        float a=knots[Math.Max(0,i-1)],b=knots[i],c=knots[i+1],d=knots[Math.Min(i+2,knots.Length-1)];
        return b+.5f*u*((c-a)+u*((2*a-5*b+4*c-d)+u*(3*(b-c)+d-a)));
    }
    void PageVines(float x,float y,float w,float h,float strength,bool front){
        if(strength<=0)return;
        float scale=Math.Min(w/132,h/166);
        for(int side=-1;side<=1;side+=2){
            float edge=side<0?x:x+w;
            float phase=side<0?0:1.8f;
            float reach=11*Unit(strength*(side<0?1.07f:1));
            void Point(float t,out float px,out float py){
                int k=Math.Min(10,(int)t);
                float inward=StemCurve(vineIn,k,t-k);
                float up=StemCurve(vineUp,k,t-k);
                float sway=Wave(time*2.8f+phase+.58f*t);
                px=edge-side*scale*(inward+(1+t*.13f)*sway);
                py=y+h-scale*(up*(side<0?1:1.16f)+1.4f*Wave(phase+t*.7f+time*2));
            }
            // One stem winds across the foot and behind the corner. Its
            // partner takes the opposite path and clasps the blank margin.
            bool Near(float t)=>(side<0)==(t<4||t>=9);
            for(int k=0;k<11&&k<reach;k++){
                if(Near(k)!=front)continue;
                Point(k,out float ax,out float ay);
                for(int j=1;j<=3;j++){
                    float t=Math.Min(k+j/3f,reach);
                    Point(t,out float bx,out float by);
                    float thickness=scale*(2.55f-.112f*t)*Unit((reach-t+.34f)*1.4f);
                    VineStroke(ax,ay,bx,by,thickness,front);
                    if(t>=reach)break;
                    ax=bx;ay=by;
                }
            }
            for(int i=0;i<5;i++){
                float t=i==0?1.6f:i==1?3.76f:i==2?5.14f:i==3?8.7f:10.1f;
                if(Near(t)!=front)continue;
                float opened=EaseBook((reach-t)/.84f);
                if(opened<=0)break;
                Point(t,out float px,out float py);
                float flutter=i*2.4f+phase+time*3.8f;
                float angle=-90+side*((i==0?58:i==1?118:i==4?-19:54)+12*Wave(flutter));
                float length=scale*(i==1||i==3?16:13)*opened;
                px+=length*.43f*Wave(1.5708f+angle*.017453f);
                py+=length*.43f*Wave(angle*.017453f);
                TomeLeaf(px,py,length,angle,.69f*Wave(flutter*.7f));
            }
        }
    }

    // Each end of the clasp sprouts a stem along each rim. Change depth
    // at the outer bends, so a shoot vanishes behind the gold and returns.
    void CastVines(float cx,float cy,float width,float height,float strength,float age,bool foreground){
        if(strength<=0)return;
        float grip=EaseBook((strength-.35f)/.65f);
        float cap=height*.44f;
        for(int side=-1;side<=1;side+=2)
        for(int edge=-1;edge<=1;edge+=2){
            bool leading=side==edge;
            float reach=20*EaseBook(Unit(strength*(leading?1.13f:1)));
            float phase=side*1.7f+edge*.9f+age*2.8f;
            bool Front(float t)=>leading==(t<6||t>=14);
            void Point(float t,out float x,out float y){
                // Quarter-circle round the end cap, then along the trim.
                float angle=Math.Min(t,6)*.2617994f;
                float run=Math.Max(0,t-6)/14;
                float radius=cap+2.4f*(1-grip)+3.5f*Wave((t-6)*.785398f+1.5708f)
                             +.65f*Wave(phase+t*.7f);
                float dx=width*.5f-cap;
                x=cx+side*(dx-(dx-6)*run+radius*Wave(angle+1.5708f));
                y=cy+edge*radius*Wave(angle);
            }
            for(int i=0;i<reach;i++){
                if(Front(i)!=foreground)continue;
                float t=Math.Min(i+1,reach);
                Point(i,out float x,out float y);
                Point(t,out float ex,out float ey);
                float thickness=(1.65f+2.65f*grip)*(1-.021f*t)*Unit((reach-i)*.72f);
                VineStroke(x,y,ex,ey,thickness,foreground);
            }
            // The large leaves fan away from the rounded ends. Smaller
            // ones lie almost flat so they never cross the cast text.
            for(int i=0;i<4;i++){
                float t=i==0?1.4f:i==1?4.2f:i==2?8.2f:16.6f;
                if(Front(t)!=foreground)continue;
                float opened=EaseBook((reach-t)/2.1f);
                if(opened<=0)break;
                Point(t,out float x,out float y);
                float flutter=phase+i*2.3f;
                float length=(i==0?17:i==1?14:13)*opened;
                float direction=i==0?side:-side;
                float angle=(direction<0?180:0)+direction*edge*((i==0?52:8)+5*Wave(flutter));
                x+=length*.42f*Wave(angle*.017453f+1.5708f);
                y+=length*.42f*Wave(angle*.017453f);
                TomeLeaf(x,y,length,angle,.66f*Wave(flutter*.83f));
            }
        }
    }

    void VineStroke(float x,float y,float endX,float endY,float width,bool front){
        float dx=endX-x,dy=endY-y;
        float length=(float)Math.Sqrt(dx*dx+dy*dy);
        if(length<.05f||width<.12f)return;
        float angle=(float)Math.Atan2(dy,dx)*57.29578f;
        Rotate(angle,x,y);
        float r=width*.5f;
        Box(x-r,y-r,length+width,width,front?"235221":"234536",r);
        Box(x-r*.55f,y-r*.78f,length+r,width*.53f,front?"DBA5D658":"BC669343",r*.5f);
        Rotate(-angle,x,y);
    }
}
}

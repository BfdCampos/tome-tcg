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

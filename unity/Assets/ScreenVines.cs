using System;

namespace Tome {
public abstract partial class GameScreen {
    float vineStart,vineSample=-1;

    // In page-local coordinates. The root first runs along the lower hem,
    // then each pair of shoots winds around the torn edge in opposite phases.
    void PageVines(float x,float y,float w,float h,float strength){
        if(time-vineSample>.12f)vineStart=time;
        vineSample=time;
        float scale=Math.Min(w/132,h/166);
        float growth=Math.Min(Unit(strength),Unit((time-vineStart)/.38f));
        if(scale<.08f||growth<=0)return;
        for(int side=-1;side<=1;side+=2){
            float edge=side<0?x:x+w;
            float phase=side<0?0:1.8f;
            float reach=Unit(growth*(side<0?1.08f:1));
            float sway=Wave(time*3.4f+phase);

            void Point(float t,int strand,out float px,out float py){
                float climb=t<.18f?t*t/.3276f:(t-.09f)/.91f;
                float root=Unit(1-t/.17f);
                float twist=Wave(phase+climb*16+climb*Wave(time*2.6f)*.7f);
                float drift=climb*(3*Wave(time*2.7f+climb*7+phase)+2*sway);
                float outside=3.8f+drift+strand*twist*(4.6f+climb);
                px=edge+side*(scale*outside-w*.22f*root*root);
                py=y+h*(1-.975f*climb)-scale*(1.8f*root+3*climb*sway);
            }

            // Overlap neighbouring stroke ends, keeping the dark outline
            // underneath the whole stem rather than drawing a row of dots.
            for(int strand=-1;strand<=1;strand+=2){
                float end=reach*(strand<0?.84f:1);
                int sections=(int)Math.Ceiling(39*end);
                Point(0,strand,out float ax,out float ay);
                for(int i=1;i<=sections;i++){
                    float t=Math.Min(i/39f,end);
                    Point(t,strand,out float bx,out float by);
                    float u=((i-1)/39f+t)*.5f/end;
                    float thickness=scale*(strand<0?2.65f:4.2f)*(1-.55f*u)*Unit(6*(1-u))*Unit(8*growth);
                    VineStroke(ax,ay,bx,by,thickness,strand>0);
                    ax=bx;ay=by;
                }
            }

            for(int i=0;i<6;i++){
                float t=.15f+i*.148f;
                float opened=EaseBook((reach*(i%2==0?.84f:1)-t)/.10f);
                if(opened<=0)break;
                Point(t,i%2==0?-1:1,out float px,out float py);
                float flutter=i*2.4f+phase+time*4;
                float angle=-90+side*((i%2==0?75:40)+14*Wave(flutter));
                float length=scale*(i%2==0?18:14)*opened;
                px+=length*.42f*Wave(1.5708f+angle*.017453f);
                py+=length*.42f*Wave(angle*.017453f);
                TomeLeaf(px,py,length,angle,.63f*Wave(flutter*.7f));
            }

            // Wind peels leaves from two different heights on each stem.
            for(int i=0;i<2;i++){
                float t=.33f+.37f*i;
                if(reach<=t)continue;
                float flight=(time*.95f+.49f*i+phase*.19f)%1;
                float a=phase+i*3.8f+flight*7.5f;
                float length=(i==0?13:18)*scale*EaseBook((reach-t)/.15f)
                    *EaseBook(flight/.14f)*EaseBook((1-flight)/.33f);
                if(length<1)continue;
                Point(t,1,out float px,out float py);
                px+=side*scale*(6+34*flight+8*Wave(a)*flight);
                py-=scale*(96*flight-22*flight*flight+5*Wave(a));
                TomeLeaf(px,py,length,-90+side*(45+105*flight+26*Wave(a)),.96f*Wave(a*1.27f));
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
        Box(x-r,y-r*.82f,length+width,width*1.35f,"A6153C28",r);
        Box(x-r,y-r,length+width,width,front?"418232":"245E3F",r);
        Box(x-r*.46f,y-r*.77f,length+r,width*.31f,front?"B7DC58":"71AC53",r*.3f);
        Rotate(-angle,x,y);
    }
}
}

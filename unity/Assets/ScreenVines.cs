using System;

namespace Tome {
public abstract partial class GameScreen {
    float vineStart,vineSample=-1;

    // A single fine shoot curls around each lower corner of the page.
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
            float sway=Wave(time*2.8f+phase);

            void Point(float t,out float px,out float py){
                float climb=t<.30f?t*t/.51f:(t-.15f)/.85f;
                float root=Unit(1-t/.32f);
                float bend=Wave(phase+climb*7+.45f*climb*sway);
                float outside=1.7f+2.45f*bend+climb*1.9f*sway;
                px=edge+side*(scale*outside-w*.13f*root*root);
                py=y+h*(1-(side<0?.35f:.41f)*climb)-scale*(1.5f+climb*sway);
            }

            const int sections=13;
            Point(0,out float ax,out float ay);
            for(int i=1;i<=sections;i++){
                float t=Math.Min((float)i/sections,reach);
                Point(t,out float bx,out float by);
                float u=((float)(i-1)/sections+t)*.5f/reach;
                float thickness=scale*(2.1f-1.3f*u)*Unit(6*growth);
                VineStroke(ax,ay,bx,by,thickness);
                if(t>=reach)break;
                ax=bx;ay=by;
            }

            int leaves=side<0?2:3;
            for(int i=0;i<leaves;i++){
                float t=side<0?.45f+i*.40f:.32f+i*.27f;
                float opened=EaseBook((reach-t)/.14f);
                if(opened<=0)break;
                Point(t,out float px,out float py);
                float flutter=i*2.4f+phase+time*3.8f;
                float angle=-90+side*((i==leaves-1?28:61)+12*Wave(flutter));
                float length=scale*(11-i)*opened;
                px+=length*.43f*Wave(1.5708f+angle*.017453f);
                py+=length*.43f*Wave(angle*.017453f);
                TomeLeaf(px,py,length,angle,.69f*Wave(flutter*.7f));
            }
        }
    }

    void VineStroke(float x,float y,float endX,float endY,float width){
        float dx=endX-x,dy=endY-y;
        float length=(float)Math.Sqrt(dx*dx+dy*dy);
        if(length<.05f||width<.12f)return;
        float angle=(float)Math.Atan2(dy,dx)*57.29578f;
        Rotate(angle,x,y);
        float r=width*.5f;
        Box(x-r,y-r,length+width,width,"CD305D32",r);
        Box(x-r*.55f,y-r*.78f,length+r,width*.53f,"C599C757",r*.5f);
        Rotate(-angle,x,y);
    }
}
}

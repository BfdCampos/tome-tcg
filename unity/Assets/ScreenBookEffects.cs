using System;

namespace Tome {
public abstract partial class GameScreen {
    float liftStart;

    // Two pulses: the socket releases a ring of motes, then the front
    // cover sheds a trail along its turning edge. No game RNG is consumed.
    void UnbindMagic(int id,float age){
        if(age<0)return;
        int c=id%3;
        if(c==1){
            if(age<=.78f)UnfurlLeaves(id,age);
            return;
        }
        bool fire=c==0;
        if(age>(fire?1.12f:.86f))return;
        float progress=Unit(age/OpenTime);
        float intensity=EaseBook(age/.08f)*EaseBook(fire?(.81f-age)/.36f:(.57f-age)/.22f);
        if(intensity>0){
            BookPose(id,progress,out float x,out float y,out float w,out float h,out float hinge);
            float edge=x+w*hinge;
            float top=y-h*.45f;
            if(fire){
                // As the turning edge reaches the left corner, carry its fire
                // around the top of the binding instead of off the screen.
                float turn=EaseBook((progress-.76f)/.24f);
                float run=EaseBook((age-OpenTime)/.42f);
                float foot=edge+turn*(56+58*run);
                OpeningMagic(0,foot,top+9+h*.19f*(1-turn),intensity,age/.81f,turn,-8*(1-turn));
            }else{
                float lip=edge+EaseBook((progress-.78f)/.22f)*38;
                OpeningMagic(2,lip,top+7,intensity,Unit(age/.58f),0,-12);
                if(age>.065f)OpeningMagic(2,lip,y+h*.42f,.73f*intensity,Unit((age-.065f)/.54f),0,30);
            }
        }
        for(int i=0;i<30;i++){
            bool fromSlot=i<10;
            float birth=fromSlot?0:(.22f+(i-10)*.037f)*OpenTime;
            float t=(age-birth)/((.27f+.04f*(i%5))*(fire?1.36f:1.13f));
            if(t<=0||t>=1)continue;
            float phase=i*2.39996f;
            float dx=Wave(phase),dy=Wave(phase+1.571f);
            float sx,sy;
            if(fromSlot){
                sx=SlotX(id)+dx*CoverWidth(id)*.41f;
                sy=SlotY(id)+dy*CoverHeight(id)*.36f;
            }else{
                BookPose(id,birth/OpenTime,out float x,out float y,out float w,out float h,out float hinge);
                sx=x+w*hinge;
                // Last particles stay on the margins, clear of any spell text.
                sy=y-h*(.45f-.09f*(i%4))+h*(i%3==0?.68f:0);
            }
            float travel=(2-t)*t*(fromSlot?44:34);
            float size=Wave(t*3.14159f)*(.8f+(i%4)*.17f);
            float px=sx+dx*travel,py=sy+dy*travel;
            if(fire){
                px+=8*Wave(phase+8*t);
                py-=61*t;
                Picture("glow",px-11*size,py-11*size,22*size,22*size);
                Fragment(0,px,py,size*1.9f,-75+24*Wave(t*8+phase));
            }else{
                py-=132*t*(1-t);
                Fragment(2,px,py,size*3.36f,0);
            }
        }
        if(!fire)return;
        // A few final sparks lift from the settled binding, above any text.
        for(int i=0;i<6;i++){
            float t=(age-OpenTime-.056f*i)/.47f;
            if(t<=0||t>=1)continue;
            float px=SpineX-HalfWidth+26+i*21+13*Wave(i*3+5*t);
            float py=SpineY-HalfHeight+19-(55+9*(i%3))*t;
            float r=Wave(t*3.14159f);
            Picture("glow",px-9*r,py-9*r,18*r,18*r);
            Fragment(0,px,py,1.7f*r,-80+26*Wave(i+6*t));
        }
    }

    // A few whole leaves travel with the lifting cover. The turning page
    // then releases a staggered spray along its outer edge, right to left.
    void UnfurlLeaves(int id,float age){
        for(int i=0;i<3;i++){
            float elapsed=age-i*.022f;
            float t=elapsed/.386f;
            if(t<=0||t>=1)continue;
            BookPose(id,Math.Min(.55f,elapsed/OpenTime),out float x,out float y,
                     out float w,out float h,out _);
            float side=i==1?1:-1;
            float phase=i*2.1f;
            float px=x+(side>0?w:0);
            px+=side*(6+22*t)+10*Wave(phase+7*t);
            float py=y+h*(i==2?.36f:-.29f)-104*t+16*t*t;
            float length=(i==0?29:20)*EaseBook(elapsed/.06f)*EaseBook((1-t)/.32f);
            if(length>=1)TomeLeaf(px,py,length,-90+side*(32+110*t),.84f*Wave(phase+7*t));
        }
        for(int i=0;i<5;i++){
            // Birth times follow the hinge's cosine, with a wider pause
            // at the right where the book is still opening slowly.
            float birth=.17f+i*.019f+(i==0?0:.017f);
            float elapsed=age-birth;
            float t=elapsed/.49f;
            if(t<=0||t>=1)continue;
            BookPose(id,birth/OpenTime,out float x,out float y,
                     out float w,out float h,out float hinge);
            float phase=2.38f*i;
            float drift=t*(2-t);
            float px=x+w*hinge+(i==0?48:-51)*drift+9*Wave(phase+7*t);
            // Clear the written area before the two pages come to rest.
            float py=y-h*.445f-(i==0?145:84)*drift+72*t*t+12*Wave(phase+5*t);
            float length=(i==2?30:17+i%3*4)*EaseBook(elapsed/.063f)*EaseBook((1-t)/.3f);
            float angle=(i==0?-50:-133)-82*t+29*Wave(phase+8*t);
            float tilt=(i==2?.58f:.87f)*Wave(phase+9*t);
            if(length>=1)TomeLeaf(px,py,length,angle,tilt);
        }
    }

    protected virtual void OpeningMagic(int colour,float x,float y,float size,float progress,float spread,float angle){}
}
}

using System;

namespace Tome {
public abstract partial class GameScreen {
    float liftStart;

    // Two pulses: the socket releases a ring of motes, then the front
    // cover sheds a trail along its turning edge. No game RNG is consumed.
    void UnbindMagic(int id,float age){
        if(age<0||age>.78f)return;
        int c=id%3;
        float progress=Unit(age/OpenTime);
        float intensity=EaseBook(age/.08f)*EaseBook((.48f-age)/.16f);
        if(intensity>0){
            BookPose(id,progress,out float x,out float y,out float w,out float h,out float hinge);
            float edge=x+w*hinge;
            float top=y-h*.45f;
            if(c==0){
                for(int i=0;i<4;i++){
                    float s=(i%2==0?1:.7f)*intensity;
                    Kindle(edge-4+Wave(i+age*19)*6,top+h*i*.105f,s,age*18+i*3);
                }
            }else if(c==2){
                Crest(edge,top+h*.10f,-1,intensity,progress);
                Crest(edge,y+h*.40f,1,intensity*.71f,progress);
            }else{
                for(int i=0;i<4;i++){
                    float a=age*16+i*1.57f;
                    float px=edge+17*Wave(a),py=top+h*.12f+28*Wave(a+1.1f);
                    Fragment(1,px,py,intensity*(4+2*Wave(a+1)),55*Wave(a)+45);
                }
            }
        }
        for(int i=0;i<30;i++){
            bool fromSlot=i<10;
            float birth=fromSlot?0:(.22f+(i-10)*.037f)*OpenTime;
            float t=(age-birth)/(.27f+.04f*(i%5));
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
            if(c==0){
                px+=6*Wave(phase+8*t);
                py-=48*t;
                Picture("glow",px-8*size,py-8*size,16*size,16*size);
                Fragment(0,px,py,size*1.53f,-75+24*Wave(t*8+phase));
            }else if(c==1){
                px+=12*Wave(phase+5*t);
                py-=46*t-28*t*t;
                float flutter=.52f+.48f*Math.Abs(Wave(phase+t*9));
                Fragment(1,px,py,4.2f*size*flutter,phase*53+t*174+32*Wave(phase+6*t));
            }else{
                py-=120*t*(1-t);
                Fragment(2,px,py,size*3.1f,0);
            }
        }
    }

    void Kindle(float x,float y,float s,float phase){
        Picture("glow",x-25*s,y-36*s,50*s,58*s);
        for(int i=0;i<9;i++){
            float u=i/9f;
            float r=(1-u)*9*s;
            float px=x+Wave(phase+u*5)*u*13*s,py=y-27*u*s;
            Sphere(px,py,r,spellEdge[0]);
            Sphere(px+1,py,r*.79f,spellBody[0]);
            if(i<5)Sphere(px,py+2,r*.48f,spellLight[0]);
        }
    }

    void Crest(float x,float y,float direction,float s,float progress){
        // A water ribbon curls back on itself; the white lip breaks
        // into free droplets as the book reaches full width.
        for(int i=0;i<24;i++){
            float u=i/23f,a=u*(3.45f+1.2f*progress);
            float radius=(25-14*u)*s;
            float dx=radius*Wave(a),dy=radius*Wave(a+1.571f)-25*s;
            float r=(8-6*u)*s;
            float px=x+direction*dx,py=y+dy;
            Sphere(px,py,r,spellEdge[2]);
            Sphere(px,py-1,r*.8f,spellBody[2]);
            Sphere(px,py-r*.64f,r*.36f,spellLight[2]);
        }
    }
}
}

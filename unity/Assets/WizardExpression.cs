using UnityEngine;
using static UnityEngine.Mathf;

public partial class WizardModel {
    Transform neutralMouth,joy,grief,leftTear,rightTear;

    Transform HappyFace(){
        var face=Joint(head,"Delighted",Vector3.zero);
        for(int side=-1;side<=1;side+=2){
            // The lids wrap back towards the temples, following the cheek.
            Sweep(face,Shadow,P(side*.087f,-.085f,-.437f),P(side*.154f,.041f,-.443f),
                  P(side*.234f,-.087f,-.386f),.01f,.024f,.008f);
        }
        Sweep(face,"63152C",P(-.099f,-.126f,-.417f),P(0,-.248f,-.452f),
              P(.099f,-.126f,-.417f),.005f,.044f,.005f,.48f);
        Oval(face,"FF7562",P(0,-.203f,-.454f),P(.048f,.017f,.009f));
        return face;
    }

    Transform SadFace(){
        var face=Joint(head,"Crestfallen",Vector3.zero);
        for(int side=-1;side<=1;side+=2){
            Sweep(face,Shadow,P(side*.083f,-.035f,-.438f),P(side*.154f,-.132f,-.444f),
                  P(side*.242f,-.065f,-.387f),.013f,.023f,.008f);
            Oval(face,"59C7FB",P(side*.174f,-.116f,-.428f),P(.065f,.031f,.029f),-side*9);
            Oval(face,"EDFFFF",P(side*.174f-.015f,-.111f,-.455f),P(.028f,.01f,.007f));
        }
        Sweep(face,"6A1D31",P(-.086f,-.212f,-.404f),P(0,-.094f,-.47f),
              P(.086f,-.212f,-.404f),.008f,.019f,.008f);
        leftTear=Tear(face);
        rightTear=Tear(face);
        return face;
    }

    static Transform Tear(Transform face){
        var drop=Joint(face,"Teardrop",Vector3.zero);
        Surface(drop,"Water","28ACFF",16,12,(u,v)=>{
            float r=.064f*Sin(PI*Pow(v,.71f));
            return P(r*Cos(u),v*.214f-.082f,r*Sin(u));
        });
        // A reflected sky colour collects at the foot of the droplet.
        Oval(drop,"82EFFF",P(.004f,-.038f,-.034f),P(.04f,.028f,.023f));
        Oval(drop,"FFFFFF",P(-.021f,.02f,-.057f),P(.015f,.029f,.01f),-19,12);
        return drop;
    }

    void Weep(Transform drop,float side,float seconds){
        // Pool below the eyelid, slide down the cheek, then detach and
        // accelerate vertically even as the head bows or wobbles.
        float t=Repeat(seconds,1.09f);
        float slide=Clamp01(t/.61f),fall=Max(0,t-.61f);
        float size=SmoothStep(0,1,t/.32f)*(1-SmoothStep(0,1,fall/.45f));
        float stretch=1+.27f*slide+.46f*fall;
        drop.localScale=P(size/stretch,size*stretch,size/stretch);
        drop.localRotation=Quaternion.Inverse(head.rotation);
        var cheek=P(side*(.171f+.055f*slide),-.118f-.166f*slide*slide,-.443f+.032f*slide);
        drop.position=head.TransformPoint(cheek)+Vector3.down*(5.8f*fall*fall)+Vector3.back*(.34f*fall);
    }

    void Expression(float age,int result){
        bool neutral=age<0;
        eyes.gameObject.SetActive(neutral);
        neutralMouth.gameObject.SetActive(neutral);
        if(joy!=null)joy.gameObject.SetActive(!neutral&&result>=0);
        if(grief!=null)grief.gameObject.SetActive(!neutral&&result<0);
        if(neutral)return;
        if(result<0){
            if(grief==null)grief=SadFace();
            Weep(leftTear,-1,age+.06f);
            Weep(rightTear,1,age+.37f);
        }else{
            if(joy==null)joy=HappyFace();
            float lift=result>0?.023f+.01f*Sin(age*13):.007f;
            joy.localPosition=P(0,lift,0);
        }
    }
}

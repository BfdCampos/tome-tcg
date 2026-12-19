using System;
using UnityEngine;
using static UnityEngine.Mathf;

// Procedural cloth, leather and metal. Each transform is a joint, and all
// surface positions are expressed in the coordinate system of that joint.
public partial class WizardModel {
    public Transform hand;
    readonly bool hero,wildflower,meadow;
    readonly Transform root;
    readonly Vector3 restPosition;
    readonly Quaternion restRotation;
    readonly Transform[] feet=new Transform[2];
    readonly Transform torso, head, hat, arm, freeArm, tails, eyes;
    readonly string coat, lining, scarf, trim, crown;
    const string Skin="FFE6C2", Hair="FFF3D5", Leather="834535", Boot="46263A",
        Buckle="FBAF49", Shadow="321E35", Cream="FFDB8D", Glove="B8785E";
    const float Tau=2*PI;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static Transform Joint(Transform p,string label,Vector3 at,float angle=0){
        var t=new GameObject(label).transform;
        t.SetParent(p,false);
        t.gameObject.layer=p.gameObject.layer;
        t.localPosition=at;
        t.localRotation=Quaternion.Euler(0,0,angle);
        return t;
    }

    // Closed angular seam. v runs from bottom to top.
    static void Surface(Transform parent,string label,string color,int segments,int bands,
                        Func<float,float,Vector3> sample){
        int n=segments*(bands+1);
        var vertices=new Vector3[n];
        var triangles=new int[segments*bands*6];
        int k=0;
        for(int j=0;j<=bands;j++){
            for(int i=0;i<segments;i++){
                int a=j*segments+i,b=j*segments+(i+1)%segments;
                vertices[a]=sample(Tau*i/segments,(float)j/bands);
                if(j==bands)continue;
                triangles[k++]=a; triangles[k++]=a+segments; triangles[k++]=b;
                triangles[k++]=b; triangles[k++]=a+segments; triangles[k++]=b+segments;
            }
        }
        var mesh=new Mesh {name=label,vertices=vertices,triangles=triangles};
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var part=Joint(parent,label,Vector3.zero).gameObject;
        part.AddComponent<MeshFilter>().sharedMesh=mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial=WizardMaterials.Get(color);
    }
    static void Oval(Transform p,string c,Vector3 centre,Vector3 radii,float lean=0,int sides=16){
        var q=Quaternion.Euler(0,0,lean);
        Surface(p,"Cabochon",c,sides,sides/2,(u,v)=>{
            float phi=(v-.5f)*PI;
            return centre+q*P(radii.x*Cos(phi)*Cos(u),radii.y*Sin(phi),radii.z*Cos(phi)*Sin(u));
        });
    }
    // Swept along a quadratic spine. The profile may taper at both ends.
    static void Sweep(Transform p,string color,Vector3 a,Vector3 b,Vector3 c,
                      float start,float middle,float end,float flat=1,int slices=8){
        var refAxis=Abs(Vector3.Dot((c-a).normalized,Vector3.forward))>.92f?Vector3.up:Vector3.forward;
        Surface(p,"Curved seam",color,12,slices,(u,v)=>{
            Vector3 ab=Vector3.Lerp(a,b,v),bc=Vector3.Lerp(b,c,v),t=(bc-ab).normalized;
            Vector3 x=Vector3.Cross(t,refAxis).normalized,z=Vector3.Cross(x,t);
            float r=Lerp(start,end,v)+(middle-(start+end)*.5f)*4*v*(1-v);
            return Vector3.Lerp(ab,bc,v)+r*(Cos(u)*x+flat*Sin(u)*z);
        });
    }
    static void Line(Transform p,string color,Vector3 a,Vector3 b,Vector3 c,float width){
        Sweep(p,color,a,b,c,width,width,width);
    }
    static void Band(Transform p,string c,float y,float rx,float rz,float h,float tilt=0){
        Surface(p,"Piping",c,40,8,(u,v)=>{
            float r=h*.5f*Cos(Tau*v);
            return P((rx+r)*Cos(u),y+h*Sin(Tau*v)+tilt*Cos(u),(rz+r)*Sin(u));
        });
    }
    public WizardModel(Transform parent,bool hero,WizardHat headwear,WizardOutfit outfit){
        this.hero=hero;
        root=parent;
        restPosition=root.localPosition;
        restRotation=root.localRotation;
        wildflower=headwear==WizardHat.Wildflower;
        meadow=outfit==WizardOutfit.Meadow;
        coat=meadow?"245364":"403556";
        lining=meadow?"759153":"675577";
        scarf=meadow?"EC421C":"733F49";
        trim=meadow?"FDC368":"F3C1A2";
        crown=wildflower?"FFE1AE":"F55921";
        torso=Joint(parent,"Spine",P(0,.58f,0));
        head=Joint(torso,"Head",P(0,.833f,0));
        head.localScale=P(1.16f,1.04f,1.09f);
        hat=Joint(head,"Hat",Vector3.zero);
        eyes=Joint(head,"Eyes",P(0,-.057f,-.438f));
        tails=Joint(torso,"Streamers",P(.23f,.52f,.23f));
        arm=Joint(torso,"Casting sleeve",P(-.253f,.395f,-.012f));
        freeArm=Joint(torso,"Free sleeve",P(.253f,.395f,-.012f));
        hand=Joint(arm,"Weapon socket",P(-.477f,.025f,-.368f));
        for(int s=-1;s<=1;s+=2){
            Leg(parent,s);
            Sleeve(s<0?arm:freeArm,s);
        }
        Body();Face();Hat();Scarf();Gear();
        Pose(0,0,0,0);
    }
    void Leg(Transform root,int s){
        var leg=Joint(root,"Footwork",P(s*.398f,0,0));
        feet[s<0?0:1]=leg;
        leg.localScale=P(1.14f,1.02f,1.13f);
        leg.localEulerAngles=P(0,-s*18,0);
        Oval(leg,"2E2338",P(0,.054f,-.064f),P(.125f,.052f,.217f));
        Oval(leg,Leather,P(0,.096f,-.072f),P(.124f,.074f,.208f));
        Oval(leg,Boot,P(-s*.022f,.178f,0),P(.123f,.137f,.136f),-s*16);
        Band(leg,Leather,.212f,.124f,.145f,.033f,s*.03f);
        Band(leg,"AD5F38",.185f,.128f,.148f,.009f,s*.03f);
        Band(leg,Boot,.132f,.118f,.143f,.012f,-s*.023f);
        Oval(leg,Buckle,P(.013f,.214f,-.15f),P(.023f,.025f,.01f));
        Oval(leg,"39344E",P(-s*.139f,.399f,.009f),P(.197f,.263f,.216f),s*28);
        Oval(leg,"343049",P(-s*.10f,.356f,-.045f),P(.189f,.136f,.184f),s*30);
    }
    void Sleeve(Transform p,int s){
        Vector3 dir=s==-1?hand.localPosition:P(.515f,.002f,.082f);
        var t=Joint(p,"Bell cuff",Vector3.zero);
        t.localRotation=Quaternion.FromToRotation(Vector3.up,dir);
        float d=dir.magnitude;
        Surface(t,"Pleated sleeve",coat,28,15,(u,v)=>{
            float r=.166f+.025f*Cos(v*PI*2)+.019f*Sin(6*u+v*3)+.019f*v;
            r+=.021f*Sin(v*17+Cos(u)*2f)*(1-v);
            if(v>.94f)r*=.52f;
            return P(r*Cos(u),d*v*.796f,r*Sin(u));
        });
        Band(t,trim,d*.70f,.195f,.19f,.042f);
        Band(t,lining,d*.5f,.18f,.17f,.022f,.019f);
        Band(t,Buckle,d*.55f,.186f,.183f,.009f,.019f);
        Band(t,Leather,d*.67f,.217f,.212f,.007f);
        Band(t,Buckle,d*.75f,.205f,.20f,.013f);
        Oval(t,Boot,P(0,d*.79f,0),P(.16f,.045f,.16f));
        Oval(t,Glove,P(0,d*.91f,0),P(.102f,.124f,.1f));
        if(s<0){
            for(int i=-1;i<=1;i++)
                Oval(p,Glove,dir+P(-.018f,i*.045f,-.052f),P(.078f,.03f,.046f),17);
            Oval(p,"D79C71",dir+P(.045f,.058f,-.016f),P(.051f,.069f,.056f),-48);
        }else for(int i=-1;i<=2;i++){
            Vector3 start=dir+P(-.023f,i*.026f,0);
            Vector3 tip=dir+P(i==2?.044f:.123f,i*.076f,-.019f);
            Sweep(p,Glove,start,(start+tip)/2+P(.018f,0,0),tip,.04f,.026f,.002f);
        }
    }

    // Layered split tunic. Trim and lining follow the same folds as the outer shell.
    Vector3 Hem(float u,float v,float inset=0){
        float radius=.31f+.284f*Pow(Max(0,1-v),2.6f)+.032f*v;
        radius+=(.033f*Cos(8*u+.6f*v)+.012f*Sin(13*u))*(1-v)+inset;
        float floor=-.176f+.056f*Cos(6*u)+.029f*Cos(3*u+.8f);
        return P(radius*Cos(u),Lerp(floor,.526f,v),radius*.855f*Sin(u));
    }
    void Body(){
        Surface(torso,"Coat",coat,64,20,(u,v)=>Hem(u,v));
        Surface(torso,"Lining",Shadow,64,4,(u,v)=>Hem(u,.28f*(1-v),-.005f));
        Surface(torso,"Hem",trim,64,3,(u,v)=>Hem(u,.087f*v,.006f));
        Surface(torso,"Woven border",trim,64,2,(u,v)=>Hem(u,.11f+.018f*v,.006f));
        if(meadow){
            Surface(torso,"Moss panels",lining,64,12,(u,v)=>{
                float lift=.13f+.45f*v;
                return Hem(u,lift,Cos(6*u)<-.2f?.006f:-.013f);
            });
        }
        // Embroidered, interlocking chevrons just above the hem.
        for(int side=-1;side<=1;side+=2){
            Surface(torso,"Braid",trim,96,3,(u,v)=>Hem(u,.27f+.11f*side*Cos(9*u)+v*.036f,.011f));
        }
        Band(torso,Leather,.218f,.35f,.305f,.044f,-.033f);
        Band(torso,Boot,.18f,.345f,.294f,.011f,-.033f);
        Oval(torso,coat,P(0,.405f,0),P(.343f,.196f,.292f));
    }
    void Face(){
        neutralMouth=Joint(head,"Mouth",Vector3.zero);
        Oval(head,Skin,P(0,-.024f,0),P(.494f,.381f,.434f),0,40);
        for(int s=-1;s<=1;s+=2){
            Oval(eyes,"52142A",P(s*.159f,0,.027f),P(.051f,.088f,.036f),s*6);
            Oval(eyes,"A53C1B",P(s*.159f,-.032f,-.002f),P(.038f,.048f,.011f),s*6);
            Oval(eyes,"FFFFE8",P(s*.159f-.011f,.033f,-.008f),P(.016f,.018f,.009f));
            Oval(head,"FF9B65",P(s*.244f,-.15f,-.353f),P(.067f,.046f,.032f),s*12);
            Sweep(neutralMouth,"932E24",P(0,-.151f,-.424f),P(s*.037f,-.178f,-.422f),P(s*.065f,-.146f,-.413f),.008f,.011f,.004f);
            Sweep(head,Hair,P(s*.323f,.067f,0),P(s*.445f,-.174f,-.101f),P(s*.643f,-.121f,-.09f),.087f,.147f,0,1.29f);
            Sweep(head,"F2C2A1",P(s*.37f,.059f,-.127f),P(s*.489f,-.171f,-.14f),P(s*.557f,-.219f,-.2f),.11f,.088f,.001f);
            Sweep(head,Hair,P(s*.37f,.14f,-.181f),P(s*.402f,-.081f,-.209f),P(s*.564f,-.081f,-.187f),.12f,.088f,.001f);
        }
        for(int i=0;i<7;i++){
            float a=i*PI/6,x=.41f*Cos(a),z=.36f*Sin(a);
            float end=-.23f-.077f*Sin(a*3f+.45f);
            Sweep(head,"E1A58E",P(x,.1f,z),P(x*1.12f,-.148f,z*1.14f),P(x*1.33f,end,z*1.38f),.135f,.155f,.006f);
            Sweep(head,Hair,P(x,.14f,z),P(x*1.36f,-.12f,z*1.42f),P(x*1.42f-.055f,end+.031f,z*1.51f),.125f,.119f,.003f);
        }
    }

    Vector3 Brim(float u,float radius){
        float wave=.079f*Sin(3*u-.2f)+.064f*Cos(u)+.035f*Cos(5*u);
        float lift=wave*Pow(radius/.89f,3)+.099f*Max(0,-Sin(u))*SmoothStep(0,1,(radius-.5f)*2.7f);
        return P(radius*Cos(u),.155f-.127f*radius+lift,radius*.876f*Sin(u));
    }
    Vector3 Cap(float u,float v){
        // A drooping crown, tip rolled forward along the local X tangent.
        float bend=SmoothStep(0,1,(v-.39f)*1.71f);
        float x=.59f*v*v+.121f*bend;
        float y=.07f+(wildflower?.665f:.718f)*Sin(v*2.05f)-.36f*bend*bend;
        float a=2.28f*bend+.17f*v;
        float r=.541f*Pow(1-v,.77f);
        float fold=.026f*Sin(6*u+v*4)+.022f*Cos(3*u-v*5);
        r*=1+fold*1.42f+Sin(v*33+2*Cos(u))*Exp(-Pow((v-.53f)*8,2))*.092f;
        return P(x+r*Cos(u)*Cos(a),y-r*Cos(u)*Sin(a),.038f*v+r*.93f*Sin(u));
    }
    void Hat(){
        Surface(hat,"Velvet underside","653447",72,8,(u,v)=>Brim(u,.34f+.54f*v)-P(0,.028f,0));
        Surface(hat,"Rippling brim",crown,72,14,(u,v)=>Brim(u,.88f-.427f*v));
        Surface(hat,"Bound edge",wildflower?"D98859":"AC3A28",72,6,(u,v)=>{
            return Brim(u,.879f+.017f*Sin(v*PI))-P(0,.014f*(1+Cos(v*PI)),0);
        });
        Surface(hat,"Gold thread",wildflower?"D68452":"FFB84D",72,2,(u,v)=>Brim(u,.829f-.017f*v)+P(0,.005f,0));
        Surface(hat,"Meander",wildflower?"E59A65":"D64B28",144,2,(u,v)=>Brim(u,.77f+.027f*Cos(18*u)-.013f*v)+P(0,.005f,0));
        Surface(hat,"Floppy crown",crown,56,50,Cap);
        // Tiny familiar nestled over the brim.
        for(int s=-1;s<=1;s+=2)
            Oval(hat,Shadow,Cap(5.17f+s*.149f,.195f+s*.012f),P(.031f,.038f,.03f));
        Oval(hat,Shadow,Cap(5.17f,.112f),P(.086f,.067f,.047f),16);
        if(!wildflower)return;
        var bloom=Joint(hat,"Wildflower",P(.028f,.299f,.418f));
        bloom.localEulerAngles=P(-24,-24,16);
        for(int i=0;i<6;i++){
            float a=i*1.047f;
            Vector3 dir=P(Cos(a),Sin(a),0);
            Sweep(bloom,i%2==0?"838331":"54632D",Vector3.zero,dir*.245f+P(.06f,.01f,-.035f),dir*(i%2==0?.353f:.411f)+P(0,0,-.085f),.014f,.081f,.001f,.44f);
            Line(bloom,"DDA546",P(0,0,.024f),dir*.18f+P(.035f,0,.044f),dir*.316f+P(0,0,-.038f),.006f);
        }
        for(int i=0;i<5;i++){
            float a=i*1.257f+.28f;
            Vector3 dir=P(Cos(a),Sin(a),0);
            Sweep(bloom,i%2==0?"F64C19":"FF7825",P(0,0,.046f),dir*.137f+P(0,0,.117f),dir*.231f+P(0,0,.06f),.024f,.084f,.004f,.61f);
        }
        Oval(bloom,"FFB11B",P(0,0,.117f),P(.065f,.065f,.055f));
    }
    void Scarf(){
        for(int i=0;i<3;i++){
            float sign=i%2==0?1:-1;
            Surface(torso,"Scarf folds",i==1?(meadow?"FF6F22":"985448"):scarf,44,12,(u,v)=>{
                float rx=.399f+.067f*Cos(v*Tau);
                float y=.492f+.064f*i+.086f*Sin(v*Tau)+.059f*sign*Cos(u)-.091f*Pow(Max(0,-Sin(u)),4);
                return P(rx*Cos(u),y,rx*Sin(u));
            });
        }
        for(int i=0;i<2;i++){
            Vector3 Tail(float u,float v,float trimOffset){
                float reach=i==0?.672f:.805f;
                float width=.093f+.037f*v+trimOffset;
                float x=v*reach+.108f*Abs(Cos(u))*Pow(v,8);
                float y=.084f*Sin(v*8+i*.8f)+(i==1?.126f:-.145f)*v+width*Cos(u);
                float z=.321f*v+.091f*Sin(v*4)+(.022f+trimOffset)*Sin(u);
                return P(x,y,z);
            }
            Surface(tails,"Flying scarf",i==1?scarf:meadow?"CD3216":"562D40",16,32,(u,v)=>Tail(u,v,0));
            Surface(tails,"Ribbon trim",meadow?"FF9F2B":"C48663",16,4,(u,v)=>Tail(u,.917f+.039f*v,.004f));
        }
    }
    void Gear(){
        foreach(int side in new[]{1,-1}){
            Vector3 a=P(-.246f,.518f,.251f*side),b=P(-.033f,.274f,.427f*side),c=P(.271f,.097f,.261f*side);
            Sweep(torso,Leather,a,b,c,.062f,.069f,.062f,.37f);
            for(int i=-1;i<=1;i+=2){
                Vector3 o=P(.031f*i,.037f*i,.021f*side);
                Line(torso,"D09053",a+o,b+o,c+o,.004f);
            }
            var clasp=Joint(torso,"Clasp",P(-.044f,.314f,.366f*side),-45);
            for(int layer=0;layer<3;layer++){
                float w=.124f-layer*.026f;
                string color=layer==0?Boot:layer==1?Buckle:meadow?"B5642C":"E43318";
                Surface(clasp,"Bezel",color,4,4,(u,v)=>{
                    float rad=(v==1?.001f:w)*(v==0?.82f:1);
                    return P(-side*Cos(u+.785f)*rad,Sin(u+.785f)*rad,side*(.027f*layer+.038f*(v-.5f)));
                });
            }
        }
        if(!meadow)return;
        var bag=Joint(torso,"Satchel",P(.223f,.063f,.39f),9);
        bag.localEulerAngles=P(-12,-14,9);
        bag.localScale=P(1.06f,1.12f,1);
        Surface(bag,"Rounded leather",Leather,28,18,(u,v)=>{
            float a=PI*(v-.5f);
            return P(.219f*RoundPower(Cos(u)*Cos(a)),.171f*RoundPower(Sin(a)),.111f*RoundPower(Sin(u)*Cos(a)));
        });
        Oval(bag,"9F5631",P(0,.075f,.099f),P(.205f,.104f,.037f));
        Oval(bag,Boot,P(0,.008f,.118f),P(.063f,.09f,.033f));
        Oval(bag,Buckle,P(0,.021f,.144f),P(.051f,.049f,.016f),0,8);
        Oval(bag,Leather,P(0,.021f,.154f),P(.028f,.026f,.009f),0,8);
        for(int i=0;i<3;i++){
            Vector3 start=P(.19f,.02f,.01f);
            Sweep(bag,i==1?"BA902B":"87932A",start,start+P(.12f,.06f-i*.055f,.052f),start+P(.217f-.016f*i,.114f-.12f*i,.017f),.012f,.042f,0,.49f);
        }
    }
    static float RoundPower(float x)=>Sign(x)*Pow(Abs(x),.48f);
    public void Pose(float clock,float charge,float release,float hurt){
        root.localPosition=restPosition;
        root.localRotation=restRotation;
        SetFeet(0,0);
        Expression(-1,0);
        float breath=Sin(clock*2.62f)*(1-.92f*release);
        torso.localPosition=P(.021f*breath+.067f*charge-.038f*release+.08f*hurt,
                              .58f+.019f*breath-.038f*charge,-.05f*release);
        torso.localRotation=Quaternion.Euler(5*release-12*hurt,9*charge-10*release,
                                             1.6f*breath-13*charge+10*release-9*hurt);
        head.localRotation=Quaternion.Euler((hero?0:5)+3*breath+9*charge-7*hurt,4*Sin(clock*1.6f)+(hero?1:-6),2*breath-5*charge);
        hat.localRotation=Quaternion.Euler(2*Sin(clock*2.62f-.6f),0,2*Sin(clock*2.62f-.3f)-6*release);
        arm.localRotation=Quaternion.Euler(0,0,-2*breath+26*hurt);
        hand.localRotation=Quaternion.Euler(0,0,32);
        freeArm.localRotation=Quaternion.Euler(0,-19*release+20*charge,-8+6*breath-24*charge+22*release);
        tails.localRotation=Quaternion.Euler(0,11*Sin(clock*3.3f),-12+6*Sin(clock*3.85f)+16*release+8*charge);
        eyes.localScale=P(1,Max(.086f,1-hurt-Clamp01((Sin(clock*1.7f)-.993f)*160)),1);
    }

    void SetFeet(float lift,float kick){
        for(int i=0;i<2;i++){
            int s=i==0?-1:1;
            feet[i].localPosition=P(s*(.398f+.054f*lift),lift*.045f,.092f*s*kick);
            feet[i].localRotation=Quaternion.Euler(15*s*kick,-s*18,9*s*lift);
        }
    }

    // Keep the idle breath and blink. Lift the chin toward the camera and
    // give a little two-beat wave, with the wrist clear of the brim.
    public void Greet(float clock){
        float t=clock%6f;
        float wave=SmoothStep(0,1,(t-.25f)/.46f)*SmoothStep(0,1,(2.06f-t)/.53f);
        root.localRotation=Quaternion.Euler(0,-5,0);
        head.localRotation=Quaternion.Euler(10+2*Sin(clock*2.62f),5+2*Sin(clock*1.6f),-3+5*wave);
        freeArm.localRotation=Quaternion.Euler(0,24*wave,-18+3*Sin(clock*2.62f)+wave*(37+8*Sin(10*t)));
        hand.localRotation=Quaternion.Euler(0,0,24+2*Sin(clock*2.2f));
    }

    // A complete reaction is sampled from elapsed seconds so that skipping
    // the clash, pausing, or dwelling on the result needs no animation state.
    public void React(float age,int result){
        float Ease(float start,float duration)=>SmoothStep(0,1,(age-start)/duration);
        float turn=Ease(0,hero?.36f:.21f);
        float pivot=Sin(PI*turn);
        float pose=Ease(.08f,.33f);
        float breath=Sin(age*2.8f);
        float pitch=0,roll=0,crouch=0,chin=7,nod=0;
        float casting=15,free=-46,grip=25,flutter=0;
        float jump=0;
        root.localRotation=restRotation*Quaternion.Euler(0,turn*(hero?138:-18),0);
        if(result>0){
            // Repeat the pair of leaps, keeping the turn, breathing and
            // expression on the uninterrupted result clock.
            float beat=age%1.92f;
            float Hop(float start,float duration){
                float t=Clamp01((beat-start)/duration);
                return 4*t*(1-t);
            }
            float first=Hop(.34f,.42f),second=Hop(.84f,.34f);
            float bounce=first+.73f*second;
            float land=Hop(.72f,.14f)+.74f*Hop(1.15f,.18f);
            float pump=SmoothStep(0,1,(beat-.25f)/.21f)
                      -.54f*SmoothStep(0,1,(beat-1.19f)/.26f)
                      -.46f*SmoothStep(0,1,(beat-1.45f)/.38f);
            jump=.265f*bounce;
            SetFeet(bounce,first-second);
            crouch=.095f*Hop(.11f,.24f)+.074f*land;
            roll=6*(second-first)+2.7f*breath;
            pitch=3*bounce-8*land;
            chin=8+4*bounce;
            nod=4.5f*Sin(age*5.2f);
            casting=8-32*pump-12*bounce+6*land;
            free=-28+64*pump+17*bounce+8*Sin(age*8);
            grip=33+9*bounce+4*breath;
            flutter=19*bounce-12*land;
        }else if(result<0){
            // Shoulders sink and shiver. Counter-rotate the head to leave
            // the eyes visible below the brim even in the deepest slump.
            float sink=Ease(.22f,.52f);
            float tremble=Sin(age*36)*(.34f+.66f*Pow(Max(0,Sin(age*4.1f)),4));
            pitch=-13*sink+2*breath;
            roll=(-4+1.7f*tremble)*sink;
            crouch=(.128f+.012f*breath)*sink;
            chin=7+1.3f*tremble;
            nod=6*sink+1.8f*tremble;
            casting=36+5*tremble;
            free=-61+4*tremble;
            grip=53+2*tremble;
            flutter=-16*sink;
        }else{
            float bow=Ease(.38f,.32f)-Ease(.75f,.42f);
            pitch=4-19*bow;
            chin=7-10*bow;
            crouch=.045f*bow;
            roll=1.4f*breath;
            casting=20-8*bow;
            free=-48+10*bow;
            grip=24+17*bow;
            flutter=-9*bow;
        }
        root.localPosition=restPosition+P(hero?.10f*turn:0,jump+.046f*pivot,0);
        torso.localPosition=Vector3.Lerp(torso.localPosition,P(.014f*breath,.58f-crouch+.013f*breath,0),turn);
        torso.localRotation=Quaternion.Slerp(torso.localRotation,Quaternion.Euler(pitch,0,roll),pose);
        head.localRotation=Quaternion.Slerp(head.localRotation,Quaternion.Euler(chin-pitch,hero?3:-4,nod),pose);
        hat.localRotation*=Quaternion.Euler(-flutter*.33f,0,-roll*.51f*pivot-flutter*.32f);
        tails.localRotation*=Quaternion.Euler(0,31*pivot,flutter*pose);
        arm.localRotation=Quaternion.Slerp(arm.localRotation,Quaternion.Euler(0,10,casting),pose);
        freeArm.localRotation=Quaternion.Slerp(freeArm.localRotation,Quaternion.Euler(0,24,free),pose);
        // Keep the weapon outside the brim. Sweep it low while turning,
        // then compensate the wrist for the raised or drooping sleeve.
        float bank=Lerp(32,grip,pose)+(hero?57:0)*pivot;
        hand.localRotation=Quaternion.Inverse(arm.localRotation)*Quaternion.Euler(0,0,bank);
        Expression(age,result);
    }

    // Solve from shoulder to wrist, then orient the weapon grip. The sleeve
    // and fingers remain fixed to their joints through the entire stroke.
    public void Aim(Transform view,Vector3 focus,float charge,float release){
        float weight=Clamp01(charge+release);
        if(weight<.0001f)return;
        float stroke=release/(charge+release);
        Vector3 aim=Vector3.ProjectOnPlane(focus-arm.position,view.forward).normalized;
        float side=hero?1:-1;
        // Retract the arm toward the waist and tilt the grip upright.
        // On release, both project along the same line through the focus.
        Vector3 windArm=view.TransformDirection(P(side*.55f,-.39f,-.74f));
        Vector3 windGrip=view.TransformDirection(P(side*.23f,.54f,-.81f));
        Vector3 punch=aim*.71f-view.forward*.704f;
        float reach=hero?.61f:.515f;
        Vector3 axis=aim*reach-view.forward*Sqrt(1-reach*reach);
        Vector3 forearm=Vector3.Slerp(windArm,punch,stroke);
        Vector3 direction=Vector3.Slerp(windGrip,axis,stroke);
        var reachRotation=Quaternion.FromToRotation(hand.position-arm.position,forearm);
        arm.rotation=Quaternion.Slerp(Quaternion.identity,reachRotation,weight)*arm.rotation;
        var aimRotation=Quaternion.FromToRotation(hand.up,direction);
        hand.rotation=Quaternion.Slerp(Quaternion.identity,aimRotation,weight)*hand.rotation;
    }
}

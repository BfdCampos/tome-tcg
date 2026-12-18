using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The leaf and two lathed rollers share one material and one draw call.
// UV0 samples the inked scroll. UV1 is (roller mask, paper contact shadow).
public sealed class QuestScrollMesh {
    public Mesh Mesh { get; }

    const int Across=40, Along=88, Around=40;
    const int SheetSize=(Across+1)*(Along+1);
    const float Closed=.439f, Open=.624f;
    const float RollRadius=.116f;

    // Sample cross sections of the two painted rollers, in original atlas
    // pixels. Each station gives both local centre lines and safe inner
    // half-heights, keeping the silhouettes in geometry rather than alpha.
    readonly struct Station {
        public readonly float x,radius;
        public readonly Vector3 upper,lower;
        public Station(float x,float radius,Vector3 upper,Vector3 lower){
            this.x=x;
            this.radius=radius;
            this.upper=upper;
            this.lower=lower;
        }
    }
    static Station Ring(float x,float r,float tx,float ty,float tr,float bx,float by,float br){
        return new Station(x,r,new Vector3(tx,ty,tr),new Vector3(bx,by,br));
    }
    static readonly Station[] Profile={
        // Left finial, shoulder, raised collar and binding.
        Ring(-1,0,           22,564,0,   21,953,0),
        Ring(-.996f,.024f,   24,564,6,   24,953,6),
        Ring(-.983f,.046f,   29,564,13,  29,953,12),
        Ring(-.963f,.062f,   36,564,17,  36,953,17),
        Ring(-.935f,.067f,   43,564,19,  42,953,18),
        Ring(-.932f,.087f,   46,564,24,  45,953,22),
        Ring(-.918f,.116f,   51,563,32,  51,953,34),
        Ring(-.898f,.136f,   58,563,39,  57,953,39),
        Ring(-.869f,.136f,   67,563,40,  66,953,40),
        Ring(-.854f,.123f,   73,563,38,  72,953,38),
        Ring(-.848f,.105f,   76,563,32,  75,953,32),
        Ring(-.839f,.115f,   79,563,35,  79,953,35),
        Ring(-.829f,.126f,   83,563,36,  83,953,36),
        Ring(-.815f,.117f,   88,563,34,  88,953,34),
        // Wound paper, slightly fuller towards the ends.
        Ring(-.780f,.119f,   98,562,32,  98,952,32),
        Ring(-.630f,.116f,  137,561,28, 137,951,29),
        Ring(-.420f,.114f,  201,561,26, 201,951,26),
        Ring(-.210f,.113f,  267,565,25, 267,953,25),
        Ring(0,.112f,       332,566,24, 332,954,24),
        Ring(.210f,.114f,   398,564,24, 398,954,24),
        Ring(.420f,.113f,   465,562,26, 465,954,24),
        Ring(.630f,.116f,   530,559,28, 530,955,26),
        Ring(.780f,.119f,   577,557,32, 577,955,31),
        // Right binding and finial.
        Ring(.815f,.117f,   588,558,34, 588,954,33),
        Ring(.829f,.126f,   594,558,35, 592,954,35),
        Ring(.839f,.115f,   597,559,34, 595,954,34),
        Ring(.848f,.105f,   600,559,32, 598,954,31),
        Ring(.854f,.123f,   603,559,38, 601,954,37),
        Ring(.869f,.136f,   611,559,40, 608,954,40),
        Ring(.898f,.136f,   619,559,39, 616,954,39),
        Ring(.918f,.116f,   625,559,32, 622,954,32),
        Ring(.932f,.087f,   630,559,23, 627,954,23),
        Ring(.935f,.067f,   633,559,18, 630,954,17),
        Ring(.963f,.062f,   640,559,16, 638,954,15),
        Ring(.983f,.046f,   646,559,12, 643,954,12),
        Ring(.996f,.024f,   650,559,5,  646,954,5),
        Ring(1,0,           651,559,0,  647,954,0)
    };
    static readonly int RollerSize=Profile.Length*Around;
    readonly Vector3[] vertices=new Vector3[SheetSize+2*RollerSize];
    readonly Vector2[] uv=new Vector2[SheetSize+2*RollerSize];
    readonly Vector2[] detail=new Vector2[SheetSize+2*RollerSize];
    float previous=-1,previousTop,previousBottom;

    public QuestScrollMesh(){
        Mesh=new Mesh { name="Illuminated quest parchment" };
        Mesh.MarkDynamic();
        var indices=new List<int>(6*(Across*Along+2*(Profile.Length-1)*Around));
        for(int y=0;y<Along;y++)for(int x=0;x<Across;x++){
            int i=y*(Across+1)+x;
            Quad(indices,i,i+Across+1,i+1,i+Across+2);
        }
        for(int side=0;side<2;side++)for(int j=0;j<Around;j++){
            int start=SheetSize+side*RollerSize;
            int row=start+j*Profile.Length,next=start+(j+1)%Around*Profile.Length;
            for(int k=0;k<Profile.Length-1;k++)
                Quad(indices,row+k,next+k,row+k+1,next+k+1);
        }
        Mesh.vertices=vertices;
        Mesh.SetTriangles(indices,0,false);
        Pose(0);
    }
    static void Quad(List<int> indices,int a,int b,int c,int d){
        indices.Add(a);indices.Add(b);indices.Add(c);
        indices.Add(c);indices.Add(b);indices.Add(d);
    }
    public void Pose(float reveal,float top=0,float bottom=0){
        reveal=Clamp(reveal,-1,1);
        if(Abs(reveal-previous)<.00001f&&top==previousTop&&bottom==previousBottom)return;
        previous=reveal;
        previousTop=top;
        previousBottom=bottom;
        // Negative reveal winds the sheet back until the spindles touch.
        float wind=Max(0,-reveal);
        float baseAxis=Lerp(Lerp(Closed,Open,reveal),.136f,wind);
        float upper=baseAxis+top,lower=baseAxis+bottom;
        for(int y=0;y<=Along;y++){
            float py=Lerp(-lower,upper,(float)y/Along);
            float distance=Min(upper-py,lower+py);
            float feed=Clamp01((upper-py<lower+py?top:bottom)*3);
            float curl=1-SmoothStep(0,1,distance/.20f);
            float shade=1-SmoothStep(0,1,(distance-.09f)/.105f);
            // Bend the final few millimetres into the tangent of the roll.
            float lip=feed*Exp(-Pow((distance-.117f)*17,2));
            for(int x=0;x<=Across;x++){
                int i=y*(Across+1)+x;
                float px=.89f*(2f*x/Across-1);
                float bow=.033f*px*px-.018f+.009f*Sin(px*4+py*6);
                vertices[i]=new Vector3(px,py,bow+.039f*curl-.063f*lip);
                // World-space paper pitch is constant through the entire
                // reveal. The ends feed out more text, never scaling it.
                uv[i]=new Vector2(.5f+px*.5f,.5f+py/1.52f);
                detail[i]=new Vector2(0,shade+.62f*lip);
            }
        }
        for(int j=0;j<Around;j++){
            float a=2*PI*j/Around;
            float sample=Sin(a);
            for(int side=0;side<2;side++){
                int start=SheetSize+side*RollerSize+j*Profile.Length;
                int sign=side==0?1:-1;
                float axis=side==0?upper:lower;
                float released=axis-baseAxis;
                float roll=Clamp01(released);
                // Each turn pays out less paper as the winding thins.
                float turn=(baseAxis-Open)/RollRadius+released/(RollRadius*(1-.095f*roll));
                float s=Sin(a+sign*turn),c=Cos(a+sign*turn);
                for(int k=0;k<Profile.Length;k++){
                    Station station=Profile[k];
                    Vector3 art=side==0?station.upper:station.lower;
                    float radius=station.radius*(1-(Abs(station.x)<.8f?.18f:.045f)*roll);
                    if(Abs(station.x)<.8f)radius=Lerp(radius,.136f,wind);
                    vertices[start+k]=new Vector3(station.x,sign*axis+radius*s,-.095f-radius*c);
                    uv[start+k]=new Vector2((art.x-10)/649f,1-(art.y-art.z*sample-511)/501f);
                    detail[start+k]=new Vector2(1,roll);
                }
            }
        }
        Mesh.vertices=vertices;
        Mesh.uv=uv;
        Mesh.uv2=detail;
        Mesh.RecalculateNormals();
        Mesh.RecalculateBounds();
    }
}

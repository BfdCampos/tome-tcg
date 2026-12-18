using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Closed codex in the XY plane. The decorated board faces the camera at -Z.
public static class BoundTomeMesh {
    // Add three folded sections between the boards. Translate the two
    // covers apart without thickening the leather, inlay or spine trim.
    const int Sections=17;
    public static float Depth(float z)=>z+Clamp(z,-.246f,.246f)*(Sections/14f-1);
    // Splitting the lid preserves book-local vertices, so both sections
    // coincide exactly before the first frame of rotation about the hinge.
    public static Mesh Create(int school,bool onlyLid=false,bool omitLid=false){
        var book=new Builder();
        if(!omitLid)book.Cover(false);
        if(!onlyLid){
            book.Cover(true);
            book.Binding(school);
            book.Paper();
            book.Ribbon(school);
        }
        return book.Finish();
    }
    public static Mesh PaperStack(){
        var book=new Builder();
        book.Paper();
        return book.Finish();
    }

    sealed class Builder {
        const int Face=0,Leather=1,PaperEdge=2,Brass=3,Ink=4;
        readonly List<Vector3> vertices=new List<Vector3>(3000);
        readonly List<Vector2> uvs=new List<Vector2>(3000);
        readonly List<int>[] indices={
            new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()
        };
        public Mesh Finish(){
            var mesh=new Mesh{name="Bound tome"};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uvs);
            mesh.subMeshCount=indices.Length;
            for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i,false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
        int Add(float x,float y,float z,float u,float v){
            int index=vertices.Count;
            vertices.Add(new Vector3(x,y,Depth(z)));
            uvs.Add(new Vector2(u,v));
            return index;
        }
        void Tri(int material,int a,int b,int c,bool flip){
            var dest=indices[material];
            dest.Add(a);dest.Add(flip?c:b);dest.Add(flip?b:c);
        }
        void Quad(int material,int a,int b,int c,int d,bool flip){
            Tri(material,a,b,c,flip);
            Tri(material,c,b,d,flip);
        }
        void Strip(int material,int a,int b,int count,bool flip=false,bool loop=false){
            for(int i=0;i<count-1;i++)Quad(material,a+i,a+i+1,b+i,b+i+1,flip);
            if(loop)Quad(material,a+count-1,a,b+count-1,b,flip);
        }

        // Each board is a rounded slab with a rolled shoulder, a dark
        // turn-in against the pages, and a raised wire inside the bevel.
        const int Corners=7,Contour=4*Corners;
        int BoardRing(float inset,float z){
            int start=vertices.Count;
            float r=Max(.036f,.102f-inset);
            for(int k=0;k<4;k++){
                float x=.0775f+(k==0||k==3?1:-1)*(.7725f-inset-r);
                float y=(k<2?1:-1)*(.86f-inset-r);
                for(int j=0;j<Corners;j++){
                    float angle=(k+j/(Corners-1f))*PI*.5f;
                    float px=x+r*Cos(angle),py=y+r*Sin(angle);
                    Add(px,py,z,(px+.665f)/1.485f,(py+.83f)/1.66f);
                }
            }
            return start;
        }
        void BoardPlane(int material,float inset,float z,bool back){
            int rim=BoardRing(inset,z);
            int centre=Add(.0775f,0,z,.5f,.5f);
            for(int i=0;i<Contour;i++)
                Tri(material,centre,rim+(i+1)%Contour,rim+i,back);
        }
        public void Cover(bool back){
            float sign=back?1:-1;
            BoardPlane(back?Leather:Face,.030f,sign*.322f,back);
            int row=BoardRing(.030f,sign*.322f);
            void Roll(float inset,float depth,int material){
                int next=BoardRing(inset,sign*depth);
                Strip(material,row,next,Contour,back,true);
                row=next;
            }
            Roll(.016f,.319f,Leather);
            Roll(.005f,.310f,Leather);
            Roll(0,.296f,Leather);
            Roll(.001f,.267f,Leather);
            Roll(.006f,.256f,Leather);
            Roll(.020f,.246f,Ink);
            BoardPlane(Ink,.020f,sign*.246f,!back);

            row=BoardRing(.105f,sign*.321f);
            Roll(.099f,.323f,Ink);
            Roll(.094f,.328f,Brass);
            Roll(.086f,.330f,Brass);
            Roll(.080f,.323f,Brass);
            Roll(.075f,.321f,Ink);
        }

        // Section of the hollow spine. Extend the leather tangent over the
        // hinge at each end of a narrow ellipse to meet the flat boards.
        const int ArcSteps=16,SpinePoints=ArcSteps+3;
        int SpineRow(float y,float radius){
            int row=vertices.Count;
            float v=(y+.86f)/1.72f;
            float width=.13f-(.33f-radius)*.86f;
            // Overlap the closed hinge (-.695), but stay behind the open
            // cover's clipping plane (-.693) so no spine tip pokes through.
            const float hingeEdge=-.694f;
            Add(hingeEdge,y,-radius,0,v);
            for(int i=0;i<=ArcSteps;i++){
                float angle=PI*(i/(float)ArcSteps-.5f);
                Add(-.72f-width*Cos(angle),y,radius*Sin(angle),(i+1f)/(ArcSteps+2),v);
            }
            Add(hingeEdge,y,radius,1,v);
            return row;
        }
        public void Binding(int school){
            int row=SpineRow(-.824f,.246f);
            void Turn(float y,float radius,int material){
                int next=SpineRow(y,radius);
                Strip(material,row,next,SpinePoints);
                row=next;
            }
            Turn(-.843f,.255f,Ink);
            Turn(-.856f,.272f,Leather);
            Turn(-.856f,.292f,Leather);
            Turn(-.846f,.305f,Leather);
            Turn(-.819f,.311f,Leather);
            int outer=row;
            Turn(-.78f,.303f,Leather);
            Turn(.78f,.303f,Leather);
            Turn(.819f,.311f,Leather);
            int topOuter=row;
            Turn(.846f,.305f,Leather);
            Turn(.856f,.292f,Leather);
            Turn(.856f,.272f,Leather);
            Turn(.843f,.255f,Leather);
            Turn(.824f,.246f,Ink);
            int topInner=row;
            Turn(-.824f,.246f,Ink);
            // Close the two hidden vertical seams beside the boards.
            int inner=row;
            Quad(Ink,inner,topInner,outer,topOuter,true);
            int last=SpinePoints-1;
            Quad(Ink,inner+last,topInner+last,outer+last,topOuter+last,false);

            int count=school==0?2:school==1?3:1;
            for(int i=0;i<count;i++){
                float y=(i-(count-1)*.5f)*(count==2?.70f:.53f);
                row=SpineRow(y-.063f,.302f);
                Turn(y-.054f,.314f,Ink);
                Turn(y-.046f,.325f,Brass);
                Turn(y-.034f,.330f,Brass);
                Turn(y+.034f,.330f,Brass);
                Turn(y+.046f,.325f,Brass);
                Turn(y+.054f,.314f,Brass);
                Turn(y+.063f,.302f,Ink);
            }
        }

        // Each folded group has its own projecting lip
        // and a shallow trough between it and the next group. The seam in
        // the perimeter UVs sits inside the spine.
        public void Paper(){
            const int steps=24,sections=Sections,count=4*steps+1;
            int previous=-1;
            for(int layer=0;layer<=sections*2;layer++){
                int row=vertices.Count;
                float v=layer/(sections*2f),z=Lerp(-.236f,.245f,v);
                float lip=layer%2==0?-.007f:.009f;
                for(int i=0;i<count;i++){
                    int side=(i/steps)%4;
                    float u=i/(count-1f),t=i%steps/(float)steps;
                    float distance=i==count-1?0:u;
                    float bend=.004f*Sin(53*distance)+.003f*Sin(101*distance+layer*.41f);
                    float ripple=.007f*Sin(74*distance+layer*.69f)+.004f*Sin(174*distance+layer*3.1f);
                    float edge=lip+ripple-.012f*Sin(PI*v);
                    float x=side==0?t:side==1?1:side==2?1-t:0;
                    float y=side==0?0:side==1?t:side==2?1:1-t;
                    float px=Lerp(-.75f,.802f+edge,x);
                    float py=(2*y-1)*(.810f+edge);
                    Add(px,py,z+bend*Sin(PI*v),u,v);
                }
                if(previous>=0)Strip(PaperEdge,previous,row,count);
                previous=row;
            }
        }

        // A folded bookmark emerges from the lower signatures. Its inlaid
        // border follows the cut of the fabric, including the V-shaped notch.
        public void Ribbon(int school){
            float[] across={-1,-.94f,-.81f,-.68f,-.5f,-.25f,0,.25f,.5f,.68f,.81f,.94f,1};
            float[] along={0,.15f,.32f,.55f,.75f,.91f,.976f,1};
            int cols=across.Length,rows=along.Length,front=vertices.Count;
            for(int side=0;side<2;side++){
                int start=vertices.Count;
                for(int j=0;j<rows;j++){
                    float t=along[j];
                    for(int i=0;i<cols;i++){
                        float u=across[i],x=Abs(u);
                        float cut=school==0?.098f*(1-x):school==1?.142f*x:
                            .115f*(1-Sqrt(1-u*u));
                        float y=Lerp(-.774f,-1.14f,t)+cut*t*t;
                        float z=-.184f-.094f*SmoothStep(0,1,(t-.27f)/.73f)+.013f*u*u+.011f*u*t;
                        if(side==1)z+=.016f;
                        Add(-.34f+.127f*u+.012f*Sin(t*PI),y,z,.5f+.5f*u,1-t);
                        if(j==0||i==0)continue;
                        int a=start+(j-1)*cols+i-1;
                        bool rim=i==1||i==cols-1||j==rows-1;
                        bool fillet=i==2||i==cols-2||j==rows-2;
                        Quad(rim?Ink:fillet?Brass:Leather,a,a+1,a+cols,a+cols+1,side==1);
                    }
                }
            }
            int back=front+rows*cols;
            for(int j=0;j<rows-1;j++){
                int a=front+j*cols,b=back+j*cols;
                Quad(Ink,a,a+cols,b,b+cols,false);
                a+=cols-1;b+=cols-1;
                Quad(Ink,a,a+cols,b,b+cols,true);
            }
            Strip(Ink,front+(rows-1)*cols,back+(rows-1)*cols,cols);
            Strip(Ink,front,back,cols,true);
        }
    }
}

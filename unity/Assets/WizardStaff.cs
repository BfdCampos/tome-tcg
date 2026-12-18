using System.Collections.Generic;
using UnityEngine;

// Staff-local Y follows the grip. The crystal and its orbit share the same
// anchor so a projectile starts at the crystal even while the arm swings.
public sealed class WizardStaff : IWizardWeapon {
    public enum Stone { Sunstone, Amethyst }
    public Transform CastOrigin { get; }
    readonly Transform crystal, spiral, glint;
    readonly Transform[] sparks = new Transform[12];
    readonly MeshRenderer facets, trails;
    const int Pearl=4;
    readonly Material[][] colours = new Material[5][];
    readonly Material[][] streaks = new Material[5][];
    readonly int idle;
    int previous = -1;

    static Transform Node(Transform parent, string name) {
        var obj = new GameObject(name);
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        return obj.transform;
    }

    // Separate triangle normals keep tiny bevels crisp. Bake all the timber,
    // brass and foliage into one static mesh per staff.
    sealed class Sculpt {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<List<int>> groups = new List<List<int>>();

        public void Face(int shade, Vector3 a, Vector3 b, Vector3 c) {
            while (groups.Count <= shade) groups.Add(new List<int>());
            var ids = groups[shade];
            ids.Add(points.Count); points.Add(a);
            ids.Add(points.Count); points.Add(b);
            ids.Add(points.Count); points.Add(c);
        }

        // Each control point is a centre plus a local radius.
        public void Sweep(int shade, int sides, params Vector4[] path) {
            var ring = new Vector3[2,sides];
            Vector3 u=Vector3.right;
            for (int j=0; j<path.Length; j++) {
                Vector3 point = path[j];
                Vector3 axis = ((Vector3)path[Mathf.Min(j+1,path.Length-1)] -
                                (Vector3)path[Mathf.Max(0,j-1)]).normalized;
                // Transport the section rather than flipping the bark seams
                // whenever an offshoot turns towards the viewer.
                u=Vector3.ProjectOnPlane(u,axis).normalized;
                if(u.sqrMagnitude<.5f)u=Vector3.Cross(axis,Vector3.up).normalized;
                Vector3 v = Vector3.Cross(axis,u);
                int cur = j%2, last = 1-cur;
                for (int i=0; i<sides; i++) {
                    float twist=shade==0 ? j*.15f : 0;
                    float angle = i*2*Mathf.PI/sides+twist;
                    float radius=shade==0 && i%4==1 ? path[j].w*1.1f : path[j].w;
                    ring[cur,i] = point + radius * (u*Mathf.Cos(angle)+v*Mathf.Sin(angle));
                }
                if (j==0) continue;
                for (int i=0; i<sides; i++) {
                    int n = (i+1)%sides;
                    int s = shade==0 && i%4==1 ? 1 : shade;
                    if (path[j-1].w>0) Face(s,ring[last,i],ring[last,n],ring[cur,i]);
                    if (path[j].w>0) Face(s,ring[cur,i],ring[last,n],ring[cur,n]);
                }
            }
        }

        public void Branch(params Vector4[] knots) {
            // Sample the radius along with the centre, preserving tapered tips.
            const int steps=6;
            var path=new Vector4[steps*(knots.Length-1)+1];
            for(int i=0;i<knots.Length-1;i++){
                var a=knots[Mathf.Max(0,i-1)];
                var b=knots[i];
                var c=knots[i+1];
                var d=knots[Mathf.Min(knots.Length-1,i+2)];
                for(int j=0;j<steps;j++){
                    float t=j/(float)steps;
                    path[steps*i+j]=b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*b-3*c+d-a)));
                }
            }
            path[path.Length-1]=knots[knots.Length-1];
            Sweep(0,12,path);
            var trim=new Vector4[path.Length];
            for(int i=0;i<path.Length;i++){
                float angle=i*.15f+.81f;
                float r=path[i].w;
                var dir=(Vector3)path[Mathf.Min(i+1,path.Length-1)]-(Vector3)path[Mathf.Max(0,i-1)];
                var u=Vector3.Cross(dir.normalized,Vector3.forward).normalized;
                var v=Vector3.Cross(dir.normalized,u);
                Vector3 pos=(Vector3)path[i]+r*(Mathf.Cos(angle)*u+Mathf.Sin(angle)*v);
                trim[i]=new Vector4(pos.x,pos.y,pos.z,r*.20f);
            }
            Sweep(2,6,trim);
        }

        public Mesh Bake(string name) {
            var mesh = new Mesh { name=name };
            mesh.SetVertices(points);
            mesh.subMeshCount=groups.Count;
            for (int i=0; i<groups.Count; i++) mesh.SetTriangles(groups[i],i);
            mesh.RecalculateNormals();
            return mesh;
        }
    }

    static MeshRenderer Mount(Transform t, Mesh mesh, params Material[] materials) {
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterials=materials;
        return renderer;
    }

    static Vector4 Ring(float y,float r) => new Vector4(0,y,0,r);
    static void Band(Sculpt b,float y,float r) {
        b.Sweep(2,12,Ring(y-.033f,r*.73f),Ring(y-.021f,r),Ring(y+.021f,r),Ring(y+.033f,r*.73f));
        b.Sweep(3,12,Ring(y+.003f,r),Ring(y+.009f,r+.003f),Ring(y+.016f,r));
    }

    static void Leaf(Sculpt b,Vector3 start,Vector3 stem,float width) {
        var side=new Vector3(-stem.y,stem.x,0).normalized;
        var ridge=new Vector4[11];
        var prev=start;
        var left=start;
        var right=start;
        for(int i=0;i<=10;i++){
            float t=i*.1f;
            float fold=Mathf.Sin(Mathf.PI*t);
            var middle=start+t*stem+side*(fold*.032f);
            var crown=middle+Vector3.forward*(.043f*fold);
            var edge=side*(width*fold*(1.3f-.66f*t));
            ridge[i]=new Vector4(crown.x,crown.y,crown.z,.009f*fold);
            if(i>0){
                b.Face(4,prev,left,crown);
                b.Face(4,left,middle+edge,crown);
                b.Face(5,prev,crown,right);
                b.Face(5,right,crown,middle-edge);
            }
            prev=crown;
            left=middle+edge;
            right=middle-edge;
        }
        b.Sweep(3,5,ridge);
    }

    static Mesh Carve() {
        var b=new Sculpt();
        b.Sweep(0,12,Ring(-.36f,0),Ring(-.31f,.066f),Ring(-.25f,.048f),
            Ring(.15f,.054f),Ring(.26f,.056f));
        Band(b,-.28f,.077f);
        Band(b,.18f,.072f);
        b.Branch(Ring(.19f,.055f),new Vector4(.021f,.34f,0,.059f),
            new Vector4(-.029f,.49f,.008f,.066f),new Vector4(.013f,.63f,0,.074f),
            new Vector4(.035f,.72f,0,.078f),Ring(.81f,0));
        // Two strands of hammered gold grow into the crown.
        for(int branch=0;branch<2;branch++){
            var vine=new Vector4[48];
            for (int i=0;i<vine.Length;i++) {
                float t=i/(vine.Length-1f);
                float a=9.7f*t+branch*Mathf.PI;
                float r=.059f+.024f*t;
                float bend=.024f*Mathf.Sin(t*Mathf.PI*2.53f);
                vine[i]=new Vector4(Mathf.Cos(a)*r+bend,.192f+t*.525f,Mathf.Sin(a)*r,
                    .014f*Mathf.Min(1,Mathf.Sin(Mathf.PI*t)*6));
            }
            b.Sweep(2+branch,7,vine);
        }
        // Unequal curling boughs surround the suspended stone. The long one
        // turns in behind it, leaving the warm core visible in silhouette.
        b.Branch(new Vector4(.026f,.647f,0,.056f),new Vector4(-.018f,.746f,-.035f,.079f),
            new Vector4(-.166f,.822f,-.041f,.066f),new Vector4(-.256f,.97f,-.026f,.049f),
            new Vector4(-.255f,1.125f,.006f,.037f),new Vector4(-.179f,1.247f,.046f,.021f),
            new Vector4(-.141f,1.318f,.08f,0));
        b.Branch(new Vector4(.011f,.57f,.009f,.051f),new Vector4(.072f,.716f,.063f,.071f),
            new Vector4(.19f,.82f,.069f,.057f),new Vector4(.246f,.935f,.037f,.039f),
            new Vector4(.231f,1.049f,-.017f,.022f),new Vector4(.204f,1.141f,-.055f,0));
        b.Sweep(2,12,Ring(.7f,.052f),Ring(.755f,.097f),Ring(.802f,.064f),Ring(.865f,0));
        b.Sweep(3,12,Ring(.752f,.095f),Ring(.761f,.098f),Ring(.776f,.083f));
        Leaf(b,new Vector3(-.072f,.741f,.008f),new Vector3(-.334f,-.027f,-.055f),.085f);
        Leaf(b,new Vector3(-.125f,.744f,.018f),new Vector3(-.148f,-.21f,.105f),.061f);
        Leaf(b,new Vector3(.092f,.714f,.01f),new Vector3(.254f,-.112f,.082f),.072f);
        Leaf(b,new Vector3(.157f,.792f,.027f),new Vector3(.225f,.01f,.022f),.045f);
        return b.Bake("Twisted rowan");
    }

    static Mesh Jewel(Stone stone) {
        var b=new Sculpt();
        Vector3 p=Vector3.up*.312f, q=Vector3.down*.233f;
        const int sides=8;
        var crown=new Vector3[sides];
        var rim=new Vector3[sides];
        for(int i=0;i<sides;i++){
            float a=i*2*Mathf.PI/sides;
            crown[i]=new Vector3(.134f*Mathf.Cos(a),.072f,.134f*Mathf.Sin(a));
            rim[i]=new Vector3(.153f*Mathf.Cos(a+.29f),-.028f,.153f*Mathf.Sin(a+.29f));
        }
        for(int i=0;i<sides;i++) {
            int n=(i+1)%sides;
            b.Face(i%2==0?1:2,crown[i],p,crown[n]);
            b.Face(i%4==0?3:1,crown[i],crown[n],rim[i]);
            b.Face(i%2==0?2:0,crown[n],rim[n],rim[i]);
            b.Face(i%2==0?0:1,rim[i],rim[n],q);
            // Hairline highlights follow the edges on alternating facets.
            if(i%2==0){
                b.Face(3,p,Vector3.Lerp(crown[i],crown[n],.15f),crown[i]*1.018f);
                b.Face(2,q,rim[i]*1.02f,Vector3.Lerp(rim[i],rim[n],.1f));
            }
        }
        return b.Bake(stone.ToString());
    }

    static Mesh Glint(){
        var b=new Sculpt();
        b.Sweep(0,4,Ring(-1,0),Ring(0,.18f),Ring(1,0));
        b.Sweep(0,4,new Vector4(-.8f,0,0,0),Ring(0,.18f),new Vector4(.8f,0,0,0));
        b.Sweep(0,4,new Vector4(0,0,-.8f,0),Ring(0,.18f),new Vector4(0,0,.8f,0));
        return b.Bake("Star flare");
    }
    static Mesh Swirls() {
        var b=new Sculpt();
        for(int i=0;i<2;i++){
            var path=new Vector4[28];
            for(int j=0;j<path.Length;j++) {
                float t=j/(path.Length-1f);
                float a=t*2.52f+i*Mathf.PI;
                path[j]=new Vector4(.375f*Mathf.Cos(a),.375f*Mathf.Sin(a),.145f*Mathf.Sin(2*a),
                    .018f*Mathf.Sin(Mathf.PI*t));
            }
            b.Sweep(i,5,path);
        }
        return b.Bake("Orbiting crescents");
    }

    void Palette(int i,string dark,string bright,string light) {
        colours[i]=new[]{WizardMaterials.Glow(dark),WizardMaterials.Glow(bright),
            WizardMaterials.Glow(light),WizardMaterials.Glow("FFFFEE")};
        streaks[i]=new[]{colours[i][1],colours[i][2]};
    }

    public WizardStaff(Transform hand,bool hero,Stone stone) {
        bool sunstone=stone==Stone.Sunstone;
        var staff=Node(hand,"Rowan staff");
        Mount(staff,Carve(),WizardMaterials.Get("572832"),WizardMaterials.Get("9C4825"),
            WizardMaterials.Get("FFA72B"),WizardMaterials.Glow("FFE78E"),
            WizardMaterials.Get(sunstone?"358440":"B32527"),WizardMaterials.Get(sunstone?"9FD949":"FF8924"));
        Palette(0,"BD183B","FF5437","FFBD7C");
        Palette(1,"048467","2BE990","CBFF94");
        Palette(2,"1158DE","29BFFF","BAF8FF");
        if(sunstone)Palette(3,"EF7211","FFBF17","FFF694");
        else Palette(3,"6314A6","BA50FC","F5C4FF");
        Palette(Pearl,"A097C5","E3DCFF","FFF9E9");
        idle=3;
        var tip=Node(staff,"Focus");
        CastOrigin=tip;
        tip.localPosition=Vector3.up*1.085f;
        crystal=Node(tip,"Gem");
        facets=Mount(crystal,Jewel(stone),colours[idle]);
        glint=Node(tip,"Catchlight");
        Mount(glint,Glint(),WizardMaterials.Glow("FFFFED"));
        glint.localPosition=new Vector3(-.086f,.128f,hero?.118f:-.118f);
        spiral=Node(tip,"Conjuring");
        trails=Mount(spiral,Swirls(),streaks[idle]);
        var b=new Sculpt();
        b.Sweep(0,4,Ring(-1,0),Ring(0,.45f),Ring(1,0));
        var spark=b.Bake("Glimmer");
        for(int i=0;i<sparks.Length;i++){
            sparks[i]=Node(tip,"Wisp");
            Mount(sparks[i],spark,WizardMaterials.Glow("FFFFCF"));
        }
        Pose(0,0,0,idle);
    }

    public void Pose(float clock,float charge,float release,int colour) {
        float burst=Mathf.Clamp01(release);
        float energy=Mathf.Clamp01(charge+burst);
        int index=energy<=.001f?idle:colour<0?Pearl:Mathf.Clamp(colour,0,2);
        if(index!=previous){
            facets.sharedMaterials=colours[index];
            trails.sharedMaterials=streaks[index];
            previous=index;
        }
        crystal.localRotation=Quaternion.Euler(0,clock*67+charge*180,0);
        crystal.localScale=Vector3.one*(1+.26f*energy+.022f*Mathf.Sin(clock*4));
        // The camera projects CastOrigin for the beam. Move the socket
        // itself so the gem, glint, particles and beam never drift apart.
        CastOrigin.localPosition=Vector3.up*(1.085f+.014f*Mathf.Sin(clock*3)*(1-burst)+.041f*charge);
        float twinkle=Mathf.Pow(.5f+.5f*Mathf.Cos(clock*3+(index==Pearl?0:idle)),6);
        glint.localScale=Vector3.one*(.026f+.087f*twinkle+.079f*energy);
        glint.localRotation=Quaternion.Euler(0,0,clock*49);
        bool active=energy>.01f;
        if(spiral.gameObject.activeSelf!=active) {
            spiral.gameObject.SetActive(active);
            foreach(var s in sparks)s.gameObject.SetActive(active);
        }
        if(!active)return;
        spiral.localRotation=Quaternion.Euler(17,clock*105,clock*300+charge*180);
        spiral.localScale=Vector3.one*(.5f+.52f*charge+.9f*burst);
        for(int i=0;i<sparks.Length;i++){
            float phase=Mathf.Repeat(clock*1.7f+i*.618f,1);
            float a=i*2.4f+clock*5;
            float radius=.13f+.47f*(1-phase)+.36f*burst;
            var dir=new Vector3(Mathf.Sin(a),Mathf.Cos(a),Mathf.Sin(i*3.7f+clock)).normalized;
            sparks[i].localPosition=dir*radius;
            sparks[i].localRotation=Quaternion.FromToRotation(Vector3.up,dir);
            sparks[i].localScale=Vector3.one*(energy*.061f*Mathf.Sin(phase*Mathf.PI));
        }
    }
}

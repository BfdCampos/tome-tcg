using UnityEngine;

// The same boards, fittings and page edges as the resting volume. Both
// the hinge and the paper lift with the cover, including on reverse motion.
public sealed class TomeHinge {
    const int Layer=25;
    const float Fold=-.695f;
    readonly Transform root,hinge;
    readonly MeshFilter lid,body,leftStack,leftLeaf,rightLeaf;
    readonly Mesh[] lids=new Mesh[3],bodies=new Mesh[3];
    readonly MeshRenderer[] renderers;
    readonly MaterialPropertyBlock appearance=new MaterialPropertyBlock();
    readonly Camera camera;
    readonly RenderTexture[] frames=new RenderTexture[6];
    readonly (int count,float t,float tilt)[] poses=new (int,float,float)[6];

    public TomeHinge(Material[] covers){
        root=new GameObject("Lift").transform;
        hinge=new GameObject("Binding").transform;
        hinge.SetParent(root,false);
        MeshFilter Part(string name,Transform parent,Material[] materials){
            var part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            part.layer=Layer;
            part.transform.SetParent(parent,false);
            part.GetComponent<MeshRenderer>().sharedMaterials=materials;
            return part.GetComponent<MeshFilter>();
        }
        body=Part("Bound pages",root,covers);
        lid=Part("Front board",hinge,covers);
        leftStack=Part("Turned pages",hinge,covers);
        leftStack.sharedMesh=BoundTomeMesh.PaperStack();
        MeshFilter Leaf(bool left){
            var paper=new Material(Resources.Load<Shader>("Design/OpenLeaves"));
            paper.SetFloat("_Side",left?0:1);
            var surface=Part(left?"Verso":"Recto",left?hinge:root,new[]{paper});
            surface.sharedMesh=Paper(left);
            return surface;
        }
        leftLeaf=Leaf(true);
        rightLeaf=Leaf(false);
        renderers=root.GetComponentsInChildren<MeshRenderer>();
        camera=new GameObject("Reading desk").AddComponent<Camera>();
        camera.enabled=false;
        camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.clear;
        camera.cullingMask=1<<Layer;
        camera.transform.position=new Vector3(0,0,-5);
        camera.nearClipPlane=1;
        camera.farClipPlane=10;
    }

    static Mesh Paper(bool left){
        const int n=48;
        var v=new Vector3[2*(n+1)];
        var uv=new Vector2[v.Length];
        var tris=new int[6*n];
        for(int i=0;i<=n;i++){
            float t=(float)i/n,x=Fold+t*1.493f;
            float bow=.078f*Mathf.Sin(Mathf.PI*Mathf.Pow(t,.65f));
            for(int j=0;j<2;j++){
                v[2*i+j]=new Vector3(x,(j-.5f)*(1.61f-.024f*bow),left?bow:-bow);
                uv[2*i+j]=new Vector2(left?1-t:t,j);
            }
            if(i==n)continue;
            int p=2*i;
            tris[i*6]=p;tris[i*6+1]=p+1;tris[i*6+2]=p+2;
            tris[i*6+3]=p+2;tris[i*6+4]=p+1;tris[i*6+5]=p+3;
        }
        var mesh=new Mesh{name="Curved vellum",vertices=v,uv=uv,triangles=tris};
        mesh.RecalculateNormals();
        return mesh;
    }
    public void Draw(int school,bool rival,int count,float x,float y,float w,float h,float tilt,float t){
        int slot=school+(rival?3:0);
        if(!frames[slot])frames[slot]=new RenderTexture(864,512,24,RenderTextureFormat.ARGB32){
            filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true,wrapMode=TextureWrapMode.Clamp
        };
        var target=frames[slot];
        float opening=Mathf.SmoothStep(0,1,t);
        if(!target.IsCreated()||poses[slot]!=(count,t,tilt)){
            if(!lids[school]){
                lids[school]=BoundTomeMesh.Create(school,onlyLid:true);
                bodies[school]=BoundTomeMesh.Create(school,omitLid:true);
            }
            lid.sharedMesh=lids[school];
            body.sharedMesh=bodies[school];
            float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.95f,t));
            float pitch=31*tilt+10*opening;
            root.localRotation=Quaternion.Euler(pitch,0,0);
            root.localPosition=new Vector3(-Fold,.073f*(1-opening),0);
            // Z moves from the front board to the middle of the binding.
            hinge.localPosition=new Vector3(Fold,0,BoundTomeMesh.Depth(-.288f)*(1-turn));
            hinge.localRotation=Quaternion.Euler(0,180*t,0);
            lid.transform.localPosition=-hinge.localPosition;
            leftStack.transform.localScale=new Vector3(1,1,Mathf.Max(.001f,turn));
            leftStack.transform.localPosition=lid.transform.localPosition+Vector3.forward*(BoundTomeMesh.Depth(-.236f)*(1-turn));
            leftStack.gameObject.SetActive(turn>.01f);
            leftLeaf.transform.localPosition=lid.transform.localPosition+Vector3.forward*Mathf.Lerp(
                BoundTomeMesh.Depth(-.234f),BoundTomeMesh.Depth(.25f),turn);
            leftLeaf.transform.localScale=new Vector3(1,1,turn);
            rightLeaf.transform.localPosition=Vector3.back*BoundTomeMesh.Depth(.248f);
            rightLeaf.transform.localScale=new Vector3(1,1,opening);
            appearance.SetFloat("_School",school);
            appearance.SetFloat("_Count",count);
            appearance.SetFloat("_Rival",rival?1:0);
            appearance.SetFloat("_Open",Mathf.SmoothStep(0,1,t*2));
            foreach(var r in renderers)r.SetPropertyBlock(appearance);
            camera.targetTexture=target;
            camera.orthographicSize=1.13f-.08f*opening;
            camera.aspect=1.94f/camera.orthographicSize;
            camera.Render();
            poses[slot]=(count,t,tilt);
        }
        // Keep the board's hinge aligned with the particle origins.
        float width=w*(2.10f+.31f*opening);
        float centre=x+w*(1-opening)*.084f;
        GUI.DrawTexture(new Rect(centre-width*.5f,y-h*.5f,width,h),target);
    }
}

using UnityEngine;

// A single double-sided sheet for the active spread. All lengths in the
// render camera are in page widths, with the origin on the binding.
public sealed class TurningLeaf {
    const int Layer=24;
    const float Distance=5.5f,FrameWidth=2.44f,FrameHeight=1.4f;
    readonly Camera camera;
    readonly Material paper;
    readonly RenderTexture image;
    Texture lastFront,lastBack;
    float lastAspect,lastProgress;
    int lastDirection;

    public TurningLeaf(){
        var sheet=new GameObject("Turning leaf",typeof(MeshFilter),typeof(MeshRenderer));
        sheet.layer=Layer;
        sheet.GetComponent<MeshFilter>().sharedMesh=Grid();
        paper=new Material(Resources.Load<Shader>("Design/Turn"));
        sheet.GetComponent<MeshRenderer>().sharedMaterial=paper;
        image=new RenderTexture(768,576,24,RenderTextureFormat.ARGB32){
            name="Curled parchment",useMipMap=true,autoGenerateMips=true,
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,mipMapBias=-.3f
        };
        camera=new GameObject("Page turn camera").AddComponent<Camera>();
        camera.enabled=false;
        camera.transform.position=Vector3.back*Distance;
        camera.cullingMask=1<<Layer;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.clear;
        camera.nearClipPlane=1;
        camera.farClipPlane=8;
        camera.targetTexture=image;
    }

    static Mesh Grid(){
        const int cols=56,rows=48;
        var points=new Vector3[(cols+1)*(rows+1)];
        var triangles=new int[cols*rows*6];
        int cursor=0;
        for(int y=0;y<=rows;y++)for(int x=0;x<=cols;x++){
            int a=y*(cols+1)+x,b=a+cols+1;
            points[a]=new Vector3(x/(float)cols,y/(float)rows,0);
            if(x==cols||y==rows)continue;
            triangles[cursor++]=a;
            triangles[cursor++]=b;
            triangles[cursor++]=a+1;
            triangles[cursor++]=a+1;
            triangles[cursor++]=b;
            triangles[cursor++]=b+1;
        }
        var mesh=new Mesh{name="Flexible page",vertices=points,triangles=triangles};
        // The vertex shader moves the sheet to either side of the gutter.
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(3,4,3));
        return mesh;
    }

    public void Draw(Texture front,Texture back,float spineX,float y,float width,float height,
                     float progress,int direction){
        if(width<=0||height<=0)return;
        progress=Mathf.Clamp01(progress);
        float aspect=height/width;
        if(!image.IsCreated()||front!=lastFront||back!=lastBack||aspect!=lastAspect||
           progress!=lastProgress||direction!=lastDirection){
            paper.SetTexture("_Front",front);
            paper.SetTexture("_Back",back);
            paper.SetFloat("_Height",aspect);
            paper.SetFloat("_Progress",progress);
            paper.SetFloat("_Direction",direction<0?-1:1);
            camera.fieldOfView=2*Mathf.Atan(FrameHeight*aspect/(2*Distance))*Mathf.Rad2Deg;
            camera.aspect=FrameWidth/(FrameHeight*aspect);
            camera.Render();
            lastFront=front;
            lastBack=back;
            lastProgress=progress;
            lastDirection=direction;
            lastAspect=aspect;
        }
        GUI.DrawTexture(new Rect(spineX-width*FrameWidth*.5f,y-height*(FrameHeight-1)*.5f,
                                 width*FrameWidth,height*FrameHeight),image);
    }
}

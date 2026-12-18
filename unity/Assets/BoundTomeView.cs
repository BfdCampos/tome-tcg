using UnityEngine;

// Share a portrait camera across the six sockets and the smaller log icons.
// The cache invalidates only when the angle or engraved count changes.
public sealed class BoundTomeView {
    const int Layer=26;
    readonly Camera camera;
    readonly MeshFilter filter;
    readonly MeshRenderer renderer;
    readonly Mesh[] volumes=new Mesh[3];
    readonly Material[] surfaces=new Material[5];
    readonly RenderTexture[] images=new RenderTexture[12];
    readonly (int count,float tilt)[] poses=new (int,float)[12];
    readonly MaterialPropertyBlock paint=new MaterialPropertyBlock();

    public BoundTomeView(Texture2D art,Texture2D numerals){
        var book=new GameObject("Elemental volume",typeof(MeshFilter),typeof(MeshRenderer));
        book.layer=Layer;
        filter=book.GetComponent<MeshFilter>();
        renderer=book.GetComponent<MeshRenderer>();
        var shader=Resources.Load<Shader>("Design/Cover");
        for(int i=0;i<surfaces.Length;i++){
            var material=surfaces[i]=new Material(shader);
            material.SetFloat("_Part",i);
            material.SetTexture("_MainTex",art);
            material.SetTexture("_Digits",numerals);
        }
        renderer.sharedMaterials=surfaces;
        camera=new GameObject("Book portrait").AddComponent<Camera>();
        camera.enabled=false;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.clear;
        camera.cullingMask=1<<Layer;
        camera.nearClipPlane=1;
        camera.farClipPlane=9;
    }
    TomeHinge hinge;
    public void Opening(int school,bool rival,int count,float spine,float y,float w,float h,float tilt,float t){
        if(hinge==null)hinge=new TomeHinge(surfaces);
        hinge.Draw(school,rival,count,spine,y,w,h,tilt,t);
    }
    public void Draw(int school,bool rival,Rect bounds,float tilt,int count){
        int slot=school+(rival?3:0)+(count<0?6:0);
        var rt=images[slot];
        if(!rt){
            images[slot]=rt=new RenderTexture(320,352,24,RenderTextureFormat.ARGB32){
                name="Tome "+slot,filterMode=FilterMode.Trilinear,useMipMap=true,
                autoGenerateMips=true,wrapMode=TextureWrapMode.Clamp,mipMapBias=-.32f
            };
        }
        if(!rt.IsCreated()||poses[slot]!=(count,tilt)){
            if(!volumes[school])volumes[school]=BoundTomeMesh.Create(school);
            filter.sharedMesh=volumes[school];
            filter.transform.localRotation=Quaternion.Euler(31*tilt,0,0);
            paint.SetFloat("_School",school);
            paint.SetFloat("_Rival",rival?1:0);
            paint.SetFloat("_Count",count);
            renderer.SetPropertyBlock(paint);
            camera.targetTexture=rt;
            camera.transform.position=new Vector3(0,-.14f+.035f*tilt,-6.2f);
            camera.fieldOfView=2*Mathf.Atan((1.095f+.012f*tilt)/6.2f)*Mathf.Rad2Deg;
            camera.aspect=.845f;
            camera.Render();
            poses[slot]=(count,tilt);
        }
        GUI.DrawTexture(bounds,rt);
    }
}

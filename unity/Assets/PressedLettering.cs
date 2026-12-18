using UnityEngine;

// Bake the plate and the type together, so both follow the same subpixel motion.
public sealed class PressedLettering : System.IDisposable {
    readonly Font title,body;
    readonly Plate[] cache=new Plate[28];
    int stamp;

    sealed class Plate {
        public Texture2D atlas;
        public Rect uv;
        public string label;
        public bool gold;
        public int size,lastUse;
        public float aspect,height;
        public RenderTexture face;
    }

    public PressedLettering(Font title,Font body){
        this.title=title;
        this.body=body;
    }

    public void Draw(Texture2D atlas,Rect uv,Rect bounds,string label,bool gold,int size){
        if(Event.current.type!=EventType.Repaint||bounds.width<=0||bounds.height<=0)return;
        float aspect=bounds.width/bounds.height;
        // Press and hover change the scale but preserve the button's aspect.
        // Accept even a transition straight from fully pressed to fully lifted.
        int slot=0;
        Plate plate=null;
        for(int i=0;i<cache.Length;i++){
            var p=cache[i];
            if(p==null){slot=i;break;}
            if(p.size==size&&p.gold==gold&&p.label==label&&p.atlas==atlas&&p.uv==uv&&
               Mathf.Abs(p.aspect-aspect)<.001f&&Mathf.Abs(bounds.height-p.height)<p.height*.1f){
                plate=p;
                break;
            }
            if(p.lastUse<cache[slot].lastUse)slot=i;
        }
        if(plate==null){
            if(cache[slot]!=null)Object.Destroy(cache[slot].face);
            int w=Mathf.Clamp(Mathf.RoundToInt(bounds.width*2.25f),1,768);
            int h=Mathf.Max(1,Mathf.RoundToInt(w/aspect));
            plate=cache[slot]=new Plate{
                atlas=atlas,uv=uv,label=label,gold=gold,size=size,aspect=aspect,height=bounds.height,
                face=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32){
                    useMipMap=true,autoGenerateMips=false,filterMode=FilterMode.Trilinear,
                    mipMapBias=-.5f,wrapMode=TextureWrapMode.Clamp
                }
            };
        }
        plate.lastUse=++stamp;
        if(!plate.face.IsCreated())Impress(plate);
        GUI.DrawTexture(bounds,plate.face);
    }

    void Impress(Plate p){
        var face=p.face;
        var previous=RenderTexture.active;
        GL.PushMatrix();
        try{
            // Blitting the exact source region preserves the alpha of the carved ends.
            Graphics.Blit(p.atlas,face,p.uv.size,p.uv.position);
            RenderTexture.active=face;
            GL.LoadPixelMatrix(0,face.width,0,face.height);
            float scale=face.height/p.height;
            float height=Mathf.Min(face.height*.40f,p.size*scale*.84f);
            float relief=Mathf.Min(scale,height*.065f);
            Font font=p.size>=16?title:body;
            void Layer(float dx,float dy,Color32 ink){
                ParchmentInk.Print(font,p.label,face.width*.5f+dx*relief,face.height*.51f+dy*relief,
                                   face.width*.735f,height,ink);
            }
            if(p.gold){
                // Recessed chestnut letters catch light on the lower lip.
                Layer(.25f,-1.1f,new Color32(255,244,178,217));
                Layer(-.35f,.67f,new Color32(68,27,8,185));
                Layer(0,0,new Color32(61,23,9,255));
            }else{
                // A warm ivory inlay stands proud of the dark enamel.
                Layer(.52f,-1.55f,new Color32(16,7,14,231));
                Layer(.18f,-.72f,new Color32(160,91,36,233));
                Layer(-.18f,.45f,new Color32(255,255,227,182));
                Layer(0,0,new Color32(255,236,184,255));
            }
        }finally{
            GL.PopMatrix();
            RenderTexture.active=previous;
        }
        face.GenerateMips();
    }

    public void Dispose(){
        for(int i=0;i<cache.Length;i++){
            if(cache[i]!=null)Object.Destroy(cache[i].face);
            cache[i]=null;
        }
    }
}

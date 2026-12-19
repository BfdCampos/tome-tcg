using UnityEngine;

// One camera and one mesh serve both players. At rest the board reuses the
// last frame of each scroll, including the ink and the lighting on its rollers.
public sealed class QuestScrollView {
    const int Layer=27;
    readonly QuestInk ink;
    readonly QuestScrollMesh scroll=new QuestScrollMesh();
    readonly Transform surface;
    readonly Camera camera;
    readonly Material paper;
    // The two battlefield scrolls and three opening offers share one renderer.
    const int Slots=5;
    readonly RenderTexture[] frames=new RenderTexture[Slots];
    readonly RenderTexture[] embers=new RenderTexture[2];
    Material burning;
    readonly string[] lines=new string[Tome.QuestBook.MaxSteps];
    readonly string[] rewards=new string[Tome.QuestBook.MaxSteps];
    readonly (int quest,int step,bool abandoning,float reveal,float facing,float expand,float strike)[] states=
        new (int,int,bool,float,float,float,float)[Slots];

    public QuestScrollView(Texture2D equipment,Font title,Font body){
        var page=new GameObject("Rolled parchment",typeof(MeshFilter),typeof(MeshRenderer));
        page.layer=Layer;
        surface=page.transform;
        page.GetComponent<MeshFilter>().sharedMesh=scroll.Mesh;
        paper=new Material(Resources.Load<Shader>("Design/Scroll"));
        paper.SetTexture("_Atlas",equipment);
        page.GetComponent<MeshRenderer>().sharedMaterial=paper;
        ink=new QuestInk(equipment,title,body,paper);
        camera=new GameObject("Quest portrait").AddComponent<Camera>();
        camera.enabled=false;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.clear;
        camera.cullingMask=1<<Layer;
        camera.transform.position=new Vector3(0,0,-4.5f);
    }

    public void Draw(int side,float cx,float cy,float width,float reveal,float facing,
                     int quest,int step,bool abandoning,float expand,float strike=0,float burn=0){
        if(Event.current.type!=EventType.Repaint)return;
        if(burn>=1)return;
        int slot=side;
        reveal=Mathf.Clamp(reveal,-1,1);
        expand=Mathf.Clamp01(expand)*Mathf.Clamp01(1+reveal);
        strike=Mathf.Clamp01(strike);

        var key=(quest,step,abandoning,reveal,facing,expand,strike);
        if(!frames[slot]){
            frames[slot]=new RenderTexture(480,800,24,RenderTextureFormat.ARGB32){
                filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true
            };
        }
        var target=frames[slot];
        if(!target.IsCreated()||!states[slot].Equals(key)){
            var definition=quest<0?null:Tome.QuestBook.Get(quest);
            for(int i=0;i<lines.Length;i++){
                var task=definition!=null&&i<definition.tasks.Count?definition.tasks[i]:null;
                lines[i]=task?.goal;
                rewards[i]=task?.Reward;
            }
            if(abandoning&&quest>=0&&step<lines.Length){
                lines[step]="Abandon queued";
                rewards[step]="Undo";
            }
            string title=definition?.title??"Journey complete";
            int count=lines.Length;
            while(count>0&&string.IsNullOrEmpty(lines[count-1]))count--;
            int past=count==0?0:Mathf.Clamp(step,0,count-1);
            int future=Mathf.Max(0,count-1-past);
            bool titleOnly=slot>=2&&expand==0;
            paper.SetFloat("_Rule",count==0||titleOnly?0:1);
            paper.SetFloat("_Rival",side==1?1:0);
            paper.SetFloat("_Wrapped",count>0&&QuestInk.Wraps(lines[past],rewards[past])?1:0);
            paper.SetVector("_Roll",new Vector4(past,future,strike,QuestInk.Pitch));
            paper.mainTexture=ink.Bake(slot,title,lines,rewards,step,titleOnly);
            float feed=expand*QuestInk.Pitch*1.52f/768;
            scroll.Pose(reveal,past*feed,future*feed);
            // Front normal is -Z. Positive yaw turns the player's scroll left,
            // toward the wizard. The other scroll turns toward the right.
            surface.localRotation=Quaternion.Euler(6*Mathf.Abs(facing),24*facing,-5*facing);
            camera.targetTexture=target;
            camera.fieldOfView=2*Mathf.Atan(2f/4.5f)*Mathf.Rad2Deg;
            camera.aspect=.6f;
            camera.Render();
            states[slot]=key;
        }
        if(burn<=0){
            GUI.DrawTexture(new Rect(cx-.6f*width,cy-width,1.2f*width,2*width),target);
            return;
        }
        // Leave the cached rolled parchment intact. Only shade the narrow
        // band occupied by its two rollers and the rising ash above them.
        if(!burning)burning=new Material(Resources.Load<Shader>("Design/BurnScroll"));
        if(!embers[slot])embers[slot]=new RenderTexture(360,240,0,RenderTextureFormat.ARGB32);
        burning.SetFloat("_Progress",burn);
        burning.SetFloat("_Seed",slot*17);
        var previous=RenderTexture.active;
        Graphics.Blit(target,embers[slot],burning);
        RenderTexture.active=previous;
        GUI.DrawTexture(new Rect(cx-.6f*width,cy-.58f*width,1.2f*width,.8f*width),embers[slot]);
    }
}

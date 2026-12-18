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
    readonly RenderTexture[] frames=new RenderTexture[2];
    readonly string[] lines=new string[Tome.Match.Goals.GetLength(1)];
    readonly string[] rewards=new string[Tome.Match.Goals.GetLength(1)];
    readonly (int quest,int step,bool abandoning,float reveal,float facing,float expand)[] states=
        new (int,int,bool,float,float,float)[2];

    public QuestScrollView(Texture2D equipment,Font title,Font body){
        var page=new GameObject("Rolled parchment",typeof(MeshFilter),typeof(MeshRenderer));
        page.layer=Layer;
        surface=page.transform;
        page.GetComponent<MeshFilter>().sharedMesh=scroll.Mesh;
        paper=new Material(Resources.Load<Shader>("Design/Scroll"));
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
                     int quest,int step,bool abandoning,float expand){
        if(Event.current.type!=EventType.Repaint)return;
        int slot=side;
        expand=Mathf.Clamp01(expand);

        var key=(quest,step,abandoning,reveal,facing,expand);
        if(!frames[slot]){
            frames[slot]=new RenderTexture(480,800,24,RenderTextureFormat.ARGB32){
                filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true
            };
        }
        var target=frames[slot];
        if(!target.IsCreated()||!states[slot].Equals(key)){
            for(int i=0;i<lines.Length;i++){
                lines[i]=quest<0?null:Tome.Match.Goals[quest,i];
                rewards[i]=string.IsNullOrEmpty(lines[i])?null:Tome.Match.Goal(quest,i).Substring(lines[i].Length).Trim();
            }
            if(abandoning&&quest>=0&&step<lines.Length){
                lines[step]="Abandon queued";
                rewards[step]="Undo";
            }
            string title=quest<0?"Journey complete":Tome.Match.Titles[quest];
            paper.mainTexture=ink.Bake(slot,title,lines,rewards,step);
            int count=lines.Length;
            while(count>0&&string.IsNullOrEmpty(lines[count-1]))count--;
            int past=count==0?0:Mathf.Clamp(step,0,count-1);
            int future=Mathf.Max(0,count-1-past);
            paper.SetFloat("_Rule",count==0?0:1);
            paper.SetVector("_Roll",new Vector4(past,future,expand,QuestInk.Pitch));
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
        GUI.DrawTexture(new Rect(cx-.6f*width,cy-width,1.2f*width,2*width),target);
    }
}

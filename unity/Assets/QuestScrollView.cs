using UnityEngine;

// One camera and one mesh serve all three poses. At rest the board reuses the
// last frame of each scroll, including the ink and the lighting on its rollers.
public sealed class QuestScrollView {
    const int Layer=27;
    readonly QuestInk ink;
    readonly QuestScrollMesh scroll=new QuestScrollMesh();
    readonly Transform surface;
    readonly Camera camera;
    readonly Material paper;
    readonly RenderTexture[] frames=new RenderTexture[3];
    readonly string[] lines=new string[Tome.Match.Goals.GetLength(1)];
    readonly string[] rewards=new string[Tome.Match.Goals.GetLength(1)];
    readonly (int quest,int step,bool abandoning,float reveal,float facing)[] states=
        new (int,int,bool,float,float)[3];

    public QuestScrollView(Texture2D equipment,Font title,Font body){
        ink=new QuestInk(equipment,title,body);
        var page=new GameObject("Rolled parchment",typeof(MeshFilter),typeof(MeshRenderer));
        page.layer=Layer;
        surface=page.transform;
        page.GetComponent<MeshFilter>().sharedMesh=scroll.Mesh;
        paper=new Material(Resources.Load<Shader>("Design/Scroll"));
        page.GetComponent<MeshRenderer>().sharedMaterial=paper;
        camera=new GameObject("Quest portrait").AddComponent<Camera>();
        camera.enabled=false;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.clear;
        camera.cullingMask=1<<Layer;
        camera.transform.position=new Vector3(0,0,-4.5f);
        camera.fieldOfView=2*Mathf.Atan(1f/4.5f)*Mathf.Rad2Deg;
    }

    public void Draw(int side,float cx,float cy,float width,float reveal,float facing,
                     int quest,int step,bool abandoning,bool detailed){
        if(Event.current.type!=EventType.Repaint)return;
        int slot=detailed?2:side;
        var key=(quest,step,abandoning,reveal,facing);
        if(!frames[slot]){
            frames[slot]=new RenderTexture(detailed?960:480,detailed?800:400,24,RenderTextureFormat.ARGB32){
                filterMode=FilterMode.Trilinear,useMipMap=true,autoGenerateMips=true
            };
        }
        var target=frames[slot];
        if(!target.IsCreated()||!states[slot].Equals(key)){
            for(int i=0;i<lines.Length;i++){
                lines[i]=quest<0?null:Tome.Match.Goals[quest,i];
                rewards[i]=string.IsNullOrEmpty(lines[i])?null:Tome.Match.Goal(quest,i).Substring(lines[i].Length).Trim();
            }
            if(abandoning&&!detailed&&quest>=0&&step<lines.Length){
                lines[step]="Abandon queued";
                rewards[step]="Undo";
            }
            string title=quest<0?"Journey complete":Tome.Match.Titles[quest];
            paper.mainTexture=ink.Bake(slot,title,lines,rewards,step,detailed);
            paper.SetFloat("_Rule",quest<0?0:detailed?2:1);
            scroll.Pose(reveal);
            // Front normal is -Z. Positive yaw turns the player's scroll left,
            // toward the wizard. The other scroll turns toward the right.
            surface.localRotation=Quaternion.Euler(6*Mathf.Abs(facing),24*facing,-5*facing);
            camera.targetTexture=target;
            camera.aspect=1.2f;
            camera.Render();
            states[slot]=key;
        }
        GUI.DrawTexture(new Rect(cx-.6f*width,cy-.5f*width,1.2f*width,width),target);
    }
}

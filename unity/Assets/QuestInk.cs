using static ParchmentInk;
using UnityEngine;

// The scroll renderer bends one sheet with both lettering and illustration
// already in its UV space. Only a change of quest or objective requires a bake.
public sealed class QuestInk {
    const int Width=1024, Height=768;
    static readonly Color32 Walnut=new Color32(43,20,11,255);
    static readonly Color32 Rust=new Color32(110,28,10,255);
    static readonly Color32 Faded=new Color32(127,86,47,255);
    readonly Font title,body;
    readonly Texture2D equipment;
    readonly Sheet[] sheets={new Sheet(),new Sheet(),new Sheet()};

    sealed class Sheet {
        public RenderTexture image;
        public string heading;
        public int step;
        public bool detailed;
        public readonly string[] lines=new string[Tome.Match.Goals.GetLength(1)],rewards=new string[Tome.Match.Goals.GetLength(1)];
    }

    public QuestInk(Texture2D equipment,Font title,Font body){
        this.equipment=equipment;
        this.title=title;
        this.body=body;
    }

    static string Read(string[] values,int i)=>
        values!=null&&i>=0&&i<values.Length?values[i]:null;

    public RenderTexture Bake(int slot,string heading,string[] lines,string[] rewards,int step,bool detailed){
        var sheet=sheets[slot];
        if(!sheet.image){
            sheet.image=new RenderTexture(Width,Height,0,RenderTextureFormat.ARGB32){
                name="Quest scroll "+slot,filterMode=FilterMode.Trilinear,
                wrapMode=TextureWrapMode.Clamp,useMipMap=true,autoGenerateMips=false
            };
        }
        bool changed=!sheet.image.IsCreated()||sheet.heading!=heading||
                     sheet.step!=step||sheet.detailed!=detailed;
        for(int i=0;i<sheet.lines.Length;i++){
            changed |= sheet.lines[i]!=Read(lines,i)||sheet.rewards[i]!=Read(rewards,i);
            sheet.lines[i]=Read(lines,i);
            sheet.rewards[i]=Read(rewards,i);
        }
        if(!changed)return sheet.image;
        sheet.heading=heading;
        sheet.step=step;
        sheet.detailed=detailed;

        var previous=RenderTexture.active;
        GL.PushMatrix();
        try{
            // Original atlas bounds in source pixels, including both finials.
            Graphics.Blit(equipment,sheet.image,new Vector2(649f/1536,501f/1024),
                new Vector2(10f/1536,12f/1024));
            RenderTexture.active=sheet.image;
            GL.LoadPixelMatrix(0,Width,0,Height);
            int count=sheet.lines.Length;
            while(count>0&&string.IsNullOrEmpty(sheet.lines[count-1]))count--;
            if(count==0){
                Print(title,heading??"Journey complete",512,384,704,78,Walnut);
            }else if(detailed){
                Print(title,heading,512,569,686,71,Rust);
                float spacing=345f/count;
                for(int i=0;i<count;i++){
                    Color32 colour=i==step?Rust:i<step?Faded:Walnut;
                    float y=515-spacing*(i+.5f);
                    // Tuck the last entry to the left of the wax seal.
                    bool seal=y<280;
                    Objective(sheet,i,seal?430:512,y,seal?528:677,Mathf.Min(55,spacing*.46f),colour);
                }
            }else{
                int i=Mathf.Clamp(step,0,count-1);
                Print(title,heading,512,478,711,72,Rust);
                Objective(sheet,i,512,382,724,70,Walnut);
                Print(body,(i+1)+"/"+count,512,284,166,56,Rust);
            }
        }finally{
            GL.PopMatrix();
            RenderTexture.active=previous;
        }
        sheet.image.GenerateMips();
        return sheet.image;
    }

    void Objective(Sheet sheet,int i,float cx,float cy,float width,float height,Color32 ink){
        string goal=sheet.lines[i],reward=sheet.rewards[i];
        string entry=goal+"  "+reward;
        if(entry.Length<=width/(sheet.detailed?26f:35f)){
            Print(body,entry,cx,cy,width,height,ink);
            return;
        }
        // Break a long objective between words, keeping the reward intact.
        int split=goal.Length;
        for(int j=0;j<goal.Length;j++)
            if(goal[j]==' '&&Mathf.Abs(2*j-entry.Length)<Mathf.Abs(2*split-entry.Length))split=j;
        var pair=new[]{entry.Substring(0,split),entry.Substring(split).TrimStart()};
        float pitch=height*.80f;
        PrintLines(body,pair,cx,cy+pitch*.5f,width,pitch*.83f,pitch,ink);
    }
}

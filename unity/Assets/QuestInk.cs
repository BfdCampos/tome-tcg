using static ParchmentInk;
using UnityEngine;

// The scroll renderer bends one sheet with both lettering and illustration
// already in its UV space. Only a change of quest or objective requires a bake.
public sealed class QuestInk {
    public const int Pitch=256;
    const int Width=1024;
    readonly Material paper;
    static readonly Color32 Walnut=new Color32(43,20,11,255);
    static readonly Color32 Rust=new Color32(110,28,10,255);
    static readonly Color32 Plum=new Color32(91,25,112,255);
    static readonly Color32 Faded=new Color32(127,86,47,255);
    readonly Font title,body;
    readonly Texture2D equipment;
    readonly Sheet[] sheets={new Sheet(),new Sheet(),new Sheet(),new Sheet(),new Sheet()};

    sealed class Sheet {
        public RenderTexture image;
        public string heading;
        public int step;
        public bool titleOnly;
        public readonly string[] lines=new string[Tome.QuestBook.MaxSteps],rewards=new string[Tome.QuestBook.MaxSteps];
    }

    public QuestInk(Texture2D equipment,Font title,Font body,Material paper){
        this.paper=paper;
        this.equipment=equipment;
        this.title=title;
        this.body=body;
    }

    static string Read(string[] values,int i)=>
        values!=null&&i>=0&&i<values.Length?values[i]:null;

    public RenderTexture Bake(int slot,string heading,string[] lines,string[] rewards,int step,bool titleOnly=false){
        var sheet=sheets[slot];
        int count=lines.Length;
        while(count>0&&string.IsNullOrEmpty(lines[count-1]))count--;
        int extra=Pitch*Mathf.Max(0,count-1);
        int height=768+extra;
        if(sheet.image&&sheet.image.height!=height){
            Object.Destroy(sheet.image);
            sheet.image=null;
        }
        if(!sheet.image){
            sheet.image=new RenderTexture(Width,height,0,RenderTextureFormat.ARGB32){
                name="Quest scroll "+slot,filterMode=FilterMode.Trilinear,
                wrapMode=TextureWrapMode.Clamp,useMipMap=true,autoGenerateMips=false
            };
        }
        bool changed=!sheet.image.IsCreated()||sheet.heading!=heading||
                     sheet.step!=step||sheet.titleOnly!=titleOnly;
        for(int i=0;i<sheet.lines.Length;i++){
            changed |= sheet.lines[i]!=Read(lines,i)||sheet.rewards[i]!=Read(rewards,i);
            sheet.lines[i]=Read(lines,i);
            sheet.rewards[i]=Read(rewards,i);
        }
        if(!changed)return sheet.image;
        sheet.heading=heading;
        sheet.step=step;
        sheet.titleOnly=titleOnly;

        var previous=RenderTexture.active;
        GL.PushMatrix();
        try{
            paper.SetFloat("_BakeHeight",height);
            Graphics.Blit(equipment,sheet.image,paper,0);
            paper.SetFloat("_BakeHeight",0);
            RenderTexture.active=sheet.image;
            GL.LoadPixelMatrix(0,Width,0,height);
            if(titleOnly){
                Print(title,heading,512,384+extra,708,102,Rust);
            }else if(count==0){
                Print(title,heading??"Journey complete",512,384,704,78,slot==1?Plum:Walnut);
            }else{
                int active=Mathf.Clamp(step,0,count-1);
                int anchor=extra-active*Pitch;
                Print(title,heading,512,478+anchor,711,72,slot==1?Plum:Rust);
                for(int i=0;i<count;i++){
                    // History and upcoming rows stay behind the two rollers
                    // until the parchment is pulled beyond its preview pose.
                    int y=382+extra-i*Pitch+(i<active?76:i>active?-76:0);
                    Objective(sheet,i,512,y,724,70,i<active?Faded:Walnut);
                }
                Print(body,(active+1)+"/"+count,512,284+anchor,166,56,Rust);
            }
        }finally{
            GL.PopMatrix();
            RenderTexture.active=previous;
        }
        sheet.image.GenerateMips();
        return sheet.image;
    }

    public static bool Wraps(string goal,string reward)=>(goal?.Length??0)+2+(reward?.Length??0)>21;

    void Objective(Sheet sheet,int i,float cx,float cy,float width,float height,Color32 ink){
        string goal=sheet.lines[i],reward=sheet.rewards[i];
        string entry=goal+"  "+reward;
        // A blue cast fits one line. Keeping the first two objectives on
        // one baseline also keeps the completed stroke through their ink.
        if(!Wraps(goal,reward)){
            Print(body,entry,cx,cy,width,height,ink);
            return;
        }
        // Break a long objective between words, keeping the reward intact.
        int split=goal.Length;
        for(int j=0;j<goal.Length;j++)
            if(goal[j]==' '&&Mathf.Abs(2*j-entry.Length)<Mathf.Abs(2*split-entry.Length))split=j;
        // Fit each row by its actual ink rather than reserving space for
        // absent ascenders and descenders on this very small sheet.
        float offset=height*.39f;
        Print(body,entry.Substring(0,split),cx,cy+offset,width,height*.68f,ink);
        Print(body,entry.Substring(split).TrimStart(),cx,cy-offset,width,height*.68f,ink);
    }
}

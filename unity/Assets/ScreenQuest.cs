using System;

namespace Tome {
public abstract partial class GameScreen {
    sealed class Parchment {
        public float cx,cy,width,height,roll,angle,pitch;
        public float sampled;
        public bool hovering;
    }
    readonly Parchment playerScroll=new Parchment(), rivalScroll=new Parchment();
    Mage reading;
    bool confirmAbandon;
    const float QuestOpenTime=.36f;

    static float RollEase(float f){
        f=Unit(f);
        return f*f*(3-2*f);
    }
    static string RewardText(int q,int step){
        return Match.Goal(q,step).Substring(Match.Goals[q,step].Length).Trim();
    }
    void Scroll(Mage p,int x,int y,int w,int h){
        bool mine=p==me;
        Parchment roll=mine?playerScroll:rivalScroll;
        if(page=="quests"&&p==reading)return;

        // Keep the hit region anchored while the two rollers spread apart.
        float cx=x+w*.5f,cy=y+h*.5f;
        bool focus=page=="field"&&Math.Abs(mouseX-cx)<w*.5f&&Math.Abs(mouseY-cy)<h*.5f;
        float elapsed=Math.Max(0,time-roll.sampled);
        roll.sampled=time;
        if(elapsed>.6f)roll.roll=0;
        else roll.roll=Unit(roll.roll+(roll.hovering?elapsed/.18f:-elapsed/.15f));
        roll.hovering=focus;
        float t=RollEase(roll.roll),sign=mine?-1:1;
        roll.cx=cx;
        roll.cy=cy-4*t;
        roll.width=w+10*t;
        roll.height=h*(.87f+.38f*t);
        roll.angle=sign*(6-3*t);
        roll.pitch=sign*(.85f-.35f*t);
        DrawParchment(p,roll,0);
        if(page=="field"){
            Tap(x,y,w,h,()=>{
                reading=p;
                confirmAbandon=false;
                Go("quests");
            });
        }
    }
    void DrawParchment(Mage p,Parchment roll,float progress){
        float rise=RollEase(progress/.83f), unfurl=RollEase((progress-.11f)/.89f);
        float cx=roll.cx+(200-roll.cx)*rise;
        float cy=roll.cy+(350-roll.cy)*rise;
        float w=roll.width+(362-roll.width)*rise;
        float h=roll.height+(390-roll.height)*unfurl;
        float angle=roll.angle*(1-rise);
        Rotate(angle,cx,cy);
        Picture("shadow",cx-w*.58f,cy-h*.40f,w*1.16f,h*1.05f);
        ScrollPaper(cx,cy,w,h,roll.pitch*(1-rise));
        int q=p.Quest;
        if(q<0){
            T(cx-w*.35f,cy-h*.12f,w*.7f,h*.24f,"Journey complete",progress>0?22:12,"653217",true);
        }else if(progress<.57f){
            string task=p==me&&play.abandon?"Abandon queued":Match.Goals[q,p.step];
            string reward=p==me&&play.abandon?"Undo":RewardText(q,p.step);
            float top=cy-h*.24f;
            int size=(int)(13+rise*6);
            if(task.Length>16){
                int cut=task.LastIndexOf(' ',task.Length/2+3);
                T(cx-w*.37f,top,w*.74f,h*.17f,task.Substring(0,cut),size,"492314");
                T(cx-w*.37f,top+h*.16f,w*.74f,h*.17f,task.Substring(cut+1),size,"492314");
            }else T(cx-w*.37f,top,w*.74f,h*.30f,task,size,"492314");
            T(cx-w*.30f,cy+h*.065f,w*.56f,h*.19f,reward,size+1,"862C15",true);
        }else{
            float top=cy-h*.5f;
            T(cx-w*.37f,top+h*.176f,w*.74f,h*.10f,Match.Titles[q],23,"612717",true);
            Box(cx-w*.24f,top+h*.282f,w*.48f,1,"895E3319",0);
            for(int i=0;i<3;i++){
                float row=top+h*(.30f+i*.154f);
                string ink=i==p.step?"812913":i<p.step?"90663B":"523019";
                string task=Match.Goals[q,i];
                T(cx-w*.34f,row,w*.68f,h*.074f,task,17,ink,i==p.step);
                if(i<p.step)Box(cx-w*.21f,row+h*.04f,w*.42f,1,"AE70431C",0);
                T(cx-w*.22f,row+h*.069f,w*.44f,h*.064f,RewardText(q,i),15,ink,true);
            }
        }
        Rotate(-angle,cx,cy);
    }
    void Quests(){
        DrawBoard();
        action=null;
        float t=Unit((time-started)/QuestOpenTime);
        Box(0,-Inset,400,CanvasHeight,((int)(145*RollEase(t))).ToString("X2")+"100919",0);
        DrawParchment(reading,reading==me?playerScroll:rivalScroll,t);
        Tap(0,-Inset,400,CanvasHeight,()=>Go("field"));
        Tap(19,155,362,390,null);
        if(t<1||reading!=me||me.Quest<0)return;
        if(play.abandon){
            Button(115,574,170,48,"Keep quest",()=>{play.abandon=false;Go("field");});
        }else if(!confirmAbandon){
            Button(115,574,170,48,"Abandon quest",()=>confirmAbandon=true);
        }else{
            T(27,549,346,39,"Use this turn’s prepare to abandon?",16,Paper);
            Button(71,599,122,52,"Keep",()=>confirmAbandon=false);
            Button(204,599,122,52,"Abandon",()=>{
                // Prepared-in-hand casts cannot survive cancelling the prepare.
                // An older spell or a power cast is still a legal choice.
                if(play.prepare!=null&&play.cast==play.prepare)play=new Move();
                play.prepare=null;
                play.abandon=true;
                Go("field");
            },true);
        }
    }
}
}

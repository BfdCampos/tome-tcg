using System;

namespace Tome {
public abstract partial class GameScreen {
    sealed class Parchment {
        public float cx,cy,width,roll,extension,lift;
        public float sampled;
        public bool hovering;
    }
    readonly Parchment playerScroll=new Parchment(), rivalScroll=new Parchment();
    Mage reading;
    bool confirmAbandon;
    const float QuestOpenTime=.68f;

    static float RollEase(float f){
        f=Unit(f);
        return f*f*(3-2*f);
    }
    void Scroll(Mage p,int x,int y,int w,int h){
        bool mine=p==me;
        Parchment roll=mine?playerScroll:rivalScroll;
        if(page=="quests"&&p==reading)return;

        // Keep the hit region anchored while the two rollers spread apart.
        float cx=x+w*.5f,cy=y+h*.5f;
        bool focus=page=="field"&&dragged==null&&Math.Abs(mouseX-cx)<w*.5f
                   &&Math.Abs(mouseY-cy)<Math.Max(h*.5f,w*(.27f+.11f*roll.roll));
        float elapsed=Math.Max(0,time-roll.sampled);
        roll.sampled=time;
        roll.extension=Unit(roll.extension-elapsed/.20f);
        roll.lift=Unit(roll.lift-elapsed/.33f);
        roll.roll=Unit(roll.roll+(roll.hovering?elapsed/.31f:-elapsed/.24f));
        roll.hovering=focus;
        roll.cx=cx;
        roll.cy=cy;
        roll.width=w;
        if(!RewardScroll(p,roll))DrawParchment(p,roll,0);
        if(page=="field"){
            float half=Math.Max(h*.5f,w*(.27f+.11f*roll.roll));
            Tap(x,cy-half,w,half*2,()=>{
                reading=p;
                confirmAbandon=false;
                Go("quests");
            });
        }
    }
    void DrawParchment(Mage p,Parchment roll,float progress){
        if(progress>0){
            roll.lift=Unit(progress/.38f);
            roll.roll=Math.Max(roll.roll,Unit(progress/.38f));
            roll.extension=Math.Max(roll.extension,Unit((progress-.38f)/.62f));
            roll.sampled=time;
        }
        float open=RollEase(Math.Max(roll.roll,progress));
        // Face the reader first. The rollers then expose more of the same inked sheet.
        float turn=RollEase(Math.Min(1,Math.Max(roll.roll,progress)*1.45f));
        float facing=(p==me?1:-1)*(1-turn);
        float lift=RollEase(roll.lift),extension=RollEase(roll.extension);
        int count=p.Quest<0?0:QuestBook.Get(p.Quest).tasks.Count;
        int previous=count==0?0:Math.Min(count-1,p.step),remaining=Math.Max(0,count-1-previous);
        float width=roll.width+(300-roll.width)*lift;
        // Centre the whole exposed sheet as the separate rollers feed out.
        float pitch=width*.25333f;
        float cx=roll.cx+(200-roll.cx)*lift;
        float cy=(roll.cy-4*turn)*(1-lift)+340*lift+(previous-remaining)*pitch*.5f*lift;
        float height=width*(.48f+.28f*open);
        float foot=cy+height*.14f+remaining*pitch*extension;
        Picture("shadow",cx-width*.48f,foot,width*.96f,height*.51f);
        ScrollPaper(p==me?0:1,cx,cy,width,open,facing,p.Quest,p.step,
                    p==me&&play.abandon,extension);
    }
    void Quests(){
        DrawBoard();
        action=null;
        float t=Unit((time-started)/QuestOpenTime);
        BookFocus(RollEase(t/.38f));
        DrawParchment(reading,reading==me?playerScroll:rivalScroll,t);
        Tap(0,-Inset,400,CanvasHeight,()=>Go("field"));
        if(t<1||reading!=me||me.Quest<0)return;
        if(play.abandon){
            Button(115,574,170,48,"Keep quest",()=>{play.abandon=false;Go("field");});
        }else if(!confirmAbandon){
            Button(115,574,170,48,"Abandon quest",()=>confirmAbandon=true);
        }else{
            T(27,549,346,39,"Use this turn’s prepare to abandon?",16,Ink);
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

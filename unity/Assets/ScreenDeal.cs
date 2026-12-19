using System;

namespace Tome {
public abstract partial class GameScreen {
    const float DrawSeconds=.40f, OfferAt=1.76f, ReadyAt=2.10f;
    readonly Spell[] offered=new Spell[3];
    Match dealing;
    float dealAt,drawSpacing,chosenAt;
    int lastFlutter;
    protected virtual void DealSound(int index){}
    void StartDeal(float delay,float spacing){
        dealing=game;
        dealAt=time+delay;
        drawSpacing=spacing;
        chosenAt=OpeningBoard||game.history.Count!=0?float.NegativeInfinity:time;
        lastFlutter=-1;
        if(OpeningBoard)me.hand.CopyTo(offered);
    }
    float DrawAge(int i)=>time-dealAt-i*drawSpacing;
    int DrawIndex(Mage owner,Spell s){
        if(game!=dealing)return -1;
        for(int i=owner.draws.Count-1;i>=0;i--)
            if(owner.draws[i].page==s)return i;
        return -1;
    }
    float DrawProgress(Mage owner,Spell s){
        int i=DrawIndex(owner,s);
        return i<0?1:Unit(DrawAge(i)/DrawSeconds);
    }
    bool IsArriving(Spell s)=>DrawProgress(me,s)<1||
        (dealing==game&&time-chosenAt<.29f&&Array.IndexOf(offered,s)>=0);

    // Model changes are atomic. Replay actual draw events so that a redraw,
    // a spell that filters the deck, and the end-of-turn draw keep their order.
    float DealCount(Mage owner,ref int count){
        if(game!=dealing||owner.draws.Count==0||(!OpeningBoard&&page!="field"))return 0;
        int last=owner.draws.Count-1;
        float age=DrawAge(last);
        if(age>=1.05f||time<dealAt-.32f)return 0;
        if(age<0){
            int i=0;
            while(i<last&&DrawAge(i)>=0)i++;
            count=i==0?owner.draws[0].before:owner.draws[i-1].before-1;
        }
        return Unit((time-dealAt+.32f)/.12f)*Unit((1.05f-age)/.38f);
    }
    void Flutter(int index){
        if(index<=lastFlutter)return;
        lastFlutter=index;
        if(DrawAge(index)<.16f)DealSound(index);
    }
    void DealPage(Spell s,int index,float progress,float destX,float destY,float destAngle){
        if(progress<=0)return;
        Flutter(index);
        float t=EaseBook(progress),bow=Wave(progress*3.141593f);
        float cx=359+(destX-359)*t-35*bow,cy=479+(destY-479)*t-49*bow;
        float angle=-16*bow+destAngle*t;
        float height=54+80*t+21*bow;
        float flip=EaseBook((progress-.10f)/.55f);
        float width=(38+60*t+15*bow)*Math.Max(.022f,Math.Abs((float)Math.Cos(flip*Math.PI)));
        Rotate(angle,cx,cy);
        Picture("shadow",cx-width*.68f,cy+height*.08f+11*bow,width*1.36f,height*.55f);
        if(flip<.5f)SpellPage(null,index%3,0,cx-width/2,cy-height/2,width,height);
        else Face(s,cx,cy,width,height);
        Rotate(-angle,cx,cy);
    }
    void Face(Spell s,float cx,float cy,float w,float h){
        var d=s.card;
        int effect=d.Skill(d.FirstColour);
        PrintedPage(d,effect,faceRules[effect],cx-w/2,cy-h/2,w,h);
    }
    void DrawDeckFlights(){
        if(dealing!=game)return;
        if(time-chosenAt<.29f){
            float t=EaseBook((time-chosenAt)/.29f);
            for(int i=0;i<offered.Length;i++){
                var s=offered[i];
                int slot=me.hand.IndexOf(s);
                bool discard=swap.Contains(s);
                if(!discard&&(slot<0||s==dragged||s==returning||s==play.prepare))continue;
                float x=75+125*i,y=581-dealLift[i];
                x+=((discard?359:Centre(slot))-x)*t;
                y+=((discard?479:RestY(slot))-y)*t;
                float angle=discard?-15*Wave(t*3.14159f):Arc(slot)*10*t;
                Rotate(angle,x,y);
                if(discard)AwardOpacity(1-t*t);
                Face(s,x,y,122-(discard?84:24)*t,163-(discard?109:29)*t);
                if(discard)AwardOpacity(1);
                Rotate(-angle,x,y);
            }
        }
        for(int i=0;i<me.draws.Count;i++){
            float age=DrawAge(i);
            if(age<0||age>=DrawSeconds)continue;
            var s=me.draws[i].page;
            int slot=me.hand.IndexOf(s);
            if(slot<0||DrawIndex(me,s)!=i||s==play.prepare||s==dragged||s==returning)continue;
            DealPage(s,i,age/DrawSeconds,Centre(slot),RestY(slot),Arc(slot)*10);
        }
    }
}
}

using System;

namespace Tome {
public abstract partial class GameScreen {
    Match offeredMatch;
    float scrollTurn,scrollFrom,scrollAt,scrollDuration,scrollStartX,scrollStartY,scrollStartTurn;
    bool holdingScroll;

    // Keep a continuous phase across wraparound. The rear scroll passes
    // behind the others while the selected one comes forward and unrolls.
    static float OfferDistance(float value)=>value-3*(float)Math.Floor((value+1.5f)/3);
    void SettleScroll(int direction){
        quest=(quest+direction+3)%3;
        scrollFrom=scrollTurn=OfferDistance(scrollTurn-direction);
        scrollAt=time;
        scrollDuration=.16f+.24f*Math.Abs(scrollFrom);
        holdingScroll=false;
    }
    bool ScrollGrab(float x,float y){
        if(page!="open"||time-started<ReadyAt||y<62||y>421||x<0||x>400)return false;
        scrollStartX=x;
        scrollStartY=y;
        scrollStartTurn=scrollTurn;
        holdingScroll=true;
        return true;
    }
    bool ScrollDrag(float x,float y){
        if(!holdingScroll)return false;
        float dx=scrollStartX-x;
        if(Math.Abs(dx)>Math.Abs(y-scrollStartY))
            scrollTurn=Math.Max(-1,Math.Min(1,scrollStartTurn+dx/175));
        return true;
    }
    bool ScrollDrop(float x,float y){
        if(!ScrollDrag(x,y))return false;
        float dx=scrollStartX-x,dy=scrollStartY-y;
        int direction=Math.Abs(dx)>=43&&Math.Abs(dx)>Math.Abs(dy)?Math.Sign(dx):0;
        SettleScroll(direction);
        if(direction!=0)Sound(0);
        return dx*dx+dy*dy>=81;
    }
    void CancelScrollDrag(){
        if(holdingScroll)SettleScroll(0);
    }

    void PickScroll(float progress){
        if(offeredMatch!=game){
            offeredMatch=game;
            holdingScroll=false;
            scrollTurn=scrollDuration=0;
        }
        if(!holdingScroll&&scrollDuration>0)
            scrollTurn=scrollFrom*(1-EaseBook((time-scrollAt)/scrollDuration));
        int nearest=(int)Math.Round(scrollTurn);
        int lead=(quest+nearest+3)%3;
        int first=scrollTurn>=nearest?-1:1;
        Offer((lead+first+3)%3,progress);
        Offer((lead-first+3)%3,progress);
        Offer(lead,progress);
        Tap(3,62,163,79,()=>SettleScroll(-1));
        Tap(234,62,163,79,()=>SettleScroll(1));
    }

    void Offer(int index,float progress){
        float d=OfferDistance(index-quest-scrollTurn);
        float distance=Math.Abs(d);
        float focus=EaseBook(1-distance);
        float behind=EaseBook((distance-1)*2);
        // Bow the two moving scrolls outwards so their finials can pass
        // each other when both are halfway between the two rows.
        float inward=1-distance;
        float side=Math.Sign(d)*(distance>1?1-behind:1-inward*inward*inward);
        float cx=200+117*side;
        float cy=93+184*focus-6*behind;
        float w=151+67*focus-24*behind;
        bool over=distance>=.95f&&distance<1.05f&&Math.Abs(mouseX-cx)<81&&Math.Abs(mouseY-cy)<40;
        if(over){
            w+=pointerDown?-3:6;
            cy+=pointerDown?2:-3;
        }
        cy-=(12+24*focus)*(1-progress);
        w*=.88f+.12f*progress;
        // Change the printed face only as the two rollers meet.
        float unwind=EaseBook((focus-.32f)/.68f);
        float reveal=-1+progress*(.55f*(1-EaseBook(focus/.32f))+2*unwind);
        float extension=progress*unwind;
        int id=me.quests[index];
        float tail=.126665f*w*(QuestBook.Get(id).tasks.Count-1)*extension*Unit(1+reveal);
        float radius=w*(.136f+.1515f*Unit(1+reveal)+.0925f*Math.Max(0,reveal))+tail;
        Picture("shadow",cx-w*.59f,cy+radius-w*.14f,1.18f*w,.38f*w);
        if(over||focus>.6f)Picture("glow",cx-w*.73f,cy-radius*1.38f,w*1.46f,radius*2.76f);
        ScrollPaper(2+index,cx,cy-tail,w,reveal,.42f*side,id,0,false,extension);
    }
}
}

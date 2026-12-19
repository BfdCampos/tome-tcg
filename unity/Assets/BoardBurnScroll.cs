using UnityEngine;

public sealed partial class TomeApp {
    partial class Board {
        protected override void BurnScroll(int slot,float cx,float cy,float width,int quest,int step,float progress){
            if(Event.current.type!=EventType.Repaint)return;
            if(scrolls==null)scrolls=new QuestScrollView(images["equipment"],headings,body);
            scrolls.Draw(slot,cx,cy,width,-1,0,quest,step,false,0,0,progress);
        }
    }
}

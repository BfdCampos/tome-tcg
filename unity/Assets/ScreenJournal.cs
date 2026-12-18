using System;

namespace Tome {
public abstract partial class GameScreen {
    string journalReturn;
    int journalIndex=-1, eventOffset;
    const int EntriesPerPage=3;
    void OpenJournal(){
        journalReturn=page;
        journalIndex=-1;
        Go("journal");
    }
    void Journal(){
        Button(14,21,85,49,"Back",()=>{
            if(journalIndex>=0)journalIndex=-1;
            else Go(journalReturn);
        });
        T(100,15,200,56,"Battle log",29,RecapInk,true);
        var history=game.history;
        if(history.Count==0){
            Picture("journal",24,291,352,157);
            TiltedTome(0,178,341,45,48,.34f);
            TiltedTome(2,219,341,45,48,.34f);
            T(45,371,310,38,"No clashes yet",21,GuideInk,true);
            T(45,404,310,23,"Your first cast starts the record.",15,GuideInk);
            return;
        }
        if(journalIndex>=0){
            JournalDetail(history[journalIndex]);
            return;
        }
        T(34,78,152,32,"You",21,PlayerInk,true);
        T(214,78,152,32,"Pip",21,PipInk,true);
        for(int row=0;row<EntriesPerPage;row++){
            int index=history.Count-1-offset-row;
            if(index<0)break;
            int y=115+row*190;
            bool hot=Math.Abs(mouseX-200)<178&&mouseY>=y&&mouseY<y+161;
            int top=y+(int)(14*(1-EaseBook((time-started-row*.045f)/.24f)))-(hot?(pointerDown?0:4):0);
            if(hot)Picture("glow",23,top-16,354,201);
            Picture("journal",19,top,362,164);
            var entry=history[index];
            T(120,top+10,160,31,"Turn "+entry.turn,19,GuideInk,true);
            JournalCast(entry.player,110,top+42,true);
            JournalCast(entry.bot,290,top+42,false);
            string outcome=entry.result>0?"Won":entry.result<0?"Lost":"Tie";
            Picture(entry.result>0?"gold":"dark",155,top+53,90,39);
            T(169,top+53,62,39,outcome,15,entry.result>0?Ink:Paper,true);
            // An incised chevron hints that each entry opens.
            for(int sign=-1;sign<=1;sign+=2){
                Rotate(sign*38,200,top+122);
                Box(200+(sign>0?-9:0),top+121,9,2,"976137",1);
                Rotate(-sign*38,200,top+122);
            }
            Tap(19,y-5,362,169,()=>{journalIndex=index;eventOffset=0;});
        }
        int total=(history.Count+EntriesPerPage-1)/EntriesPerPage;
        if(total<=1)return;
        if(offset>0)Button(29,732,132,49,"Newer",()=>offset-=EntriesPerPage);
        T(152,732,96,49,(offset/EntriesPerPage+1)+" / "+total,16,RecapInk,true);
        if(offset+EntriesPerPage<history.Count)
            Button(239,732,132,49,"Older",()=>offset+=EntriesPerPage);
    }
    void JournalCast(SideRecord side,int x,int y,bool mine){
        if(side.cast==null){
            rivalBook=!mine;
            TiltedTome(side.colour,x,y+22,45,47,.23f);
            rivalBook=false;
        }else{
            Box(x-25,y-3,50,50,"663C23",9);
            Box(x-24,y-2,48,48,"EDBC63",8);
            Picture(side.cast.art,x-22,y,44,44);
            TiltedTome(side.colour,x+24,y+35,22,23,.1f);
        }
        T(x-65,y+48,130,25,side.cast?.name??"Power",16,GuideInk,true);
        int stats=(side.blocked>0?1:0)+(side.healed>0?1:0);
        int px=x-23-22*stats;
        void Mark(string icon,string value){
            Picture(icon,px,y+74,20,20);
            T(px+19,y+73,29,23,value,14,GuideInk,true);
            px+=46;
        }
        Mark(mine?"heart0":"heart1",side.lost==0?"0":"-"+side.lost);
        if(side.blocked>0)Mark("shield0",side.blocked.ToString());
        if(side.healed>0)Mark(mine?"heart0":"heart1","+"+side.healed);
    }
    void JournalDetail(ClashRecord entry){
        T(105,67,190,38,"Turn "+entry.turn,21,RecapInk,true);
        void Side(SideRecord side,int x,bool mine){
            T(x-76,111,152,32,mine?"You":"Pip",20,mine?PlayerInk:PipInk,true);
            if(side.cast!=null)Tile(side.cast,x-68,151,136,181,false,side.colour);
            else{
                rivalBook=!mine;
                TiltedTome(side.colour,x,219,110,126,.22f);
                rivalBook=false;
                T(x-60,286,120,31,"Power",19,RecapInk,true);
            }
            void Stat(string icon,int y,int before,int after){
                Picture(icon,x-57,y,26,26);
                T(x-23,y-1,32,29,before.ToString(),18,RecapInk,true);
                Box(x+13,y+12,14,2,GuideInk,1);
                for(int sign=-1;sign<=1;sign+=2){
                    Rotate(sign*35,x+27,y+13);
                    Box(x+19,y+12,9,2,GuideInk,1);
                    Rotate(-sign*35,x+27,y+13);
                }
                T(x+32,y-1,32,29,after.ToString(),18,RecapInk,true);
            }
            Stat(mine?"heart0":"heart1",353,side.hpBefore,side.hpAfter);
            Stat("bolt0",389,side.powerBefore,side.powerAfter);
            Stat("shield0",425,side.shieldBefore,side.shieldAfter);
            if(side.learned!=null){
                TiltedTome(side.into,x-58,499,35,37,.21f);
                T(x-37,475,112,20,"Learned",13,GuideInk);
                T(x-37,494,112,24,side.learned.name,16,GuideInk,true);
            }
        }
        Side(entry.player,108,true);
        Side(entry.bot,292,false);
        Picture("journal",19,552,362,164);
        string outcome=entry.result>0?"Clash won":entry.result<0?"Clash lost":"Tie";
        T(52,564,296,32,outcome,20,GuideInk,true);
        int shown=Math.Min(4,entry.events.Length-eventOffset);
        for(int j=0;j<shown;j++)
            T(42,597+(4-shown)*12+j*24,316,24,entry.events[eventOffset+j],15,GuideInk);
        if(eventOffset>0)Button(29,732,132,49,"Previous",()=>eventOffset-=4);
        if(eventOffset+shown<entry.events.Length)
            Button(239,732,132,49,"More",()=>eventOffset+=4);
    }
}
}

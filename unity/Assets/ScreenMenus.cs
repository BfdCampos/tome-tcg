using System;

namespace Tome {
public abstract partial class GameScreen {
    const string GuideInk = "61341C";

    protected bool TitlePose=>page=="home";
    void Home(){
        Picture("logo",21,11+1.5f*Wave(1.7f*time),358,143);
        Picture("shadow",63,425,290,79);
        // The battle camera is offset toward the weapon. Centre the wizard's feet.
        Wizard(true,49,156,360,318,0,0,0,-1,out float hx,out float hy);
        for(int i=0;i<6;i++){
            float t=(time*.39f+i*.317f)%1;
            float x=hx+t*(27*Wave(3*t+i*4));
            float y=hy-t*(38+7*(i%4));
            float r=(4+i%3)*Wave(t*3.14159f);
            if(r<1)continue;
            Picture("glow",x-r,y-r,2*r,2*r);
            Box(x-r*.17f,y-r*.17f,r*.34f,r*.34f,"FFFCDB",1);
        }
        Button(56,518,288,80,"Begin duel",Start,true,27);
        Button(21,612,174,55,"My deck",()=>OpenList(false),false,18);
        Button(205,612,174,55,"Card admin",()=>OpenList(true),false,18);
        Button(112,687,176,51,"How to play",()=>{back="home";Go("help");},false,16);
    }

    readonly float[] dealLift=new float[3];
    float lastDealFrame;
    void Opening(){
        float age=time-started;
        float focus=EaseBook((age-OfferAt)/(ReadyAt-OfferAt));
        BattleScene(false);
        Pile(18,12,pip);
        Row(pip);
        RivalHand();
        Row(me);
        Pile(336,431+PlayerDrop,me);
        if(focus>0){
            BookFocus(focus);
            Box(0,-Inset,400,CanvasHeight,OpeningWash[(int)(focus*8)],0);
            PickScroll(focus);
            AwardOpacity(focus);
            T(61,4,278,48,"Choose a quest",24,Ink,true);
            T(0,438,400,43,"Tap pages to redraw",17,Ink);
            AwardOpacity(1);
        }
        float blend=lastDealFrame<started?1:1-(float)Math.Exp(-18*(time-lastDealFrame));
        lastDealFrame=time;
        for(int i=0;i<3;i++){
            var s=me.hand[i];
            if(focus<1){
                float arc=(i-1)*.72f;
                float cx=200+(i-1)*(90+35*focus);
                float cy=714+14*arc*arc;
                if(focus==0)DealPage(s,i,DrawProgress(me,s),cx,cy,arc*10);
                else{
                    cy+=(581.5f-cy)*focus;
                    float angle=arc*10*(1-focus);
                    Rotate(angle,cx,cy);
                    Face(s,cx,cy,98+24*focus,134+29*focus);
                    Rotate(-angle,cx,cy);
                }
                continue;
            }
            int x=14+i*125;
            bool redraw=swap.Contains(s);
            bool over=mouseX>=x&&mouseX<x+124&&mouseY>=474&&mouseY<687;
            float lift=(redraw?12:0)+(over?(pointerDown?-3:6):0);
            dealLift[i]+=(lift-dealLift[i])*blend;
            int y=500-(int)Math.Round(dealLift[i]);
            Tile(s.card,x,y,122,163,redraw);
            if(redraw){
                // A small wax check hangs below the torn edge, clear of the printed effect.
                float cx=x+61,cy=y+163;
                Picture("shadow",cx-27,cy-13,54,38);
                Box(cx-17,cy-15,34,34,"5D2124",17);
                Box(cx-17,cy-17,34,34,"B33729",17);
                Box(cx-14,cy-14,28,28,Gold,14);
                Box(cx-12.5f,cy-12.5f,25,25,"862329",13);
                Rotate(-45,cx,cy);
                Box(cx-7,cy-6,3,10,Paper,1.5f);
                Box(cx-7,cy+1,16,3,Paper,1.5f);
                Rotate(45,cx,cy);
            }
            Tap(x,474,124,213,()=>{if(!swap.Add(s))swap.Remove(s);});
        }
        if(age<ReadyAt){action=null;return;}
        Button(10,7,66,42,"Back",()=>Go("home"));
        Button(88,710,224,72,"Ready",()=>{
            game.Open(me,quest,swap);
            game.Open(pip,0,Array.Empty<Spell>());
            Next();
        },true,22);
    }
    static readonly string[] OpeningWash={"00ECF7FF","0CECF7FF","18ECF7FF","24ECF7FF","30ECF7FF","3CECF7FF","48ECF7FF","54ECF7FF","60ECF7FF"};

    // The board remains live behind the sheet. The examples use only local
    // animation state and never write to either player's hand, tomes or move.
    int demoColour=2;
    float demoCastAt;
    void GuideStep(int step){
        offset=step;
        started=demoCastAt=time;
        demoColour=2;
    }

    void Help(){
        bool inDuel=back=="field";
        if(inDuel)DrawBoard();
        else Picture("logo",80,73,240,96);
        action=null;
        Box(0,-Inset,400,CanvasHeight,"90122238",0);
        Tap(0,-Inset,400,CanvasHeight,()=>Go(back));

        int step=inDuel?offset:offset+1;
        float age=time-started;
        int height=step<0?196:step==0?309:419;
        int width=step<=0?264:346;
        int x=200-width/2;
        int y=394-height/2+(int)(24*Math.Pow(1-Unit(age/.22f),3));
        if(step==0)height+=57;
        Tap(x,y,width,height,null);
        Picture("shadow",x-50,y-32,width+100,height+90);
        Box(x,y,width,height,"976337",22);
        Box(x+2,y+2,width-4,height-4,"FFE6A7",20);
        Box(x+4,y+4,width-8,height-8,"10283E",18);
        Box(x+8,y+8,width-16,height-16,"193950",14);

        if(step<0){
            T(x,y+19,width,45,"Concede?",25,Gold,true);
            T(x+10,y+71,width-20,26,"This ends your duel with Pip.",16);
            Button(x+13,y+119,114,48,"Stay",()=>GuideStep(0),true,17);
            Button(x+137,y+119,114,48,"Concede",()=>Go("home"));
            return;
        }
        if(step==0){
            T(x,y+21,width,36,"Turn "+game.turn,22,Gold,true);
            Button(108,y+66,184,51,"Resume",()=>Go("field"),true,19);
            Button(108,y+123,184,51,"How to play",()=>GuideStep(1),false,17);
            Button(108,y+180,184,51,muted?"Unmute":"Mute",()=>muted=!muted,false,17);
            Button(108,y+237,184,51,"Concede",()=>GuideStep(-1),false,17);
            Button(108,y+294,184,51,"Battle log",OpenJournal,false,17);
            return;
        }
        for(int i=1;i<=4;i++){
            int cx=137+i*25;
            Sphere(cx,y+32,i==step?5:3,i==step?Gold:"8A9FA7");
        }
        DrawLesson(step,y,age);
        Button(64,y+344,126,50,"Back",()=>{
            if(!inDuel&&step==1)Go("home");else GuideStep(offset-1);
        },false,17);
        Button(210,y+344,126,50,step<4?"Next":inDuel?"Resume":"Duel Pip",()=>{
            if(step<4)GuideStep(offset+1);
            else if(inDuel)Go("field");else Start();
        },true,17);
    }

    void DrawLesson(int step,int y,float age){
        void Caption(string title,string first,string second){
            T(48,y+48,304,40,title,24,Gold,true);
            T(49,y+261,302,28,first,16);
            T(49,y+290,302,28,second,16);
        }
        void BookRow(int top,int highlight){
            for(int i=0;i<3;i++){
                int c=i,cx=106+94*i;
                bool lit=c==highlight;
                if(lit)Picture("glow",cx-56,top-16,112,107);
                TiltedTome(c,cx,top+37+(lit?-5:0),60,69,.15f);
                if(step==2)Tap(cx-42,top-10,84,88,()=>{demoColour=c;demoCastAt=time;});
            }
        }
        if(step==1){
            Caption("Learn a page","Add one page to its matching tome,","or skip learning this turn.");
            BookRow(y+100,0);
            float f=Unit((age%2.6f-.5f)/.88f);
            float t=f*f*(3-2*f);
            float px=200-94*t,py=y+215-82*t-22*Wave(3.14f*t);
            float w=53*(1-t*t);
            if(w>1){
                Rotate(-16*t,px,py);
                SpellPage("meteor-shower",0,1,px-w/2,py-w*.67f,w,w*1.34f);
                Rotate(16*t,px,py);
            }else{
                Impact(0,106,y+132,age%2.6f-1.38f,.53f);
                T(78,y+193,244,39,"Fireball learned",17,hue[0],true);
            }
        }else if(step==2){
            Caption("Choose your cast","You can learn red and cast blue.","Pick a spell or choose No spell.");
            BookRow(y+176,demoColour);
            float phase=(time-demoCastAt)%1.7f;
            float t=Unit(phase/1.1f);
            float cx=106+94*demoColour;
            float px=cx+(200-cx)*t,py=y+179-70*t;
            if(t<1)SpellCore(demoColour,px,py,12);
            else Impact(demoColour,200,y+109,phase-1.1f,.54f);
        }else if(step==3){
            int winner=(int)(age/1.7f)%3,loser=(winner+1)%3;
            float t=Unit(age%1.7f);
            Caption("Win the clash",Card.Colours[winner]+" beats "+Card.Colours[loser].ToLowerInvariant()+".",
                    "A tie chips away at both sides.");
            TiltedTome(winner,102,y+172,67,77,.12f);
            TiltedTome(loser,298,y+172+4*Wave(t*3.14f),67,77,.12f);
            if(t<1)SpellCore(winner,140+t*119,y+171-18*Wave(t*3.14f),15);
            else Impact(winner,269,y+171,age%1.7f-1,.68f);
        }else{
            Caption("Land a hit","The bolt shows your total attack.","Shield absorbs it before health.");
            Picture("bolt0",91,y+103,29,39);
            T(124,y+101,42,42,"10",24,Gold,true);
            T(158,y+101,84,42,"+ 5 =",22);
            T(240,y+101,74,42,"15",25,Gold,true);
            float t=age%3.2f;
            int blocked=Meter(0,5,(t-.5f)/.45f);
            int lost=Meter(0,10,(t-.95f)/.7f);
            Picture("shield0",88,y+178,40,45);
            T(130,y+178,43,42,(5-blocked).ToString(),23,"A6EBFF",true);
            Picture("heart0",224,y+178,44,44);
            T(269,y+178,47,42,(80-lost).ToString(),23,Gold,true);
        }
    }
}
}

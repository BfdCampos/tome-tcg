using System;

namespace Tome {
public abstract partial class GameScreen {
    const string GuideInk = "61341C";

    void Home(){
        float breath = 2.5f * (float)Math.Sin(2.6f*time);
        Picture("logo",19,29 + .65f*breath,362,145);

        // Keep the feet planted as the two wizards breathe.
        Picture("shadow",215,313,171,42);
        Picture("pip",181,155-breath,214,191+breath);
        Picture("shadow",23,457,198,49);
        Picture("hero",2,262+breath,244,232-breath);
        for(int i=0;i<16;i++){
            float age = (time*.29f + i*.143f)%1;
            float x = (i*139)%400 + (float)Math.Sin(age*4+i)*16;
            float y = 300 + (i*73)%230 - age*119;
            float size = (float)Math.Sin(age*Math.PI)*(7+i%4*3);
            if(size>1) Picture("glow",x,y,size,size);
        }
        Button(51,526,298,77,"Duel Pip",Start,true,26);
        Button(17,615,179,54,"My deck",()=>OpenList(false),false,17);
        Button(204,615,179,54,"Card admin",()=>OpenList(true),false,17);
        Button(97,691,206,55,"How to play",()=>{back="home";Go("help");},false,17);
    }

    void Opening(){
        Button(10,16,80,42,"Back",()=>Go("home"));
        T(88,10,284,56,"Choose a quest",27,Gold,true);
        for(int i=0;i<3;i++){
            int slot=i;
            Button(12+126*i,81,124,54,Match.Titles[me.quests[i]],()=>quest=slot,quest==i,14);
        }
        int q=me.quests[quest];
        Picture("scroll",7,149,386,257);
        T(54,194,292,39,Match.Titles[q],24,GuideInk,true);
        for(int k=0;k<3;k++)
            T(60,234+29*k,280,30,(k+1)+"   "+Match.Goal(q,k),16,Ink);
        T(0,416,400,40,"Opening hand",26,Gold,true);
        T(8,459,384,29,"Tap any pages you want to replace.",16,Paper);
        for(int i=0;i<3;i++){
            var s=me.hand[i];
            int x=14+i*125;
            bool redraw=swap.Contains(s);
            Tile(s.card,x,redraw?496:505,122,159,redraw);
            T(x,670,124,28,redraw?"Replace":"Keep",16,redraw?Gold:Paper,true);
            Tap(x,493,124,208,()=>{if(!swap.Add(s))swap.Remove(s);});
        }
        Button(54,716,292,72,"Begin duel",()=>{
            game.Open(me,quest,swap);
            game.Open(pip,0,Array.Empty<Spell>());
            Next();
        },true,22);
    }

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
            Caption("Choose your cast","You can learn red and cast blue.","Tap a tome here to try another colour.");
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
            Caption("Land a hit","Power plus potency gives your damage.","Shield absorbs it before health.");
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

using System;

namespace Tome {
public abstract partial class GameScreen {
    const string GuideInk = "61341C";

    void Home(){
        Picture("arena",0,0,400,800);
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
        Picture("arena",0,0,400,800);
        Button(10,16,80,42,"Back",()=>Go("home"));
        T(88,10,284,56,"Choose a quest",27,Ink,true);
        for(int i=0;i<3;i++){
            int slot=i;
            Button(4+131*i,81,130,54,Match.Titles[me.quests[i]],()=>quest=slot,quest==i,14);
        }
        int q=me.quests[quest];
        Picture("scroll",7,149,386,257);
        T(54,194,292,39,Match.Titles[q],24,GuideInk,true);
        for(int k=0;k<3;k++)
            T(60,234+29*k,280,30,(k+1)+"   "+Match.Goal(q,k),16,Ink);
        T(0,416,400,40,"Opening hand",26,Ink,true);
        T(8,459,384,29,"Tap any pages you want to replace.",16,Ink);
        for(int i=0;i<3;i++){
            var s=me.hand[i];
            int x=9+i*129;
            bool redraw=swap.Contains(s);
            Tile(s.card,x,redraw?496:505,124,159,redraw);
            T(x,670,124,28,redraw?"Replace":"Keep",16,redraw?"87231B":Ink,true);
            Tap(x,493,124,208,()=>{if(!swap.Add(s))swap.Remove(s);});
        }
        Button(54,716,292,72,"Begin duel",()=>{
            game.Open(me,quest,swap);
            game.Open(pip,0,Array.Empty<Spell>());
            Next();
        },true,22);
    }

    void Help(){
        Picture("arena",0,0,400,800);
        Button(10,16,80,42,"Back",()=>Go(back));
        T(74,10,282,54,"Duel guide",28,Ink,true);
        for(int i=0;i<3;i++){
            Picture("tome"+i,44+111*i,79,86,99);
            if(i<2) T(127+111*i,107,31,34,">",25,Ink);
        }
        T(12,180,376,30,"Red beats green, green beats blue, blue beats red.",15,Ink);

        Picture("scroll",0,218,400,431);
        if(offset==0){
            T(54,295,292,34,"Prepare a page",22,GuideInk,true);
            T(50,337,300,24,"Tap a page to add it to its tome.",15,Ink);
            T(50,361,300,24,"Tap again to skip. If it has two colours,",15,Ink);
            T(50,385,300,24,"use Switch to choose one.",15,Ink);
            T(54,420,292,34,"Cast a spell",22,GuideInk,true);
            T(50,460,300,24,"Cast your new page or tap a tome to",15,Ink);
            T(50,484,300,24,"choose an older spell or power alone.",15,Ink);
            T(50,508,300,24,"Only the top spell grants an aura.",15,Ink);
        }else{
            T(54,295,292,34,"Win a clash",22,GuideInk,true);
            T(50,337,300,24,"Pip chooses in secret. A hit deals",15,Ink);
            T(50,361,300,24,"power plus potency. Ties hurt both.",15,Ink);
            T(50,385,300,24,"Break Pip’s shield and drain all HP.",15,Ink);
            T(54,420,292,34,"Quests and effects",22,GuideInk,true);
            T(50,460,300,24,"Tap the scroll to see your next reward",15,Ink);
            T(50,484,300,24,"or abandon instead of preparing.",15,Ink);
            T(50,508,300,24,"Seal blocks a spell. Dampen removes",15,Ink);
            T(50,532,300,24,"potency. Bury returns it to the deck.",15,Ink);
        }
        Picture("heart0",42,655,22,21);T(66,654,62,24,"Health",15,Ink);
        Picture("bolt0",151,654,18,23);T(171,654,60,24,"Power",15,Ink);
        Picture("shield0",261,654,20,23);T(284,654,65,24,"Shield",15,Ink);
        Button(98,594,204,54,offset==0?"Next page":"Previous page",()=>offset=1-offset);
        if(back=="field")Button(68,675,264,41,"Concede and leave duel",()=>Go("home"));
        Button(54,716,292,72,back=="home"?"Start duel":"Return to duel",()=>{
            if(back=="home") Start(); else Go(back);
        },true,20);
    }
}
}

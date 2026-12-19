using System;
using static Tome.Card;

namespace Tome {
public abstract partial class GameScreen {
    // Slots 0–2 are the player's, 3–5 are Pip's. A separate timeline per
    // slot lets the previous cover settle while the next one lifts.
    readonly float[] coverTravel = new float[6];
    protected bool rivalBook;
    float lastBookTime, fieldEntry = -1, leftCoverAt;
    readonly float[] choiceLift=new float[2];
    int bookTarget = -1, spread, dismissed = -1;
    const float OpenTime = .36f, CloseTime = .25f;
    const int SpineX = 200, SpineY = 334, HalfWidth = 192, HalfHeight = 137;

    static int SlotX(int id) => id < 3 ? 80 + id*120 : 111 + (id-3)*89;
    static int SlotY(int id) => id < 3 ? 530 + PlayerDrop : 61;
    static int CoverWidth(int id) => id < 3 ? 95 : 56;
    static int CoverHeight(int id) => id < 3 ? 87 : 50;
    static float EaseBook(float value){
        float t = Unit(value);
        return t*t*(3-2*t);
    }
    static int SlipWidth(int id)=>id<3?104:80;
    static int SlipY(int id)=>SlotY(id)+(id<3?41:24);
    static int SlipHeight(int id)=>id<3?23:18;
    bool HasQueued(int id)=>id<3&&play.prepare!=null&&play.into==id;
    int BoundCount(int id)=>(id<3?me:pip).books[id%3].Count;
    int PreviewCount(int id)=>BoundCount(id)+(HasQueued(id)?1:0);
    bool InsideSlip(int id,float x,float y)=>y>=SlipY(id)&&y<SlipY(id)+SlipHeight(id)
        &&Math.Abs(x-SlotX(id))<SlipWidth(id)*.5f;
    void CancelQueued(){
        FlyToHand(play.prepare,play.into);
        // An independent spell or Power choice is still valid on its own.
        if(play.cast==play.prepare)play=new Move();
        else {play.prepare=null;play.into=0;}
    }
    bool InsideSlot(int id,float x,float y){
        if(HasQueued(id)&&InsideSlip(id,x,y))return false;
        if(HasQueued(id)&&Math.Abs(x-LooseX(id))<24&&Math.Abs(y-LooseY(id))<32)return true;
        float dx=Math.Abs(x-SlotX(id));
        if(dx<CoverWidth(id)*.5f+6&&Math.Abs(y-SlotY(id))<CoverHeight(id)*.5f+5&&
           (id>=3||y<SlipY(id)+3))
            return true;
        return InsideSlip(id,x,y)&&(id<3?me:pip).Top(id%3)!=null;
    }

    void UpdateBooks(){
        if(page=="field"&&dragged!=null){
            // A drop must not turn into a hover-preview or reopen under the pointer.
            Array.Clear(coverTravel,0,coverTravel.Length);
            bookTarget=dismissed=-1;
            for(int id=0;id<6;id++)
                if(InsideSlot(id,mouseX,mouseY)){dismissed=id;break;}
            lastBookTime=time;
            return;
        }
        if(page=="field"&&fieldEntry!=started){
            // Do not resume an old transition after a clash or menu.
            Array.Clear(coverTravel,0,coverTravel.Length);
            bookTarget=dismissed=-1;
            fieldEntry=started;
            lastBookTime=time;
            spread=0;
        }
        int target = -1;
        if(page=="book") target = book + (rival ? 3 : 0);
        else if(page=="field"){
            for(int id=0;id<6;id++){
                if(InsideSlot(id,mouseX,mouseY)){target=id;break;}
            }
            // The pointer may already be resting on a cover when the recap
            // clears. A click still opens it, but passive hover can wait.
            if(reward!=null&&(reward.player.Awarded||reward.bot.Awarded)&&time-rewardAt<1.42f)target=-1;
            if(target!=dismissed) dismissed=-1;
            if(target==dismissed) target=-1;
            // Bridge the air between a cover and its open pages. A player
            // can move onto a page and choose it without clicking twice.
            bool overLeaf=mouseX>=21&&mouseX<=379&&mouseY>=215&&mouseY<510&&!(mouseX>=330&&mouseY>=449);
            // Crossing a neighbouring socket on the way down to No spell
            // must not silently change the chosen school.
            if(bookTarget>=0&&bookTarget<3&&coverTravel[bookTarget]>=.83f&&
               mouseX>=94&&mouseX<=306&&mouseY>=579&&mouseY<639)target=bookTarget;
            if(target>=0)leftCoverAt=time;
            else if(bookTarget>=0&&coverTravel[bookTarget]>=.83f&&
                    (PreviewCount(bookTarget)>0||bookTarget<3)&&(overLeaf||
                    mouseY>=510&&mouseY<515&&time-leftCoverAt<.18f))target=bookTarget;
        }
        float dt = Math.Max(0,time-lastBookTime);
        lastBookTime=time;
        // Use the previous direction until this instant. On a direct tap
        // PinBook already set the target, even on a device without hover.
        for(int id=0;id<6;id++){
            float step = id==bookTarget ? dt/OpenTime : -dt/CloseTime;
            coverTravel[id]=Unit(coverTravel[id]+step);
        }
        if(target!=bookTarget && page=="field"){
            spread=0;
            Array.Clear(choiceLift,0,2);
            if(target>=0)liftStart=time-coverTravel[target]*OpenTime;
        }
        if(bookTarget!=target)ResetTurn();
        bookTarget=target;
    }
    void PinBook(int id){
        if(bookTarget!=id)liftStart=time-coverTravel[id]*OpenTime;
        ResetTurn();
        bookTarget=id;
        rival=id>=3;
        book=id%3;
        spread=0;
        Go("book");
    }
    void ReturnBook(Spell choice,bool cast){
        ResetTurn();
        dismissed=bookTarget;
        bookTarget=-1;
        if(cast)Cast(choice);
        else Go("field");
        fieldEntry=started; // Only a book dismissal plays the reverse animation.
    }

    void SpellSlip(Mage owner,int id,Spell top){
        bool queued=HasQueued(id);
        int w=SlipWidth(id),h=SlipHeight(id),x=SlotX(id)-w/2,y=SlipY(id);
        int badgeW=id<3?22:17,badgeH=id<3?16:13;
        float bx=x+4,by=y+(h-badgeH)*.5f;
        TitleSlip(x,y,w,h);
        Box(bx-1,by-1,badgeW+2,badgeH+2,"FFDA89",badgeH*.29f);
        Box(bx,by,badgeW,badgeH,top.card.colourless?NeutralTone:tone[id%3],badgeH*.25f);
        int value=queued?top.card.Value(id):game.Value(owner,top);
        T(bx,by,badgeW,badgeH,Plus(value),id<3?12:10,Paper,true);
        T(bx+badgeW+2,y,w-badgeW-(queued?23:10),h,top.card.name,id<3?13:11,"422116",true);
        if(queued){
            float cx=x+w-10,cy=y+h*.5f;
            for(int side=-1;side<=1;side+=2){
                Rotate(side*45,cx,cy);
                Box(cx-5,cy-1,10,2,"75271B",1);
                Rotate(-side*45,cx,cy);
            }
        }
    }
    void DropRim(int c,float cx,float cy,float w,float h){
        for(int side=-1;side<=1;side+=2){
            float x=cx+side*w*.46f, y=cy-h*.54f;
            Picture("glow",x-11,y-11,22,22);
            Sphere(x,y,2.5f,spellLight[c]);
        }
    }
    // A loose page rests across the fore-edge. Its left edge clears the gilt count.
    const int LooseW=48,LooseH=64;
    const float LooseAngle=-9;
    static float LooseX(int id)=>SlotX(id)+35;
    static float LooseY(int id)=>SlotY(id)-9;
    void LoosePage(int c,float x,float y,float angle,float scale){
        var card=play.prepare.card;
        int effect=card.Skill(c);
        float w=LooseW*scale,h=LooseH*scale;
        Rotate(angle,x,y);
        Picture("shadow",x-w*.67f,y-h*.38f,w*1.34f,h*1.10f);
        PrintedPage(card,effect,faceRules[effect],x-w*.5f,y-h*.5f,w,h);
        Rotate(-angle,x,y);
    }
    int beforeBinding;
    void BindPage(float age){
        if(play.prepare==null||age>=.60f)return;
        int c=play.into;
        float lift=EaseBook(age/.21f),tuck=EaseBook((age-.21f)/.23f);
        float fade=EaseBook((age-.44f)/.16f);
        float x=SlotX(c)-17*lift,y=SlotY(c)-14*lift+12*fade;
        float px=x+(35+38*lift)*(1-tuck),py=y-9+9*lift;
        float angle=LooseAngle*(1-lift);
        // Move beyond the edge before passing behind the front cover.
        AwardOpacity(1-fade);
        if(age>=.21f&&tuck<1)LoosePage(c,px,py,angle,1);
        EngravedTome(c,x,y,CoverWidth(c),CoverHeight(c),1,beforeBinding+(tuck>.8f?1:0));
        if(age<.21f)LoosePage(c,px,py,angle,1);
        float r=36*Wave(tuck*3.141593f);
        if(r>0)Picture("glow",x+36-r,y-r,2*r,2*r);
        AwardOpacity(1);
    }
    void Row(Mage p){
        UpdateBooks();
        bool own=p==me;
        rivalBook=!own;
        bool dragging=page=="field"&&dragged!=null;
        for(int c=0;c<3;c++){
            int id=c+(own?0:3), cx=SlotX(id),cy=SlotY(id);
            int w=CoverWidth(id),h=CoverHeight(id);
            bool selected=own && play.colour==c;
            bool queued=HasQueued(id);
            bool pending=queued&&play.colour<0;
            var top=queued?play.prepare:p.Top(c);
            bool legal=dragging&&own&&dragged.card.CanLearn(c);
            TomeSocket(own,cx,cy,w,h,dragging?legal:selected||pending);
            if(coverTravel[id]<=0){
                EngravedTome(c,cx,cy,w,h,1,BoundCount(id));
                if(queued&&dragged!=top&&(returning!=top||time-releaseAt>=SettleTime))
                    LoosePage(c,LooseX(c),LooseY(c),LooseAngle,1);
                if(legal&&dropTarget!=c)DropRim(c,cx,cy,w,h);
                if(top!=null)SpellSlip(p,id,top);
                string status=c==0&&p.redLock==game.turn?"Locked":
                    top?.seal==game.turn?"Sealed":top?.dampen==game.turn?"Dampened":null;
                if(status!=null){
                    float tagY=cy-h*.5f-20;
                    Box(cx-w*.56f,tagY,w*1.12f,17,"DF1D1222",4);
                    T(cx-w*.54f,tagY,w*1.08f,17,status,12,Paper,true);
                }
            }
            if(!dragging&&page=="field"){
                if(queued&&InsideSlip(id,tx,ty))action=CancelQueued;
                else if(InsideSlot(id,tx,ty))action=()=>PinBook(id);
            }
        }
        rivalBook=false;
    }

    protected virtual void BookFocus(float amount){}
    void FocusBackground(){
        float travel=0;
        foreach(float t in coverTravel)travel=Math.Max(travel,t);
        if(travel>0)BookFocus(EaseBook(travel/.84f));
    }
    void HoverBook(){
        if(dragged!=null)return;
        FocusBackground();
        for(int id=0;id<6;id++)
            if(id!=bookTarget&&coverTravel[id]>0)DrawMovingBook(id,false);
        if(bookTarget>=0&&coverTravel[bookTarget]>0)DrawMovingBook(bookTarget,false);
    }
    void Book(){
        DrawBoard();
        // This layer owns every tap while pinned, including its backdrop.
        action=null;
        FocusBackground();
        Tap(0,-Inset,400,CanvasHeight,()=>ReturnBook(null,false));
        Tap(SpineX-HalfWidth,SpineY-HalfHeight,HalfWidth*2,HalfHeight*2,null);
        DrawMovingBook(bookTarget,true);
    }
    // Shared by the cover and the particle emitter. Each spark starts at
    // the point the edge occupied on its own birth frame.
    static void BookPose(int id,float t,out float spine,out float y,out float w,out float h,out float hinge){
        float lift=EaseBook(t/.72f), unfold=EaseBook((t-.37f)/.63f);
        w=CoverWidth(id)+(HalfWidth-CoverWidth(id))*lift;
        h=CoverHeight(id)+(HalfHeight*2-CoverHeight(id))*lift;
        // The spine moves left of centre first to balance the closed cover.
        // As the front rotates out, the spread centres on the spine.
        spine=SlotX(id)*(1-lift)+SpineX*lift-w*.5f*(1-unfold);
        y=SlotY(id)+(SpineY-SlotY(id))*lift-14*Wave(lift*(float)Math.PI);
        hinge=(float)Math.Cos(unfold*Math.PI);
    }
    protected virtual void OpenVolume(int school,int count,float spine,float y,float w,float h,float tilt,float opening){
        // Logical faces for non-Unity screen probes.
        if(opening>=1){Picture("open"+school,spine-w,y-h*.5f,w*2,h);return;}
        float hinge=(float)Math.Cos(opening*Math.PI);
        if(opening>0)Picture("leafR"+school,spine,y-h*.5f,w,h);
        if(hinge>.005f)EngravedTome(school,spine+w*hinge*.5f,y,w*hinge,h,tilt,count);
        if(hinge<-.005f)Picture("leafL"+school,spine+w*hinge,y-h*.5f,-w*hinge,h);
    }
    void DrawMovingBook(int id,bool pinned){
        rivalBook=id>=3;
        float t=coverTravel[id];
        int c=id%3;
        BookPose(id,t,out float spine,out float y,out float w,out float h,out float hinge);
        OpenVolume(c,BoundCount(id),spine,y,w,h,1-EaseBook(t/.72f),EaseBook((t-.37f)/.63f));
        if(HasQueued(id)&&t<.43f){
            float nest=EaseBook(t/.43f);
            AwardOpacity(1-nest);
            LoosePage(c,spine+w*(.5f+35f/95*(1-nest)),y-9*(1-nest),LooseAngle*(1-nest),w/95);
            AwardOpacity(1);
        }
        if(t>=1)BookPages(id,pinned);
        if(id==bookTarget){
            float age=time-liftStart;
            UnbindMagic(id,age);
            if(rivalBook&&age<.7f){
                // Small violet glints trail the turning edge, independent of element.
                for(int i=0;i<8;i++){
                    float f=Unit((age-.024f*i)/.45f);
                    float r=Wave(f*3.14159f)*(i%2==0?4:2.5f);
                    if(r<.2f)continue;
                    float px=spine+w*hinge+14*Wave(i*4+f*5);
                    float py=y-h*.40f+18*Wave(i*3.7f)-51*f;
                    Sphere(px,py,r*2,"58612BBD");
                    Box(px-r,py-.6f,2*r,1.2f,"F5D6FF");
                    Box(px-.6f,py-r*1.55f,1.2f,r*3.1f,"F5D6FF");
                }
            }
        }
        rivalBook=false;
    }
    const int LeafWidth=165,LeafHeight=203,LeafTop=225;
    const float TurnTime=.43f;
    float choiceTime,turnAt,turnFraction,fold,grabX,grabY;
    bool touchingLeaf,draggingLeaf;
    int turning,foldSide;

    protected virtual void TurningPage(Card front,int frontColour,Card back,int backColour,
            float spineX,float y,float width,float h,float progress,int direction){}

    void ResetTurn(){
        turning=foldSide=0;
        fold=turnFraction=0;
        touchingLeaf=draggingLeaf=false;
    }
    bool CanTurn(int dir)=>dir<0?spread>0:dir>0&&2*(spread+1)<PreviewCount(bookTarget);
    void Turn(int dir){
        if(turning!=0||!CanTurn(dir))return;
        if(page=="field"){
            book=bookTarget%3;
            rival=bookTarget>=3;
            Go("book");
        }
        turning=dir;
        turnAt=time-TurnTime*turnFraction;
        Sound(0);
    }
    bool LeafGrab(float x,float y){
        if(page!="book"||turning!=0||x<13||x>387||y<215||y>446)return false;
        grabX=x;grabY=y;
        touchingLeaf=true;
        return true;
    }
    bool LeafDrag(float x,float y){
        if(!touchingLeaf)return false;
        float dx=grabX-x;
        if(!draggingLeaf&&Math.Abs(dx)>10&&Math.Abs(dx)>Math.Abs(grabY-y))draggingLeaf=true;
        if(draggingLeaf){
            foldSide=Math.Sign(dx);
            if(CanTurn(foldSide))turnFraction=Math.Min(.9f,Math.Abs(dx)/288);
            else turnFraction=0;
        }
        return true;
    }
    bool LeafDrop(float x,float y){
        if(!touchingLeaf)return false;
        LeafDrag(x,y);
        bool moved=draggingLeaf;
        touchingLeaf=draggingLeaf=false;
        if(moved&&Math.Abs(grabX-x)>39)Turn(Math.Sign(grabX-x));
        if(turning==0)turnFraction=0;
        return moved;
    }
    void CancelLeafDrag(){
        if(touchingLeaf)ResetTurn();
    }
    void ChooseFromBook(int id,Spell spell){
        book=id;
        ReturnBook(spell,true);
    }
    void BookPages(int id,bool pinned){
        if(id!=bookTarget)return;
        int c=id%3,count=PreviewCount(id);
        Mage owner=id<3?me:pip;
        bool locked=c==0&&owner.redLock==game.turn;
        Spell At(int index){
            if(index<0||index>=count)return null;
            if(index==owner.books[c].Count&&HasQueued(id))return play.prepare;
            return owner.books[c][index];
        }
        float dt=Unit((time-choiceTime)/.14f);
        choiceTime=time;
        if(turning!=0){
            turnFraction=Unit((time-turnAt)/TurnTime);
            if(turnFraction>=1){spread+=turning;ResetTurn();}
        }
        int first=2*spread;
        bool busy=turning!=0||draggingLeaf;
        int corner=mouseX<SpineX?-1:1;
        bool curl=mouseY>=214&&mouseY<279&&Math.Abs(mouseX-SpineX)>117&&
                  Math.Abs(mouseX-SpineX)<186&&CanTurn(corner);
        if(!busy){
            if(curl)foldSide=corner;
            fold=Unit(fold+(curl?1:-1)*dt);
        }
        if(!pinned)Tap(20,219,360,214,null);
        int dir=turning!=0?turning:foldSide;
        float travel=busy?turnFraction:0;
        float phase=EaseBook(travel);
        if(dir!=0&&CanTurn(dir)&&(busy||fold>0)){
            // The source leaf exposes the next page, then lands on the
            // destination stack. Its verso is the next spread's other card.
            int from=dir>0?1:0,other=1-from;
            DrawLeaf(At(first+other),other,false);
            DrawLeaf(At(first+from+2*dir),from,false);
            float amount=.07f*EaseBook(fold);
            float t=busy?amount+(1-amount)*phase:amount;
            TurningPage(At(first+from)?.card,c,At(first+other+2*dir)?.card,c,
                        SpineX,LeafTop,LeafWidth,LeafHeight,t,dir);
        }else{
            DrawLeaf(At(first),0,true);
            DrawLeaf(At(first+1),1,true);
        }
        if(busy){action=null;return;}
        for(int side=0;side<2;side++){
            var spell=At(first+side);
            if(spell==null||owner!=me)continue;
            float cx=side==0?111:289;
            if(spell.seal==game.turn||locked){
                T(cx-75,459,150,42,locked?"Locked":"Sealed",18,RecapInk,true);
                continue;
            }
            int total=game.PreviewAttack(me,spell,c,play);
            Action choose=()=>ChooseFromBook(id,spell);
            Tap(cx-84,222,168,212,choose);
            Button(cx-76,456,152,51,"Choose",choose,true,15,(mx,my,k)=>{
                T(mx-53*k,my-13,56*k,26,"Choose",15,Ink,true);
                AttackSeal(mx+28*k,my,total,.95f*k);
            },Over(side));
        }
        for(int sign=-1;sign<=1;sign+=2){
            if(!CanTurn(sign))continue;
            int d=sign;
            float cx=200+sign*165;
            // The gilt edge peeks out even on touch devices.
            float reach=sign==foldSide?EaseBook(fold):0;
            cx+=sign*reach*4;
            float cy=226-reach*3;
            Sphere(cx,cy,13,"FFD48F");
            Sphere(cx,cy,11,"723916");
            for(int j=-1;j<=1;j+=2){
                float angle=j*sign*42;
                Rotate(angle,cx,cy);
                Box(cx-(sign>0?7:0),cy-1.3f,7,2.6f,Paper,1);
                Rotate(-angle,cx,cy);
            }
            Tap(sign<0?14:317,214,69,65,()=>Turn(d));
        }
        if(owner!=me)return;
        if(locked)T(40,575,320,50,"Locked this turn",18,RecapInk,true);
        else{
            int total=game.PreviewAttack(me,null,c,play);
            Button(101,582,198,56,NoSpell,()=>ChooseFromBook(id,null),count==0,18,(cx,cy,k)=>{
                T(cx-66*k,cy-15,78*k,30,NoSpell,17,count==0?Ink:Paper,true);
                AttackSeal(cx+43*k,cy,total,k);
            });
        }

        bool Over(int side)=>!curl&&Math.Abs(mouseX-(side==0?111:289))<84&&mouseY>=222&&mouseY<507;
        void DrawLeaf(Spell s,int side,bool hover){
            if(s==null)return;
            bool lit=hover&&owner==me&&Over(side)&&!locked&&s.seal!=game.turn;
            float highlight=choiceLift[side]=Unit(choiceLift[side]+(lit?1:-1)*dt);
            float raised=hover?EaseBook(highlight):0;
            float x=SpineX+(side-1)*LeafWidth;
            if(raised>0)Picture("glow",x-20,LeafTop-19,LeafWidth+40,LeafHeight+32);
            int effect=s.card.Skill(c);
            PrintedPage(s.card,effect,faceRules[effect],x-raised*3,LeafTop-raised*7,
                        LeafWidth+raised*6,LeafHeight+raised*6);
        }
    }
}
}

using System;
using static Tome.Card;

namespace Tome {
public abstract partial class GameScreen {
    // Slots 0–2 are the player's, 3–5 are Pip's. A separate timeline per
    // slot lets the previous cover settle while the next one lifts.
    readonly float[] coverTravel = new float[6];
    float lastBookTime, fieldEntry = -1;
    int bookTarget = -1, spread, dismissed = -1;
    const float OpenTime = .36f, CloseTime = .25f;
    const int SpineX = 200, SpineY = 334, HalfWidth = 192, HalfHeight = 137;

    static int SlotX(int id) => id < 3 ? 86 + id*114 : 117 + (id-3)*83;
    static int SlotY(int id) => id < 3 ? 530 : 65;
    static int CoverWidth(int id) => id < 3 ? 86 : 49;
    static int CoverHeight(int id) => id < 3 ? 79 : 44;
    static float EaseBook(float value){
        float t = Unit(value);
        return t*t*(3-2*t);
    }
    static int SlipWidth(int id)=>id<3?104:80;
    static int SlipY(int id)=>id<3?568:86;
    static int SlipHeight(int id)=>id<3?23:18;
    bool InsideSlot(int id,float x,float y){
        float dx=Math.Abs(x-SlotX(id));
        if(dx<CoverWidth(id)*.5f+6&&Math.Abs(y-SlotY(id))<CoverHeight(id)*.5f+5&&y<571)
            return true;
        return y>=SlipY(id)&&y<SlipY(id)+SlipHeight(id)&&dx<SlipWidth(id)*.5f&&
               (id<3?me:pip).Top(id%3)!=null;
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
            if(target!=dismissed) dismissed=-1;
            if(target==dismissed) target=-1;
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
            if(target>=0)liftStart=time-coverTravel[target]*OpenTime;
        }
        bookTarget=target;
    }
    void PinBook(int id){
        if(bookTarget!=id)liftStart=time-coverTravel[id]*OpenTime;
        bookTarget=id;
        rival=id>=3;
        book=id%3;
        spread=0;
        Go("book");
    }
    void ReturnBook(Spell choice,bool cast){
        dismissed=bookTarget;
        bookTarget=-1;
        if(cast)Cast(choice);
        else Go("field");
        fieldEntry=started; // Only a book dismissal plays the reverse animation.
    }

    void SpellSlip(Mage owner,int id,Spell top){
        int w=SlipWidth(id),h=SlipHeight(id),x=SlotX(id)-w/2,y=SlipY(id);
        int badgeW=id<3?22:17,badgeH=id<3?16:13;
        float bx=x+4,by=y+(h-badgeH)*.5f;
        TitleSlip(x,y,w,h);
        Box(bx-1,by-1,badgeW+2,badgeH+2,"FFDA89",badgeH*.29f);
        Box(bx,by,badgeW,badgeH,tone[id%3],badgeH*.25f);
        T(bx,by,badgeW,badgeH,Plus(game.Value(owner,top)),id<3?12:10,Paper,true);
        T(bx+badgeW+2,y,w-badgeW-10,h,top.card.name,id<3?13:11,"422116",true);
    }
    void DropRim(int c,float cx,float cy,float w,float h,bool aimed){
        // Highlight the brass lip itself, leaving the embossed number unobstructed.
        float pulse=.5f+.5f*Wave(time*5);
        for(int side=-1;side<=1;side+=2){
            float x=cx+side*w*.46f, y=cy-h*.54f;
            float radius=aimed?21+4*pulse:11;
            Picture("glow",x-radius,y-radius,2*radius,2*radius);
            Sphere(x,y,aimed?4:2.5f,spellLight[c]);
            if(!aimed)continue;
            for(int j=0;j<5;j++){
                float t=(time*.92f+j*.2f+side*.14f+1)%1;
                float pointY=cy+h*(.45f-1.16f*t);
                float pointX=cx+side*(w*(.61f-.085f*t)+2*Wave(t*9+j));
                float r=Wave(t*3.14159f)*(j%2==0?3.8f:2.5f);
                Sphere(pointX,pointY,r*2,spellHalo[c]);
                Fragment(c,pointX,pointY,r,-72+Wave(t*6+j)*24);
            }
        }
        if(aimed){
            float y=cy-h*.57f;
            Picture("glow",cx-w*.69f,y-15,w*1.38f,30);
            float x=cx+w*.45f*Wave(time*3);
            Box(x-5,y-.8f,10,1.6f,"FFF7C9",1);
            Box(x-.8f,y-6,1.6f,12,"FFF7C9",1);
        }
    }
    void Row(Mage p){
        UpdateBooks();
        bool own=p==me;
        bool dragging=page=="field"&&dragged!=null;
        for(int c=0;c<3;c++){
            int id=c+(own?0:3), cx=SlotX(id),cy=SlotY(id);
            int w=CoverWidth(id),h=CoverHeight(id);
            bool selected=own && play.colour==c;
            bool pending=own && play.prepare!=null && play.into==c;
            var top=p.Top(c);
            bool legal=dragging&&own&&(dragged.card.colour==c||dragged.card.alt==c);
            TomeSocket(own,cx,cy,w,h,dragging?legal:selected||pending);
            if(coverTravel[id]<=0){
                EngravedTome(c,cx,cy,w,h,1,p.books[c].Count);
                if(legal&&dropTarget!=c)DropRim(c,cx,cy,w,h,false);
                if(top!=null)SpellSlip(p,id,top);
                string status=c==0&&p.redLock==game.turn?"Locked":
                    top?.seal==game.turn?"Sealed":top?.dampen==game.turn?"Dampened":null;
                if(status!=null){
                    float tagY=cy-h*.5f-20;
                    Box(cx-w*.56f,tagY,w*1.12f,17,"DF1D1222",4);
                    T(cx-w*.54f,tagY,w*1.08f,17,status,12,Paper,true);
                }
            }
            if(!dragging&&page=="field"&&InsideSlot(id,tx,ty))action=()=>PinBook(id);
        }
    }

    void HoverBook(){
        if(dragged!=null){
            // The floating page is wider than a socket. Composite the active
            // sparks last so the destination stays visible beneath the cursor.
            int c=dropTarget;
            if(c>=0)DropRim(c,SlotX(c),SlotY(c),CoverWidth(c),CoverHeight(c),true);
            return;
        }
        for(int id=0;id<6;id++)
            if(id!=bookTarget&&coverTravel[id]>0)DrawMovingBook(id,false);
        if(bookTarget>=0&&coverTravel[bookTarget]>0)DrawMovingBook(bookTarget,false);
    }
    void Book(){
        DrawBoard();
        // This layer owns every tap while pinned, including its backdrop.
        action=null;
        Box(0,-Inset,400,CanvasHeight,"95100919",0);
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
    void DrawMovingBook(int id,bool pinned){
        float t=coverTravel[id];
        int c=id%3;
        BookPose(id,t,out float spine,out float y,out float w,out float h,out float hinge);
        float left=spine+Math.Min(0,hinge)*w;
        float width=spine+w-left;
        if(t>.061f)Picture("shadow",left-width*.21f,y-h*.46f,width*1.42f,h*1.32f);
        if(t>=1){
            Picture("open"+c,spine-w,y-h*.5f,w*2,h);
            BookPages(id,pinned);
        }else{
            if(t>.37f)Picture("leafR"+c,spine,y-h*.5f,w,h);
            if(hinge>.005f){
                int learned=(id<3?me:pip).books[c].Count;
                EngravedTome(c,spine+w*hinge*.5f,y,w*hinge,h,1-EaseBook(t/.72f),learned);
            }else if(hinge<-.005f){
                Picture("leafL"+c,left,y-h*.5f,-w*hinge,h);
            }
        }
        if(id==bookTarget)UnbindMagic(id,time-liftStart);
    }
    void BookPages(int id,bool pinned){
        int c=id%3;
        Mage owner=id<3?me:pip;
        bool locked=c==0&&owner.redLock==game.turn;
        bool queued=id<3&&play.prepare!=null&&play.into==c;
        var stack=owner.books[c];
        int count=stack.Count+(queued?1:0);
        int first=pinned?2*spread:0;
        for(int side=0;side<2&&first+side<count;side++){
            int i=first+side;
            bool pending=queued&&i==0;
            var s=pending?play.prepare:stack[count-i-1];
            int x=side==0?37:211;
            Picture(s.card.art,x+35,241,73,73);
            T(x,317,146,26,s.card.name,18,Ink,true);
            bool sealedSpell=s.seal==game.turn;
            string value=sealedSpell?"Sealed":s.dampen==game.turn?"Dampened":
                Plus(pending?s.card.Value(c):game.Value(owner,s));
            if(pending)value="Queued  ·  "+value;
            T(x,344,146,19,value,15,tone[c],true);
            var lines=faceRules[s.card.Skill(c)];
            for(int j=0;j<lines.Length;j++)T(x,366+17*j,146,18,lines[j],14,Ink);
            if(pinned&&owner==me&&!sealedSpell&&!locked)
                Tap(x-9,225,164,213,()=>ReturnBook(s,true));
        }
        if(!pinned)return;
        if(count>2){
            int pages=(count+1)/2;
            Button(49,490,145,49,"Previous",()=>spread=(spread+pages-1)%pages);
            Button(206,490,145,49,"Next",()=>spread=(spread+1)%pages);
        }
        if(locked)T(40,575,320,50,"Locked this turn",18,Paper,true);
        else if(owner==me){
            Button(123,585,154,50,"Power",()=>ReturnBook(null,true),true,18);
            Picture("bolt0",145,598,19,24);
        }
    }
}
}

namespace Tome {
public abstract partial class GameScreen {
    // -bookmarkCheck only. Independent fixtures keep saved cards, deck,
    // current match, and the production random sequence untouched.
    static class BookmarkSamples {
        public static readonly Card[] Pages={
            new Card("Eclipse","void-space",0,0,14){colourless=true},
            new Card("Fireball","meteor-shower",0,5),
            new Card("Kindling","burning-branch",1,2,6),
            new Card("Frostbind","hailstorm",2,2,4),
            new Card("Frost-Ember Twin","frost-burn",0,3,5,"",1,2,4),
            new Card("Frostfire Bolt","frostfire-bolt",0,3,5,"",2,4),
            new Card("Soothing Rain","sacred-pool",1,2,7,"",2,3,17),
            new Card("Star Chart","purple-orb",0,3,5,"",1,2,7){third=2,thirdPower=1,thirdEffect=12}
        };
        // Reuse the same art in hand size with colour profiles in reverse
        // order. The centre sample previews red on a blue-primary card.
        public static readonly Card[] Fan={
            new Card("Frost-Ember Twin","frost-burn",1,2,4,"",0,3,5),
            new Card("Frostfire Bolt","frostfire-bolt",2,4,0,"",0,3,5),
            new Card("Star Chart","purple-orb",2,1,12,"",1,2,7){third=0,thirdPower=3,thirdEffect=5}
        };
    }

    // Gallery only. Return the active match's original step for restoration.
    public int QuestSample(int step){
        if(step<0||step>=3)throw new System.ArgumentOutOfRangeException(nameof(step));
        int previous=me.step;
        me.step=step;
        return previous;
    }

    public Card DragSample(int school,Card restore=null){
        ResetHand();
        Card original=me.hand[0].card;
        me.hand[0].card=restore??BookmarkSamples.Pages[school==1?2:5];
        if(restore==null){
            Grab(Centre(0),RestY(0));
            DragTo(SlotX(school),SlotY(school));
        }
        return original;
    }

    public void BookmarkStudy(){
        Picture("playmat",0,-Inset,400,CanvasHeight);
        for(int i=0;i<BookmarkSamples.Pages.Length;i++){
            int x=(i<6?14:78)+126*(i%3);
            Tile(BookmarkSamples.Pages[i],x,19+201*(i/3),120,186,false);
        }
        for(int i=0;i<BookmarkSamples.Fan.Length;i++){
            int side=i-1,cx=200+side*74,cy=705+side*side*8;
            Rotate(7*side,cx,cy);
            Tile(BookmarkSamples.Fan[i],cx-49,cy-67,98,134,false,i==1?0:-1);
            Rotate(-7*side,cx,cy);
        }
    }
}
}

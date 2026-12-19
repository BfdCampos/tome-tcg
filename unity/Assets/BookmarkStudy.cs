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

    Match priorMatch;
    Move priorPlay,priorEnemy;
    public void ChoiceSample(){
        priorMatch=game;
        priorPlay=play;
        priorEnemy=enemy;
        game=new Match(new Library(),43);
        game.Open(me,0,System.Array.Empty<Spell>());
        game.Open(pip,0,System.Array.Empty<Spell>());
        me.hand[0]=new Spell{card=BookmarkSamples.Pages[1].Copy()};
        play=new Move();
        enemy=new Move{colour=1};
        ResetHand();
    }
    public void GaleSample(){
        ChoiceSample();
        var card=pip.hand[0]=new Spell{card=Card.Starter().Find(c=>c.name=="Gale")};
        play=new Move{colour=0,into=0,prepare=me.hand[0],cast=me.hand[0]};
        enemy=new Move{colour=2,into=2,prepare=card,cast=card};
        Clash();
    }
    public void LeafSample(){
        ChoiceSample();
        var cards=Card.Starter();
        foreach(int i in new[]{1,5,2,0})me.books[0].Add(new Spell{card=cards[i],colour=0});
    }
    public void FinaleSample(int outcome){
        ChoiceSample();
        me.quests.Clear();
        pip.quests.Clear();
        if(outcome>=0)pip.hp=1;
        if(outcome<=0)me.hp=1;
        play=new Move{colour=0};
        enemy=new Move{colour=outcome<0?2:outcome};
        Clash();
        SkipTurn();
    }
    public void CastSample(int school,bool hold){
        if(school<0){pointerDown=false;return;}
        if(play.colour!=school){
            var card=BookmarkSamples.Pages[1+school].Copy();
            var spell=new Spell{card=card,colour=school};
            me.books[school].Add(spell);
            play=new Move{colour=school,cast=spell};
        }
        pointerDown=hold;
    }
    // Stage a last objective and a rival's first objective in the same clash.
    public void AwardSample(bool both=false){
        priorMatch=game;
        priorPlay=play;
        priorEnemy=enemy;
        game=new Match(new Library(),43);
        game.Open(me,me.quests.IndexOf(0),System.Array.Empty<Spell>());
        game.Open(pip,pip.quests.IndexOf(1),System.Array.Empty<Spell>());
        me.step=2;
        me.wins=3;
        pip.Gain(3);
        if(both){pip.hp=17;pip.step=2;}
        var ward=me.hand[0]=new Spell{card=Card.Starter().Find(c=>c.name=="Flame Ward")};
        var rain=pip.hand[0]=new Spell{card=BookmarkSamples.Pages[6].Copy()};
        play=new Move{prepare=ward,cast=ward,colour=0,into=0};
        enemy=new Move{prepare=rain,cast=rain,colour=1,into=1};
        ResetHand();
        Clash();
    }

    public void EndAwardSample(){
        EndJournalSample();
        reward=null;
        Go("field");
    }
    public void SeedJournal(){
        if(priorMatch!=null)return;
        var library=new Library();
        library.deck[12]=17; // Include Soothing Rain in the player's deck.
        var sample=new Match(library,31415);
        var player=sample.player;
        var bot=sample.bot;
        sample.Open(player,0,System.Array.Empty<Spell>());
        sample.Open(bot,0,System.Array.Empty<Spell>());

        // Fix the draw order only. Each page comes from the seeded deck,
        // and Resolve applies the same effects and rewards as in a live duel.
        Move Learn(Mage side,string name,int colour){
            var spell=side.hand.Find(s=>s.card.name==name);
            if(spell==null){
                int index=side.deck.FindIndex(s=>s.card.name==name);
                spell=side.deck[index];
                side.deck[index]=side.hand[0];
                side.hand[0]=spell;
            }
            return new Move{prepare=spell,into=colour,cast=spell,colour=colour};
        }
        sample.Resolve(Learn(player,"Flame Ward",0),Learn(bot,"Stoneskin",1));
        sample.Resolve(Learn(player,"Soothing Rain",2),Learn(bot,"Kindling",1));
        sample.Resolve(Learn(player,"Ember Bite",0),Learn(bot,"Fireball",0));
        sample.Resolve(new Move{colour=1},Learn(bot,"Flame Ward",0));
        sample.Resolve(Learn(player,"Frostfire Bolt",2),new Move{colour=0});
        sample.Resolve(Learn(player,"Fireball",0),Learn(bot,"Last Stand",1));

        priorMatch=game;
        priorPlay=play;
        priorEnemy=enemy;
        game=sample;
        play=new Move();
        enemy=sample.Think(bot,player);
        ResetHand();
    }

    public void EndJournalSample(){
        if(priorMatch==null)return;
        game=priorMatch;
        play=priorPlay;
        enemy=priorEnemy;
        priorMatch=null;
        priorPlay=priorEnemy=null;
        ResetHand();
    }

    // Gallery only. Return the active match's original step for restoration.
    public int QuestSample(int step){
        if(step<0||step>=3)throw new System.ArgumentOutOfRangeException(nameof(step));
        int previous=me.step;
        me.step=step;
        return previous;
    }

    public int BeginDropSample(){
        int school=me.hand[0].card.FirstColour;
        Grab(Centre(0),RestY(0));
        DragTo(SlotX(school),SlotY(school));
        return school;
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

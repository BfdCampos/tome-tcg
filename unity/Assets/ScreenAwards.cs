using System;

namespace Tome {
public abstract partial class GameScreen {
    ClashRecord reward;
    float rewardAt,impactTime,rewardHiddenAt=-1;
    protected virtual void QuestCue(bool complete){}
    protected virtual void AwardOpacity(float alpha){}
    protected virtual void Ascension(float age,bool complete){}
    protected virtual void RivalAscension(float age,bool complete){}
    protected virtual void BurnScroll(int slot,float cx,float cy,float width,int quest,int step,float progress){}

    // Reveal rewards once, after the clash. Both the timer and Skip use Next.
    // A lethal hit has no next turn, so the result screen owns that cue.
    void BeginAwards(){
        if(game.history.Count==0){reward=null;rewardHiddenAt=-1;return;}
        var last=game.history[game.history.Count-1];
        if(reward==last)return;
        reward=last;
        rewardHiddenAt=-1;
        rewardAt=time;
        // Both mages can earn rewards on one hit. Play the strongest cue once
        // so that two identical fanfares never sum on the same audio source.
        if(last.player.Awarded||last.bot.Awarded)QuestCue(last.player.Completed||last.bot.Completed);
    }
    void AwardLights(float age){
        if(age>=1.8f)return;
        if(reward.player.Awarded)Ascension(age,reward.player.Completed);
        if(reward.bot.Awarded)RivalAscension(age,reward.bot.Completed);
    }
    bool RewardScroll(Mage side,Parchment roll){
        bool mine=side==me;
        if(page!="field"||reward==null||mine&&play.abandon)return false;
        var entry=mine?reward.player:reward.bot;
        if(!entry.Awarded)return false;
        float age=time-rewardAt;
        // Several tasks can pay out in the same clash. Wind the old objective
        // completely out of sight before changing the ink under the rollers.
        int end=entry.Completed?QuestBook.Get(entry.questBefore).tasks.Count:entry.stepAfter;
        int extra=end-entry.stepBefore-1;
        int index=Math.Min(extra,(int)(age/.89f));
        float local=age-index*.89f;
        if(entry.Completed&&index==extra&&local>=.83f){
            Triumph(mine?302:96,mine?315:242,age,extra*.89f,mine);
            return ReplaceScroll(side,roll,entry,local,mine);
        }
        if(local>1.48f)return false;
        float turn=RollEase(age/.21f)*(1-RollEase((local-1.1f)/.38f));
        float facing=(mine?1:-1)*(1-turn)*(1-RollEase(roll.roll*1.45f));
        float opened=turn+(1-turn)*RollEase(roll.roll);
        float close=RollEase((local-.59f)/.24f);
        float unroll=RollEase((local-.88f)/.25f);
        float reveal=opened-(1+opened)*(close-unroll);
        float strike=local<.85f?RollEase((local-.20f)/.30f):0;
        bool next=local>=.85f&&index==extra;
        int step=entry.stepBefore+index+(local>=.85f?1:0);
        float cx=roll.cx+(mine?-12:9)*turn,cy=roll.cy-4*turn;
        float w=roll.width+20*turn;
        Picture("shadow",cx-w*.48f,cy+w*.07f,w*.96f,w*.29f);
        ScrollPaper(mine?0:1,cx,cy,w,reveal,facing,next?side.Quest:entry.questBefore,
                    next?side.step:step,false,0,strike);
        RewardBurst(cx,cy,local,mine);
        if(entry.Completed)Triumph(mine?302:96,mine?315:242,age,extra*.89f,mine);
        return true;
    }

    // Roll the old sheet fully shut before consuming it. The next roll
    // enters from its owner's edge and opens only after it has landed.
    bool ReplaceScroll(Mage side,Parchment roll,SideRecord entry,float t,bool mine){
        int slot=mine?0:1;
        float dir=mine?1:-1;
        float x=roll.cx+(mine?-12:9),y=roll.cy-4,w=roll.width+20;
        if(t<1.62f){
            BurnScroll(slot,x,y,w,entry.questBefore,QuestBook.Get(entry.questBefore).tasks.Count-1,Unit((t-.90f)/.72f));
            return true;
        }
        // A previously reached turn can pay the instant this quest unlocks.
        // Show that strike too, without awarding it a second time.
        bool advanced=entry.stepAfter>0;
        float settle=advanced?3.30f:2.20f;
        if(t>=settle+.38f)return false;
        float travel=RollEase((t-1.62f)/.30f);
        float rest=RollEase((t-settle)/.38f);
        x+=dir*193*(1-travel)+(roll.cx-x)*rest;
        y+=4*rest-9*Wave(travel*3.14159f);
        w-=20*rest;
        float reveal=-1+2*RollEase((t-1.92f)/.35f);
        float strike=0;
        if(advanced){
            if(t<2.98f)strike=RollEase((t-2.30f)/.32f);
            reveal+=2*(RollEase((t-3.01f)/.28f)-RollEase((t-2.70f)/.26f));
        }
        float hover=RollEase(roll.roll);
        reveal+=(hover-1)*rest;
        Picture("shadow",x-w*.48f,y+w*.07f,w*.96f,w*.29f);
        ScrollPaper(slot,x,y,w,reveal,dir*rest*(1-RollEase(roll.roll*1.45f)),
            entry.questAfter,t<2.98f?0:entry.stepAfter,false,0,strike);
        if(advanced&&t>=2.30f)RewardBurst(x,y,t-2.30f,mine);
        return true;
    }

    void FinalAward(){
        if(reward==null)return;
        float age=time-rewardAt;
        AwardLights(age);
        RewardChanges(reward.player,true,age,true);
        RewardChanges(reward.bot,false,age,true);
        bool both=reward.player.Awarded&&reward.bot.Awarded;
        Show(reward.player,true);
        Show(reward.bot,false);
        void Show(SideRecord entry,bool mine){
            if(!entry.Awarded)return;
            int step=entry.Completed?QuestBook.Get(entry.questBefore).tasks.Count-1:entry.stepAfter-1;
            // With two scrolls, align each one with its wizard's reward figures.
            float x=mine==both?108:291;
            float width=both?116:139;
            if(entry.Completed&&age>=.83f){
                if(age<1.62f)BurnScroll(mine?0:1,x,610,width,entry.questBefore,step,Unit((age-.90f)/.72f));
            }else{
                float reveal=RollEase(age/.25f)-(entry.Completed?2*RollEase((age-.59f)/.24f):0);
                ScrollPaper(mine?0:1,x,610,width,reveal,0,entry.questBefore,step,false,0,RollEase((age-.2f)/.3f));
            }
            if(entry.Completed)Triumph(both?x:399-x,both?668:610,age,0,mine);
            RewardBurst(x,610,age,mine);
        }
    }

    // Keep damage and restoration separate. A shield can absorb a hit,
    // refill from a spell and receive a quest bonus in the same turn.
    void CombatChanges(float age){
        if(age<0||game.history.Count==0)return;
        var last=game.history[game.history.Count-1];
        Row(last.player,true,109,521);
        Row(last.bot,false,291,302);
        void Row(SideRecord side,bool mine,float x,float y){
            int shield=side.shieldAfter-side.questShield-side.shieldBefore+side.blocked;
            int power=side.powerAfter-side.questPower-side.powerBefore;
            int n=(side.lost>0?1:0)+(side.blocked>0?1:0)+(side.healed>0?1:0)
                 +(shield!=0?1:0)+(power!=0?1:0);
            if(n==0)return;
            float spacing=Math.Min(67,174f/n);
            x-=(n-1)*spacing*.5f;
            void Show(string icon,int amount,float delay){
                if(amount==0)return;
                StatChange(x,y,icon,amount,age-delay,false,spacing/67);
                x+=spacing;
            }
            Show(mine?"shield0":"shield1",-side.blocked,0);
            Show(mine?"heart0":"heart1",-side.lost,.045f);
            Show(mine?"heart0":"heart1",side.healed,.32f);
            Show(mine?"shield0":"shield1",shield,.32f);
            Show("bolt0",power,.32f);
        }
    }

    void RewardChanges(SideRecord side,bool mine,float age,bool final){
        if(age>2.4f)return;
        int power=final?side.questPower:side.powerAfter-side.powerBefore;
        int loss=final?0:side.blocked;
        int gain=final?side.questShield:side.shieldAfter-side.shieldBefore+loss;
        int n=(power!=0?1:0)+(loss!=0?1:0)+(gain!=0?1:0);
        if(n==0)return;
        // The rival has a narrow pocket beside the scroll. Stack there.
        float dx=mine||final?Math.Min(66,176f/n):0;
        float dy=dx==0?25:0;
        float x=(mine?108:final?291:198)-(n-1)*dx*.5f;
        bool compact=mine&&reward.bot.Completed;
        float y=(final?549:mine?(compact?272:245):166)-(n-1)*dy*.5f;
        void Show(string icon,int amount,float delay){
            if(amount==0)return;
            StatChange(x,y,icon,amount,age-delay,true,dx==0?.78f:n==3?.88f:1,final||compact?7:34);
            x+=dx;y+=dy;
        }
        Show(mine?"shield0":"shield1",-loss,0);
        Show("bolt0",power,.06f);
        Show(mine?"shield0":"shield1",gain,.13f);
    }

    void StatChange(float x,float y,string icon,int amount,float age,bool fleeting,float scale,float travel=34){
        if(amount==0||age<0)return;
        float rise=1-(float)Math.Pow(1-Unit(age/.64f),3);
        float fade=fleeting?RollEase((age-1.31f)/.88f):0;
        if(fade>=1)return;
        float pulse=Wave((float)Math.PI*Unit(age/.35f));
        float size=scale*(1+.15f*pulse);
        y+=fleeting?travel*(1-Unit(age/2.19f))-fade*10:17*(1-rise);
        AwardOpacity((1-fade)*RollEase(age/.085f));
        if(age<.47f){
            float r=(fleeting?48:33)*Wave((float)Math.PI*age/.47f);
            Picture("glow",x-r,y-r*.72f,r*2,r*1.44f);
        }
        float w=(Math.Abs(amount)>=10?68:55)*size;
        float h=26*size;
        Picture(icon,x-w*.5f,y-h*.5f,h*(icon=="bolt0"?.79f:1),h);
        T(x-w*.5f+h-2,y-18*size,w-h+3,36*size,Plus(amount),
          (int)Math.Round(21*size),amount>0?"105741":"802533",true);
        AwardOpacity(1);
    }

    void Triumph(float x,float y,float age,float hold,bool mine){
        float rise=RollEase(age/.22f),fade=RollEase((age-hold-1.12f)/.34f);
        if(fade>=1)return;
        y+=(mine?13:-6)*(1-rise)-9*fade;
        AwardOpacity(rise*(1-fade));
        Picture("glow",x-95,y-36,190,72);
        T(x-93,y-20,186,38,"Quest complete",mine?22:20,mine?PlayerInk:PipInk,true);
        for(int s=-1;s<=1;s+=2){
            float dx=s*62*rise;
            Box(x+Math.Min(0,dx),y+16,Math.Abs(dx),1.5f,mine?"C58D34":"9756C7",1);
            Flare(x+dx,y+16,7*(1-fade));
        }
        AwardOpacity(1);
    }

    void RewardBurst(float x,float y,float age,bool mine){
        if(age>1.35f)return;
        const int count=11;
        for(int i=0;i<count;i++){
            float t=Unit((age-.046f*(i%5))/.83f);
            if(t<=0||t>=1)continue;
            float a=2.4f*i;
            float d=53+22*(1-(1-t)*(1-t));
            float px=x+Wave(a)*d,py=y+.65f*Wave(a+1.57f)*d-23*t;
            float r=Wave(t*3.14159f)*(2+i%4);
            float angle=45+90*t;
            Rotate(angle,px,py);
            Box(px-r*.55f,py-r*.55f,1.1f*r,1.1f*r,mine?"DA8D0B":"8845C6",.5f);
            Box(px-r*.36f,py-r*.36f,.72f*r,.72f*r,mine?"FFF195":"ECD3FF",.5f);
            Rotate(-angle,px,py);
            if(i%4==0)Flare(px,py,2.2f*r);
        }
    }
}
}

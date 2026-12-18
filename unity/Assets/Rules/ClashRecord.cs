namespace Tome {
// Only match-local data. Cards are copied so a later return, re-preparation
// in another colour or library edit cannot change an earlier clash.
public sealed class SideRecord {
 public readonly Card cast,learned;
 public Card returnedPage {get;internal set;}
 public readonly int colour,into,value,attack;
 public readonly int hpBefore,powerBefore,shieldBefore;
 public readonly int questBefore,stepBefore;
 public int questAfter {get;private set;}
 public int stepAfter {get;private set;}
 public int questPower {get;private set;}
 public int questShield {get;private set;}
 // Reveal already advanced abandoned quests. Only earned rewards count here.
 public bool Completed=>questBefore>=0&&questAfter!=questBefore;
 public bool Awarded=>Completed||stepAfter>stepBefore;
 public int hpAfter {get;private set;}
 public int powerAfter {get;private set;}
 public int shieldAfter {get;private set;}
 public int lost {get;private set;}
 public int blocked {get;private set;}
 public int healed=>hpAfter-hpBefore+lost;
 readonly int lostBefore,blockedBefore;
 int powerBeforeQuest,shieldBeforeQuest;

 // Both players have revealed their choices. No damage or rewards yet.
 internal SideRecord(Mage side,Move move,int potency,int strength){
  cast=move.cast?.card.Copy();
  learned=move.prepare?.card.Copy();
  colour=move.colour;
  into=learned==null?-1:move.into;
  value=potency;
  attack=strength;
  questBefore=side.Quest;
  stepBefore=side.step;
  hpBefore=side.hp;
  powerBefore=side.power;
  shieldBefore=side.shield;
  lostBefore=side.lost;
  blockedBefore=side.absorbed;
 }
 // Damage and spell effects can both change shield before a quest pays out.
 internal void BeforeQuest(Mage side){
  powerBeforeQuest=side.power;
  shieldBeforeQuest=side.shield;
 }
 internal void Finish(Mage side){
  questAfter=side.Quest;
  stepAfter=side.step;
  hpAfter=side.hp;
  powerAfter=side.power;
  shieldAfter=side.shield;
  questPower=powerAfter-powerBeforeQuest;
  questShield=shieldAfter-shieldBeforeQuest;
  // Counters preserve the actual hit even if healing or new shield
  // replenished some of it in the same turn.
  lost=side.lost-lostBefore;
  blocked=side.absorbed-blockedBefore;
 }
}

public sealed class ClashRecord {
 public readonly int turn,result;
 public readonly SideRecord player,bot;
 public string[] events {get;private set;}
 internal ClashRecord(Match game,SideRecord player,SideRecord bot){
  turn=game.turn;
  result=game.result;
  this.player=player;
  this.bot=bot;
  Update(game);
 }
 // The recap and the journal share one entry. Refresh its final totals
 // when rewards are applied, leaving the original attack snapshots intact.
 internal void Update(Match game){
  player.Finish(game.player);
  bot.Finish(game.bot);
  events=game.events.ToArray();
 }
}
}

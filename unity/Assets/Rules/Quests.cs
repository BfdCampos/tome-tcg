using System;
using System.Collections.Generic;
using System.Linq;

namespace Tome {
// A printed objective and its payout are one definition. Gameplay and the
// parchment renderer read the same object, including non-power rewards.
public sealed class QuestTask {
 public readonly string goal;
 public readonly int power,shield;
 public readonly bool destroyTop;
 public readonly Func<Mage,Move,int,int,bool> completed;
 public string Reward=>destroyTop?"Destroy top":"+"+power+(shield>0?" & "+shield+" shield":"");
 public QuestTask(string goal,int power,Func<Mage,Move,int,int,bool> completed,int shield=0,bool destroyTop=false){
  this.goal=goal;this.power=power;this.completed=completed;
  this.shield=shield;this.destroyTop=destroyTop;
 }
}
public sealed class QuestDefinition {
 public readonly string title;
 public readonly IReadOnlyList<QuestTask> tasks;
 public QuestDefinition(string title,params QuestTask[] tasks){
  this.title=title;
  this.tasks=Array.AsReadOnly(tasks);
 }
}

public static class QuestBook {
 static readonly QuestDefinition[] all={
  new QuestDefinition("First Blood",
   new QuestTask("Win a clash",2,(p,m,result,turn)=>result==1),
   new QuestTask("Win 3 total",3,(p,m,result,turn)=>p.wins>=3),
   new QuestTask("Win with red",5,(p,m,result,turn)=>result==1&&m.colour==0)),
  new QuestDefinition("Trial by Fire",
   new QuestTask("Lose HP",2,(p,m,result,turn)=>p.lost>0),
   new QuestTask("Lose 15 HP total",3,(p,m,result,turn)=>p.lost>=15),
   new QuestTask("Reach 10 HP or less",5,(p,m,result,turn)=>p.hp<=10,shield:5)),
  new QuestDefinition("Deep Study",
   new QuestTask("Prepare a spell",2,(p,m,result,turn)=>m.prepare!=null),
   new QuestTask("3 in one tome",3,(p,m,result,turn)=>p.books.Any(b=>b.Count>=3)),
   new QuestTask("5 spells in play",0,(p,m,result,turn)=>p.All.Count()>=5,destroyTop:true)),
  new QuestDefinition("Tide Mastery",
   new QuestTask("Cast a blue spell",2,(p,m,result,turn)=>m.cast!=null&&m.colour==2),
   new QuestTask("Win with blue",3,(p,m,result,turn)=>result==1&&m.colour==2),
   new QuestTask("2 blue wins or lose 20 HP",5,(p,m,result,turn)=>p.blueWins>=2||p.lost>=20)),
  new QuestDefinition("Opening Gambit",
   new QuestTask("Reach turn 3",2,(p,m,result,turn)=>turn>=3),
   new QuestTask("Fill all colours",3,(p,m,result,turn)=>p.books.All(b=>b.Count>0)),
   new QuestTask("Reach 20 power",4,(p,m,result,turn)=>p.power>=20)),
  new QuestDefinition("Even Exchange",
   new QuestTask("Tie a clash",2,(p,m,result,turn)=>result==0),
   new QuestTask("Win a clash",3,(p,m,result,turn)=>result==1),
   new QuestTask("Win 3 total",5,(p,m,result,turn)=>p.wins>=3)),
  new QuestDefinition("The Long Study",
   new QuestTask("Reach turn 2",2,(p,m,result,turn)=>turn>=2),
   new QuestTask("Fill all colours",3,(p,m,result,turn)=>p.books.All(b=>b.Count>0)),
   new QuestTask("8 spells in play",5,(p,m,result,turn)=>p.All.Count()>=8))
 };
 public static int Count=>all.Length;
 public static readonly int MaxSteps=all.Max(q=>q.tasks.Count);
 public static QuestDefinition Get(int index)=>all[index];
}
public partial class Match {
 bool Check(Mage p,Move m,int outcome){
  if(p.Quest<0||m.abandon)return false;
  var quest=QuestBook.Get(p.Quest);
  bool destroy=false;
  while(p.step<quest.tasks.Count){
   var task=quest.tasks[p.step];
   if(!task.completed(p,m,outcome,turn))return destroy;
   events.Add((p==player?"You":"Pip")+" · "+task.goal+"   "+task.Reward);
   p.power+=task.power;
   if(task.shield>0)p.Gain(task.shield);
   destroy|=task.destroyTop;
   p.step++;
  }
  p.Advance();
  return destroy;
 }
}
}

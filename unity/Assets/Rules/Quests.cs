namespace Tome {
using System.Linq;
public partial class Match {
 public static readonly string[] Titles={"First Blood","Trial by Fire","Deep Study","Tide Mastery","Opening Gambit","Even Exchange","The Long Study"};
 public static readonly string[,] Goals={
  {"Win a clash","Win 3 total","Win with red"},
  {"Lose HP","Lose 15 HP total","Reach 10 HP or less"},
  {"Prepare a spell","3 in one tome","5 spells in play"},
  {"Cast a blue spell","Win with blue","2 blue wins or lose 20 HP"},
  {"Reach turn 3","Fill all colours","Reach 20 power"},
  {"Tie a clash","Win a clash","Win 3 total"},
  {"Reach turn 2","Fill all colours","8 spells in play"}
 };
 public static string Goal(int q,int i)=>Goals[q,i]+"   "+(i<2?"+"+(i+2):q==2?"Destroy top":q==1?"+5 & 5 shield":q==4?"+4":"+5");
 bool Check(Mage p,Move m,int outcome){
  if(p.Quest<0||m.abandon)return false;
  bool full=p.books.All(b=>b.Count>0);
  int q=p.Quest;
  while(p.step<3){
   bool done;
   switch(q*3+p.step){
    case 0:case 16:done=outcome==1;break;
    case 1:case 17:done=p.wins>=3;break;
    case 2:done=outcome==1&&m.colour==0;break;
    case 3:done=p.lost>0;break;
    case 4:done=p.lost>=15;break;
    case 5:done=p.hp<=10;break;
    case 6:done=m.prepare!=null;break;
    case 7:done=p.books.Any(b=>b.Count>=3);break;
    case 8:done=p.All.Count()>=5;break;
    case 9:done=m.cast!=null&&m.colour==2;break;
    case 10:done=outcome==1&&m.colour==2;break;
    case 11:done=p.blueWins>=2||p.lost>=20;break;
    case 12:done=turn>=3;break;
    case 13:case 19:done=full;break;
    case 14:done=p.power>=20;break;
    case 15:done=outcome==0;break;
    case 18:done=turn>=2;break;
    default:done=p.All.Count()>=8;break;
   }
   if(!done)return false;
   events.Add((p==player?"You":"Pip")+" · "+Goal(q,p.step));
   if(p.step<2)p.power+=2+p.step;
   else if(q!=2){p.power+=q==4?4:5;if(q==1)p.Gain(5);}
   p.step++;
  }
  p.Advance();return q==2;
 }
}
}

using System;
using System.Linq;
using static Tome.Card;
namespace Tome {
public abstract partial class GameScreen {
 protected bool muted;
 static float Wave(float angle)=>(float)Math.Sin(angle);
 static float Unit(float t)=>Math.Max(0,Math.Min(1,t));
 void Prepare(Spell s,int c){
  play=new Move{prepare=s,into=c};
  if(c!=0||me.redLock!=game.turn){play.cast=s;play.colour=c;}
 }

 void Pile(int x,int y,int count){
  Picture("shadow",x-14,y+21,75,53);
  for(int i=Math.Min(4,count);i>=0;i--)Picture("card-back",x+i,y+i*2,41,54);
  Box(x+6,y+13,29,29,"EB311F26",15);
  T(x,y+11,41,32,count.ToString(),18,Gold,true);
 }
 struct BeforeClash {
  public int hp,power,shield,lost,absorbed;
  public BeforeClash(Mage p){
   hp=p.hp;power=p.power;shield=p.shield;lost=p.lost;absorbed=p.absorbed;
  }
 }
 BeforeClash mineBefore,pipBefore;
 static int Meter(int before,int after,float t)=>(int)Math.Round(before+(after-before)*Unit(t));
 void Health(Mage p,int x,int y){
  bool own=p==me;
  BeforeClash before=own?mineBefore:pipBefore;
  float since=page=="clash"?time-started-StrikeAt:1;
  int hp=p.hp,shield=p.shield,power=p.power;
  if(since<.65f){
   int lowHp=before.hp-(p.lost-before.lost),lowShield=before.shield-(p.absorbed-before.absorbed);
   hp=since<.39f?Meter(before.hp,lowHp,since/.30f):Meter(lowHp,p.hp,(since-.39f)/.2f);
   shield=since<.39f?Meter(before.shield,lowShield,since/.23f):Meter(lowShield,p.shield,(since-.39f)/.2f);
   if(since<.44f)power=before.power;
  }
  string side=own?"0":"1",accent=own?"FFD260":"D7A4FF";
  Picture("shadow",x-14,y-4,196,67);
  Box(x+14,y+6,151,21,own?"925222":"4C2069",10);
  Box(x+15,y+7,149,19,"2D1A31",9);
  if(since>0&&since<.39f&&before.hp>hp)Box(x+17,y+9,146*before.hp/80f,15,"FFAD41",8);
  if(hp>0){
   float w=146*hp/80f;
   Box(x+17,y+9,w,15,own?"EA9211":"7627AF",8);
   Box(x+18,y+10,w-1,6,own?"FFDF51":"AD59EE",4);
  }
  Picture("heart"+side,x,y+1,32,31);
  T(x+39,y+5,98,22,hp+" / 80",14,own&&hp>57?"36200F":Paper);
  Box(x+41,y+26,90,21,"E32B1A2C",9);
  Picture("bolt"+side,x+44,y+25,17,22);
  T(x+61,y+25,23,22,power.ToString(),15,accent,true);
  Picture("shield"+side,x+86,y+26,18,20);
  T(x+104,y+25,23,22,shield.ToString(),15,accent,true);
 }
 void Scroll(Mage p,int x,int y,int w,int h,bool all){
  int q=p.Quest;
  Picture("shadow",x,y+12,w,h);
  Picture("scroll",x,y,w,h);
  string title=p==me&&play.abandon&&page=="field"?"Abandon queued":q<0?"Journey complete":Match.Titles[q];
  T(x+w*.12f,y+h*.18f,w*.76f,h*.18f,title,w<180?15:18,"542026",true);
  if(q>=0){
   Box(x+w*.26f,y+h*.37f,w*.48f,1,"80553020",0);
   if(!all){
    T(x+w*.12f,y+h*.39f,w*.76f,h*.17f,Match.Goal(q,p.step),13,"502114");
    T(x+w*.14f,y+h*.56f,w*.62f,h*.14f,"Pip’s quest  ·  "+(p.step+1)+"/3",11,"693D27");
   }else for(int i=0;i<3;i++){
    float row=y+h*(.395f+.13f*i);
    string col=i==p.step?"84230F":i<p.step?"866838":"4F3423";
    float line=w*(i==2?.60f:.76f);
    T(x+w*.12f,row,line,h*.13f,(i<p.step?"Done · ":i==p.step?">  ":"")+Match.Goal(q,i),w<210?13:16,col);
   }
  }
  if(page=="field")Tap(x,y,w,h,()=>Go("quests"));
 }

 void Row(Mage p){
  bool own=p==me;
  for(int i=0;i<3;i++){
   int c=i,cx=own?85+115*i:100+88*i;
   bool pending=own&&play.prepare!=null&&play.into==i;
   bool active=own&&play.colour==i;
   Spell s=active?play.cast:pending?play.prepare:p.Top(i);
   bool locked=i==0&&p.redLock==game.turn;
   int count=p.books[i].Count+(pending?1:0);
   float w=own?80:42, h=own?91:47;
   float y=own?432:15;
   if(active){y-=7+Wave(time*4)*2;Picture("glow",cx-74,y-27,148,144);}
   Picture("shadow",cx-w*.86f,y+h*.43f,w*1.74f,h*.76f);
   float lean=(i-1)*(own?6:4);
   Rotate(lean,cx,y+h*.5f);
   Picture("tome"+i,cx-w*.5f,y,w,h);
   Rotate(-lean,cx,y+h*.5f);
   if(count!=0){
    float bx=cx+w*.41f,by=y+8;
    Box(bx-11,by-11,22,22,"E8BB6E",11);
    Box(bx-10,by-10,20,20,"2D1830",10);
    T(bx-10,by-10,20,20,count.ToString(),13);
   }
   string summary=locked?"Locked":s==null?Colours[i]:s.seal==game.turn?"Sealed":
    s.dampen==game.turn?"Dampened":s.card.name+" "+Plus(s.colour<0?s.card.Value(i):game.Value(p,s));
   if(own||s!=null||locked){
    int labelY=own?514:59,lw=own?112:88;
    Picture("shadow",cx-lw*.73f,labelY-7,lw*1.46f,39);
    T(cx-lw*.5f,labelY,lw,24,summary,own?16:12,active?Gold:Paper,true);
   }
   Tap(cx-w*.65f,y-3,w*1.3f,h+19,()=>{rival=!own;book=c;Go("book");});
  }
 }
 // The spell leaves the staff at full extension. Cache both tips at launch so
 // recovering the pose does not drag the projectiles back towards the caster.
 const float LaunchAt=.82f,CollideAt=1.20f,StrikeAt=1.52f;
 float playerTipX,playerTipY,pipTipX,pipTipY;
 static readonly string[] spellEdge={"E12B0A","035642","1246CE"};
 static readonly string[] spellBody={"FF8115","24D780","00BCFF"};
 static readonly string[] spellLight={"FFF69A","E1FF63","A9FFFF"};
 static readonly string[] spellHalo={"55FF480C","553BFF87","555487FF"};

 void BattleScene(bool clash){
  Picture("arena",0,0,400,800);
  float age=time-started;
  float charge=clash?Unit(age/.65f)*Unit((LaunchAt-age)/.17f):0;
  float release=clash?Unit((age-.65f)/.17f)*Unit((1.10f-age)/.28f):0;
  float hurt=clash?Unit((age-StrikeAt+.02f)*11)*Unit((2.04f-age)*3):0;
  if(clash)Box(0,0,400,800,"30101332",0);
  for(int i=0;i<15;i++){
   float x=i*119%400+8*Wave(time+i);
   float y=413-(time*(6+i%5)+i*49)%325;
   float r=2+2*Wave(time*2+i);
   if(r>.2f)Picture("glow",x-r,y-r,r*2,r*2);
  }
  int us=play.colour<0?2:play.colour,them=clash?enemy.colour:0;
  Picture("shadow",217,239,173,49);
  Picture("shadow",4,384,185,52);
  Wizard(false,201,120,183,153,charge,release,game.result>=0?hurt:0,them,out float px,out float py);
  Wizard(true,1,255,199,166,charge,release,game.result<=0?hurt:0,us,out float hx,out float hy);
  if(clash){
   if(age<=LaunchAt||playerTipX==0){
    playerTipX=hx; playerTipY=hy; pipTipX=px; pipTipY=py;
   }
   if(age<LaunchAt){
    ChargeSpell(us,hx,hy,age);
    ChargeSpell(them,px,py,age);
   }else{
    FlySpell(us,playerTipX,playerTipY,290,210,age,game.result);
    FlySpell(them,pipTipX,pipTipY,99,339,age,-game.result);
    Impact(game.result>=0?us:them,200,251,age-CollideAt,.65f);
    if(game.result>=0)Impact(us,290,210,age-StrikeAt,game.result==0?.72f:1);
    if(game.result<=0)Impact(them,99,339,age-StrikeAt,game.result==0?.72f:1);
    if(game.result>=0)StrikeReadout(pip,pipBefore,290,210,age-StrikeAt);
    if(game.result<=0)StrikeReadout(me,mineBefore,99,339,age-StrikeAt);
   }
  }
  Health(pip,204,79);Health(me,7,201);
 }
 void StrikeReadout(Mage p,BeforeClash before,float x,float y,float t){
  int blocked=p.absorbed-before.absorbed,damage=p.lost-before.lost;
  if(blocked>0&&t>-.17f&&t<.40f){
   float r=57*Unit(1+t/.17f)*Unit((.40f-t)/.18f);
   Sphere(x,y,r,"69107CE4");
   Sphere(x,y,r*.85f,"5127DEFF");
   for(int i=0;i<24;i++){
    float degrees=i*15+time*50,a=degrees*.0174533f;
    float sx=x+r*Wave(a+1.57f),sy=y+r*Wave(a);
    Rotate(degrees,sx,sy);
    Box(sx-1.5f,sy-r*.116f,3,r*.232f,i%3==0?"FFFFFF":"92FAFF",1);
    Rotate(-degrees,sx,sy);
   }
  }
  if(t<=0)return;
  y-=10+28*(float)Math.Sqrt(Unit(t/.67f));
  Picture("shadow",x-93,y-45,186,94);
  if(blocked>0)T(x-78,y-18,156,30,"Blocked "+blocked,21,"A4FBFF",true);
  if(damage>0)T(x-78,y+(blocked>0?9:-19),156,38,"-"+damage+" HP",28,"FFE4BD",true);
 }
 void Sphere(float x,float y,float r,string colour){
  if(r>.2f)Box(x-r,y-r,2*r,2*r,colour,r);
 }
 // Fire sheds cinders, green spins veined leaves, and water throws off droplets.
 void Fragment(int c,float x,float y,float radius,float angle){
  if(radius<.6f)return;
  if(c==2){
   Sphere(x,y,radius,spellEdge[c]);
   Sphere(x,y,radius*.82f,spellBody[c]);
   Sphere(x-radius*.3f,y-radius*.3f,radius*.34f,"FFFFFF");
   return;
  }
  Rotate(angle,x,y);
  if(c==1){
   Box(x-1.6f*radius,y-.73f*radius,3.2f*radius,1.46f*radius,spellEdge[c],radius);
   Box(x-1.35f*radius,y-.6f*radius,2.7f*radius,radius,spellBody[c],radius);
   Box(x-1.25f*radius,y-.18f*radius,2.6f*radius,.35f*radius,spellLight[c],radius);
  }else{
   Box(x-2*radius,y-.55f*radius,4*radius,1.1f*radius,spellEdge[c],radius);
   Box(x-radius,y-.35f*radius,2.8f*radius,.7f*radius,spellLight[c],radius);
  }
  Rotate(-angle,x,y);
 }
 void SpellCore(int c,float x,float y,float r){
  if(r<1)return;
  Picture("glow",x-2*r,y-2*r,4*r,4*r);
  Sphere(x,y,1.45f*r,spellHalo[c]);
  Sphere(x,y,r,spellEdge[c]);
  Sphere(x,y,.89f*r,spellBody[c]);
  if(c==0){
   for(int i=0;i<4;i++){
    float ct=(time*3+i*.25f)%1;
    Sphere(x+.42f*r*Wave(i*5+time*11),y-ct*r*1.6f,(1-ct)*r*.68f,spellBody[c]);
   }
  }else if(c==1){
   Rotate(time*135,x,y);
   Box(x-.56f*r,y-.56f*r,1.12f*r,1.12f*r,spellLight[c],1);
   Rotate(-time*135,x,y);
  }else{
   Sphere(x-.34f*r,y-.42f*r,.26f*r,"FFFFFF");
  }
  Sphere(x,y,r*.56f,spellLight[c]);
  Sphere(x,y,r*.32f,"FFFFFF");
 }
 void ChargeSpell(int c,float x,float y,float age){
  float f=Unit(age/.69f);
  for(int i=0;i<9;i++){
   float t=(age*1.62f+i*.31f)%1;
   float a=i*2.4f+t*2;
   float dist=14+35*(1-t)*(1-t);
   Fragment(c,x+dist*Wave(a+1.57f),y+dist*Wave(a),f*(2.6f+2*Wave(t*3.14f)),a*57.3f+120);
  }
  SpellCore(c,x,y,f*(15+1.3f*Wave(time*32)));
 }
 void FlySpell(int c,float sx,float sy,float tx,float ty,float age,int outcome){
  if(age>StrikeAt||outcome<0&&age>CollideAt)return;
  float headX=sx,headY=sy;
  for(int i=13;i>=0;i--){
   float t=age-i*.012f;
   if(t<LaunchAt)continue;
   bool after=t>=CollideAt;
   float progress=after?(t-CollideAt)/(StrikeAt-CollideAt):(t-LaunchAt)/(CollideAt-LaunchAt);
   float bend=Wave(progress*3.14159f);
   float x=after?200+(tx-200)*progress:sx+(200-sx)*progress;
   float y=after?251+(ty-251)*progress:sy+(251-sy)*progress;
   y-=bend*(after?9:22);
   if(i==0){headX=x;headY=y;break;}
   float strength=1-i/14f;
   float ripple=Wave(i*.65f-time*21)*i;
   if(c==2)x+=ripple*.65f;
   Sphere(x,y,12*strength,spellEdge[c]);
   Sphere(x,y,10*strength,spellBody[c]);
   Sphere(x,y,6*strength,spellLight[c]);
   if(i%3==0)Fragment(c,x+ripple*2,y+i*Wave(i)*1.5f,4*strength+1.8f,time*340+i*30);
  }
  SpellCore(c,headX,headY,outcome==0&&age>CollideAt?9:14);
 }
 void Impact(int c,float x,float y,float elapsed,float scale){
  if(elapsed<0||elapsed>.63f)return;
  float t=elapsed/.63f;
  float flash=scale*Unit(1-4*t);
  if(flash>0){
   Picture("glow",x-98*flash,y-98*flash,196*flash,196*flash);
   Sphere(x,y,43*flash,spellHalo[c]);
   Sphere(x,y,24*flash,"FFFFFF");
  }
  for(int i=0;i<17;i++){
   float a=i*2.4f;
   float d=(float)Math.Sqrt(t)*(32+i%7*8)*scale;
   float fall=t*t*(c==0?-29:51);
   Fragment(c,x+Wave(a+1.57f)*d,y+Wave(a)*d+fall,6*(1-t)*scale,a*57.3f+(c==1?t*270:0));
  }
 }
 void Arena(bool clash){
  BattleScene(clash);
  if(clash){
   Picture("dark",60,9,280,61);
   string turnLabel="Turn "+(game.turn-(game.Over?0:1));
   if(time-started>=CollideAt)turnLabel=game.result==0?"Tie · both hit":game.result>0?"You win the clash":"Pip wins the clash";
   T(90,12,220,55,turnLabel,21,Gold,true);
   foreach(var m in new[]{play,enemy}){
    int x=m==play?19:213;
    Picture("shadow",x-46,517,258,212);
    Picture("tome"+m.colour,x+38,469,90,103);
    T(x,579,166,29,(m==play?"You":"Pip")+"  ·  "+Colours[m.colour],17,hue[m.colour],true);
    T(x,611,166,37,m.cast?.card.name??"Power only",20,Paper,true);
   }
   return;
  }
  int n=Math.Min(7,pip.hand.Count);
  for(int i=0;i<n;i++){
   float f=i-(n-1)/2f;
   Rotate(f*3,190,-50);
   Picture("card-back",171+f*28,-41,38,53);
   Rotate(-f*3,190,-50);
  }
  Pile(12,10,pip.deck.Count);
  Row(pip);
  Button(318,8,79,36,"Menu",()=>{back="field";Go("help");},false,13);
  Button(318,43,79,36,muted?"Unmute":"Mute",()=>muted=!muted,false,13);
  Scroll(pip,6,84,171,119,false);
  Scroll(me,202,272,193,156,true);
  Row(me);
 }
 void Field(){
  Arena(false);
  Picture("shadow",-213,569,840,441);
  Picture("shadow",-211,630,811,272);
  int start=offset*4;
  int n=Math.Min(4,me.hand.Count-start);
  for(int i=0;i<n;i++){
   var s=me.hand[i+start];bool selected=play.prepare==s;
   float d=i-(n-1)*.5f;
   int x=(int)(131+d*83),y=(int)(550+d*d*4)-(selected?14:0);
   if(selected)Picture("glow",x-21,y-16,124,147);
   Rotate(d*2,x+41,y+55);
   Tile(s.card,x,y,80,113,selected);
   Rotate(-d*2,x+41,y+55);
   Tap(x,y,81,113,()=>{if(play.prepare==s)play=new Move();else Prepare(s,s.card.colour);});
  }
  Pile(344,567,me.deck.Count);
  if(me.hand.Count==0)T(10,560,310,74,"Cast from your tomes above",18,Paper,true);
  bool multi=play.prepare!=null&&play.prepare.card.alt>=0;
  if(multi)Button(8,680,91,42,"Switch",()=>Prepare(play.prepare,play.into==play.prepare.card.alt?play.prepare.card.colour:play.prepare.card.alt));
  if(me.hand.Count>4)Button(308,679,86,43,"More "+(offset+1),()=>offset=(offset+1)%((me.hand.Count+3)/4));
  string prep=play.abandon?"Abandon quest":play.prepare==null?"Turn "+game.turn+"   ·   Red > Green > Blue > Red":"Prepare "+play.prepare.card.name+" · "+Colours[play.into];
  int left=multi?96:9,right=me.hand.Count>4?305:391;
  T(left,677,right-left,25,prep,15,Gold,true);
  T(left,702,right-left,23,play.colour<0?"Choose a page or tap a tome":play.cast==null?"Power only":Effects[play.cast.card.Skill(play.colour)],14);
  Bottom(play.colour<0?"Choose a cast":"Cast "+Colours[play.colour]+"   ·   "+(play.cast?.card.name??"Power"),me.Legal(play,game.turn)?(Action)Clash:null);
 }

 protected virtual void PlayClash(int outcome,int colour,bool blocked){}
 void Clash(){
  playerTipX=0;
  mineBefore=new BeforeClash(me);pipBefore=new BeforeClash(pip);
  delta=me.hp;botDelta=pip.hp;
  game.Resolve(play,enemy);delta=me.hp-delta;botDelta=pip.hp-botDelta;
  Go("clash");PlayClash(game.result,game.result<0?enemy.colour:play.colour,me.absorbed>mineBefore.absorbed||pip.absorbed>pipBefore.absorbed);
 }
 void Result(){
  bool over=game.Over;
  string title=over?(me.hp==pip.hp?"Draw":me.hp>0?"Victory":"Defeat"):game.result==0?"Tie · both hit":game.result>0?"Clash won":"Clash lost";
  BattleScene(false);
  Picture("dark",49,5,302,75);
  T(76,12,248,61,title,31,Gold,true);
  for(int i=0;i<2;i++){
   var m=i==0?play:enemy;int x=i==0?205:5,y=i==0?276:75;
   Picture("scroll",x,y,185,128);
   T(x+22,y+25,141,24,(i==0?"You":"Pip")+"   /   "+Colours[m.colour],16,tone[m.colour],true);
   T(x+22,y+49,141,23,m.cast?.card.name??"Power only",16,Ink,true);
   T(x+22,y+72,141,15,m.prepare==null?"No prepare":"Added "+m.prepare.card.name,12,Ink);
   T(x+28,y+84,99,19,Plus(i==0?delta:botDelta)+" HP",14,"872A16");
  }
  Picture("scroll",0,425,400,315);
  Picture("dark",105,433,190,50);
  int pages=Math.Max(1,(game.events.Count+5)/6);
  string heading="Turn "+(game.turn-(over?0:1))+(pages>1?"   ·   "+(offset+1)+"/"+pages:"");
  T(121,438,158,37,heading,20,Gold,true);
  if(offset>0)Button(7,433,98,49,"Previous",()=>offset--);
  if(offset+1<pages)Button(295,433,98,49,"More",()=>offset++);
  int row=game.events.Count<=4?528:489;
  if(game.events.Count==0)T(20,530,360,60,game.result==0?"Both spells clash":"The clash is settled",20,Paper,true);
  foreach(var e in game.events.Skip(offset*6).Take(6)){T(50,row,300,26,e,16,Ink);row+=25;}
  if(over){
   Button(16,728,174,55,"Home",()=>Go("home"));
   Button(206,728,178,55,"Rematch",Start,true);
  }else Bottom("Next turn",Next);
 }
 protected float mouseX=-1,mouseY=-1;
 int hover=-1;
 float entered;
 void HoverBook(){
  int target=-1;
  for(int i=0;i<3;i++){
   if(mouseY>=430&&mouseY<535&&Math.Abs(mouseX-85-115*i)<48)target=i;
   if(mouseY>=16&&mouseY<73&&Math.Abs(mouseX-100-88*i)<33)target=i+3;
  }
  if(target!=hover){entered=time;hover=target;}
  if(target<0||time-entered<.33f)return;
  int c=target%3;
  var p=target>=3?pip:me;
  int y=target>=3?89:177;
  Picture("shadow",-26,y,452,252);
  Picture("open"+c,6,y,388,238);
  T(31,y+24,155,31,Colours[c]+" tome",19,tone[c],true);
  T(32,y+61,154,24,"Tap to open",15,Ink);
  Picture("tome"+c,78,y+94,67,81);
  var spells=p.books[c].AsEnumerable().Reverse().ToList();
  if(p==me&&play.prepare!=null&&play.into==c)spells.Insert(0,play.prepare);
  if(spells.Count==0)T(211,y+90,140,30,"Empty",17,Ink,true);
  for(int i=0;i<Math.Min(5,spells.Count);i++)T(209,y+69+i*24,146,23,spells[i].card.name,14,Ink,true);
 }
 void Book(){
  Mage p=rival?pip:me;
  Picture("arena",0,0,400,800);Box(0,0,400,800,"99171425",0);
  Header((rival?"Pip’s ":"Your ")+Colours[book]+" tome","field");
  var list=p.books[book].ToList();
  if(!rival&&play.prepare!=null&&play.into==book)list.Add(play.prepare);
  list.Reverse();
  bool locked=book==0&&p.redLock==game.turn;
  T(8,80,384,36,locked?"Locked this turn":rival?"Spells in play":"Tap a page to choose your cast",17,Paper);
  float f=Unit((time-started)*6);
  Picture("open"+book,6+(1-f)*144,150,388-(1-f)*288,360);
  if(f<1)return;
  if(list.Count==0){
   T(33,238,150,45,"Empty tome",20,Ink,true);
   T(210,271,146,28,rival?"No spells":"Prepare a page",15,Ink);
   T(210,299,146,28,rival?"in play":"from your hand",15,Ink);
  }
  for(int i=0;i<2&&i+offset*2<list.Count;i++){
   var s=list[i+offset*2];int x=i==0?36:209;
   Picture(s.card.art,x+31,221,85,86);
   string tag=s.seal==game.turn?"Sealed":s.dampen==game.turn?"Dampened":Plus(s.colour<0?s.card.Value(book):game.Value(p,s));
   T(x,313,146,27,s.card.name,17,Ink,true);
   T(x,343,146,24,(i+offset==0?"Top · ":"")+tag,16,tone[book]);
   var desc=Effects[s.card.Skill(book)];
   int at=desc.Length>20?desc.LastIndexOf(' ',20):-1;
   T(x,376,146,23,at<0?desc:desc.Substring(0,at),14,Ink);
   if(at>=0)T(x,399,146,23,desc.Substring(at+1),14,Ink);
   if(!rival&&!locked&&s.seal!=game.turn)Tap(x,190,146,270,()=>Cast(s));
  }
  if(list.Count>2)Button(65,536,270,60,"Turn page  "+(offset+1)+" / "+((list.Count+1)/2),()=>offset=(offset+1)%((list.Count+1)/2));
  if(!rival&&!locked)Bottom("Cast "+Colours[book]+" with power only",()=>Cast(null));
 }
 void Cast(Spell s){play.cast=s;play.colour=book;Go("field");}
 void Quests(){
  Picture("arena",0,0,400,800);Box(0,0,400,800,"99171425",0);
  Header("Quest journey","field");
  int y=82;
  foreach(var p in new[]{me,pip}){
   T(5,y,390,40,(p==me?"You":"Pip")+"   /   "+(p.Quest<0?"Complete":Match.Titles[p.Quest]),21,p==me?Gold:"E5BBFF",true);
   if(p.Quest>=0)for(int i=0;i<3;i++)T(10,y+49+i*37,380,34,(p.step>i?"Done   ":p.step==i?"Now   ":"")+Match.Goal(p.Quest,i),16,i==p.step?(p==me?Gold:"DBADFF"):Dim);
   y+=192;
  }
  T(5,485,390,32,"Abandoning uses this turn’s prepare.",15,Dim);
  if(me.Quest>=0)Button(18,527,364,53,play.abandon?"Keep quest":"Abandon on next cast",()=>{
   play=new Move{abandon=!play.abandon};Go("field");
  });
  Button(18,642,364,48,"Concede and leave duel",()=>Go("home"));
  Bottom("Return to duel",()=>Go("field"));
 }
}
}

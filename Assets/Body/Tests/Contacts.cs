using NUnit.Framework;
namespace Body.Tests
{
    public class Contacts
    {
        Contact c; Target f; float distance; int deaths;
        [SetUp] public void Reset() {
            deaths=0; distance=1.8f; f=new Target{hp=3};
            c=new Contact { Reach=(v,d)=>distance<=d, Pick=(d,open)=>distance<=d?f:null,
                Break=(v,r,id)=>deaths++ };
            c.Hurt(); c.Advance(250);
        }
        void Edge(Command action,int ms=0)=>c.Edge(action,250+ms);
        void Dispute(){f.Stagger(250); Edge(Command.Grasp); Edge(Command.Hunger);}
        [Test] public void NoAutoStun(){Edge(Command.Grasp);Edge(Command.Finish);c.Advance(420);Edge(Command.Release,180);Assert.IsFalse(f.Open(430));Assert.IsTrue(f.Alive);}
        [Test] public void OneSnap(){Edge(Command.Grasp);Edge(Command.Hunger);c.Advance(650);Assert.IsTrue(f.Open(650)&&!c.Dispute&&f.Alive);}
        [TestCase(499,true)] [TestCase(500,false)] public void Counter(int ms,bool good){f.Stagger(250,500);Edge(Command.Finish,ms);c.Advance(1200);Assert.AreEqual(good,!f.Alive);Assert.AreEqual(good?4:3,c.life);}
        [TestCase(230,"short")] [TestCase(250,"H04")] public void Heavy(int ms,string pose){c.still=true;f.Stagger(250);Edge(Command.Finish);Assert.IsTrue(c.Locked);Edge(Command.Lift,ms);Assert.AreEqual(pose,c.pose);c.Advance(1300);Assert.AreEqual(4,c.life);}
        [TestCase(30,399,true)] [TestCase(60,399,true)] [TestCase(144,399,true)]
        [TestCase(30,400,false)] [TestCase(60,400,false)] [TestCase(144,400,false)]
        [TestCase(30,500,false)] [TestCase(60,500,false)] [TestCase(144,500,false)]
        [TestCase(60,250,true)] [TestCase(60,500,true,true)]
        public void Boundary(int fps,int ms,bool win,bool extended=false){
            c.extended=extended;Dispute();Edge(Command.Release,100);
            bool sent=false;
            for(int i=1;i<=fps;i++){
                int t=i*1000/fps;
                if(t<100) continue;
                if(!sent && t>=ms){Edge(Command.Finish,ms);sent=true;}
                c.Advance(250+t);
            }
            Assert.AreEqual(win?Path.Reclaim:Path.Concede,c.last);
            Assert.AreEqual(win?4:3,c.life);Assert.AreEqual(1,deaths);
        }
        [TestCase(3,true)] [TestCase(4.36f,false)] public void Reach(float d,bool held){
            Dispute();distance=d;Edge(Command.Finish,200);c.Advance(900);
            Assert.AreEqual(held,!f.Alive);Assert.AreEqual(3,c.life);
        }
        [TestCase(399,false)] [TestCase(410,true)] public void Cancel(int t,bool dead){
            Dispute();Edge(Command.Evade,t);c.Advance(1100);Assert.AreEqual(dead,!f.Alive);Assert.AreEqual(dead?1:0,deaths);
        }
        [Test] public void OtherDeath(){Dispute();f.hp=0;c.Advance(770);Assert.AreEqual(0,deaths);Assert.IsNull(c.grip);}
        [TestCase(0,2400,3)] [TestCase(1,0,3)] [TestCase(3,0,0)] public void Health(int hits,int delay,int final){
            for(int i=0;i<hits;i++)c.Hurt();
            f.Stagger(250+delay);Edge(Command.Finish,delay);c.Advance(3400);Assert.AreEqual(final,c.life);
        }
        [TestCase("H01")] [TestCase("L06")] [TestCase("R01")] [TestCase("R05")] [TestCase("T04")]
        public void Pose(string id){
            c.sliding=id=="T04"||id=="R05";c.sprint=f.wall=true;f.Stagger(250,950,id=="R05");
            if(id=="T04")Dispute();
            if(id=="L06")Edge(Command.Grasp);
            Edge(id=="R01"?Command.Hunger:Command.Finish,100);
            Assert.AreEqual(id,c.pose); c.Advance(1300);Assert.AreEqual(1,deaths);
        }
        [TestCase("H02")] [TestCase("H03")] [TestCase("H07")] [TestCase("L01")]
        [TestCase("L03")] [TestCase("R03")] [TestCase("R06")] [TestCase("T06")]
        public void FollowThrough(string id){
            var other=new Target{hp=3};c.Neighbour=_=>other;
            c.still=id=="L03" || id=="H02" || id=="H07";
            c.airborne=id=="H07";c.retreat=id=="R06";
            c.sliding=id=="H03";c.sprint=c.sliding || id=="L01";
            f.Stagger(250,950,id=="R06");f.kneeling=id=="R03";f.counter=id=="H02";
            if(id=="T06")Dispute();
            if(id.StartsWith("L"))Edge(Command.Grasp);
            Edge(id=="R03"?Command.Hunger:Command.Finish,100);
            Assert.AreEqual(id,c.pose);
            Assert.AreSame(id=="T06"?other:null,c.second);
            c.Advance(c.split-1);Assert.IsTrue(f.Alive);
            c.Advance(c.split);Assert.AreEqual(1,deaths);
            Assert.AreEqual(id=="R03"?3:4,c.life);
            c.Advance(c.end);Assert.IsNull(c.second);Assert.IsNull(c.focus);Assert.AreEqual(3,other.hp);
        }
        [TestCase(30)] [TestCase(60)] [TestCase(144)] [TestCase(2)]
        public void SevenDistinctClicks(int fps){
            int ticks=0;
            c.Signal=(s,t)=>{if(s=="plate")ticks++;};
            f.Stagger(250);f.kneeling=true;Edge(Command.Hunger);
            for(int i=1;i<=fps;i++)c.Advance(250+i*1000/fps);
            Assert.AreEqual(7,ticks);Assert.AreEqual(1,deaths);
        }
        [Test] public void DodgeCancelsPendingClicks(){
            int ticks=0;c.Signal=(s,t)=>{if(s=="plate")ticks++;};
            f.Stagger(250);f.kneeling=true;Edge(Command.Hunger);
            Edge(Command.Evade,190);c.Advance(1200);
            Assert.AreEqual(3,ticks);Assert.AreEqual(0,deaths);
        }
        [Test] public void CounterDoesNotSurviveFreshHit(){
            f.Stagger(250,500);f.counter=true;
            f.Stagger(430);Edge(Command.Finish,200);Assert.AreEqual("short",c.pose);
        }
        [Test] public void SlideOverridesThrow(){
            c.Neighbour=_=>new Target{hp=3};Dispute();c.sliding=true;
            Edge(Command.Finish,123);Assert.IsNull(c.second);Assert.AreEqual("T04",c.pose);
        }
        [Test] public void SlideNeedsClearanceAndOpening(){
            c.sliding=true;f.slideRoom=false;Edge(Command.Finish);Assert.IsFalse(c.Locked);
            f.Stagger(260);c.Advance(265);Assert.AreEqual("short",c.pose);
        }
        [Test] public void DamagedVictimCannotThrow(){
            f.intact=false;c.Neighbour=_=>new Target{hp=3};Dispute();Edge(Command.Finish,123);
            Assert.IsNull(c.second);Assert.AreEqual("short",c.pose);
        }
        [Test] public void CooldownAndHeavy(){
            f.heavy=true;Edge(Command.Grasp);Assert.IsNull(c.grip);
            Edge(Command.Grasp,459);Assert.IsNull(c.grip);
            Edge(Command.Grasp,460);Assert.AreSame(f,c.grip);
            c.Advance(2060);Assert.IsNull(c.grip);Assert.IsFalse(f.Open(2060));
        }
        [Test] public void BufferCannotSteal(){
            Edge(Command.Finish);f.Stagger(251);Edge(Command.Grasp,1);
            // Buffered personal action may have triggered before G. It cannot count as a reclaim.
            Assert.AreNotEqual(Path.Reclaim,c.route);
        }
        [Test] public void ContestOutlivesStunAndGrip(){
            Edge(Command.Grasp); f.Stagger(1510,65); Edge(Command.Hunger,1300);
            c.Advance(1950);Assert.AreEqual(Path.Concede,c.last);Assert.AreEqual(1,deaths);
        }
        [Test] public void LostSight(){
            Dispute();c.Reach=(x,y)=>false;c.Advance(340);c.Advance(820);
            Assert.AreEqual(Path.None,c.last);Assert.IsTrue(f.Alive);Assert.AreEqual(0,deaths);
        }
        [Test] public void ReactionsAreNotRewards(){
            for(int i=0;i<3;i++){
                f=new Target{hp=3};long time=250+i*1200;f.Stagger(time);
                c.Edge(Command.Grasp,time);c.Edge(Command.Hunger,time);c.Advance(time+750);
                if(i==1){Assert.AreEqual(Path.Concede,c.response);c.response=Path.None;}
            }
            Assert.IsTrue(c.furious);Assert.AreEqual(Path.None,c.response);
            Assert.AreEqual(3,c.stolen);Assert.AreEqual(3,c.life);
            f=new Target{hp=3};f.Stagger(4000);
            c.Edge(Command.Grasp,4000);c.Edge(Command.Hunger,4000);c.Edge(Command.Finish,4200);
            c.Advance(4500);Assert.AreEqual(Path.Reclaim,c.last);Assert.IsFalse(c.furious);
            Assert.AreEqual(Path.Concede,c.oldest);
        }
        [TestCase(400)] [TestCase(412)] [TestCase(430)] [TestCase(750)]
        public void RecoveryStartsAtBreakNotRenderFrame(int renderedAt){
            Dispute();c.Advance(250+renderedAt);
            Assert.AreEqual(250+400+460,c.leftReady);
        }
        [Test] public void CancelBeforeBreakReleasesBoth(){
            Dispute();Edge(Command.Finish,250);Edge(Command.Evade,410);c.Advance(990);
            Assert.IsTrue(f.Alive);Assert.AreEqual(3,c.life);Assert.AreEqual(0,deaths);
        }
        [Test] public void DamageFromOtherSource(){
            Dispute();f.hp=0;c.Advance(310);Assert.IsNull(c.grip);Assert.IsNull(c.focus);
        }
        [Test] public void MiddleCueIsScaled(){
            c.extended=true;long middle=0;c.Signal=(s,t)=>{if(s=="middle")middle=c.now;};
            Dispute();c.Advance(574);Assert.AreEqual(0,middle);c.Advance(575);
            Assert.AreEqual(575,middle);c.Advance(900);Assert.AreEqual(1,deaths);
        }
    }
}

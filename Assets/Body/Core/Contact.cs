using System;
using System.Collections.Generic;
namespace Body
{
    public enum Path { None, Solo, Left, Hunger, Assisted, Concede, Reclaim }
    public enum Command { Grasp, Release, Hunger, Finish, Lift, Evade }
    public sealed class Target
    {
        public int id, hp;
        public bool heavy, resisted, byHunger, wall, slideRoom=true, intact=true;
        public long until;
        public bool counter, kneeling;
        public bool Alive => hp>0;
        public bool Open(long t) => Alive && t<until;
        public void Stagger(long t, int ms=950, bool hunger=false) { until=t+ms; byHunger=hunger; counter=kneeling=false; }
    }

    // One monotonic, pause-adjusted clock, in milliseconds. Resolve all earlier
    // milestones *before* a new edge, including a tie at the contest deadline.
    public sealed class Contact
    {
        public readonly Dictionary<string,Cue> cues = new Dictionary<string,Cue>();
        public Func<Target,float,bool> Reach;
        public Func<Target,Target> Neighbour;
        public Func<float,bool,Target> Pick;
        public Action<string,Target> Signal;
        public Action<Target,Path,string> Break;
        public int life=4, attempt, serial, input, stolen;
        public long now, wound, leftReady, rightReady, grabbedUntil, start, split, end, touch;
        public Target grip, focus, second;
        public Path route, last, prior, oldest, response;
        public string pose="", fallback="";
        public bool extended, sliding, sprint, still, furious, airborne, retreat;
        public int clicks {get; private set;}
        public bool Locked => focus!=null && !resolved;
        public bool Dispute => Locked && route==Path.Concede;
        public bool HandsFree => !Locked || route==Path.Concede || route==Path.Hunger;
        public bool waiting {get; private set;}
        bool resolved, middle, touched, pressed;
        long buffer=-1, late=-1, armAt, reactionExpiry;
        public float Progress => (float)(now-start)/Math.Max(1,split-start);
        public float Weight => Math.Min(1f,(float)(now-start)/Math.Max(1,touch-start))*
            (1-Math.Clamp((float)(now-split)/Math.Max(1,end-split),0f,1f));
        public void Hurt() {
            if(life<=0) return;
            life--; wound=life>0?now+2200:0;
            if(life==0) Cancel();
        }
        void Drop(long? at=null) {
            if(grip==null) return;
            Signal?.Invoke("drop",grip);
            grip=null; leftReady=(at??now)+460;
        }
        void Clear() {
            focus=second=null; clicks=0; route=Path.None; pose=""; waiting=resolved=middle=touched=false;
        }
        public void Cancel() {
            Drop(); Clear(); buffer=-1; pressed=false;
        }
        public void Advance(long t) {
            if(t<now) t=now;
            now=t;
            if(response!=Path.None && now>reactionExpiry) response=Path.None;
            if(grip!=null && (!grip.Alive || !Reach(grip,4.35f))) {
                if(grip==focus) Cancel(); else Drop();
            }
            if(grip!=null && grip!=focus && now>=grabbedUntil) Drop(grabbedUntil);
            if(Locked && (!focus.Alive || !Reach(focus,4.35f))) Cancel();
            if(waiting && now>=armAt) Select("H04",armAt);
            if(Locked && !waiting) {
                if(!touched && now>=touch) { touched=true; Signal?.Invoke("contact",focus); }
                // Catch up even when several teeth close in a single frame.
                if(pose=="R03")while(clicks<7 && (now-touch)*6 >= clicks*(split-touch)){
                    clicks++; Signal?.Invoke("plate",focus);
                }
                if(Dispute && !middle && now>=start+(split-start)/2) {
                    middle=true; Signal?.Invoke("middle",focus);
                }
                if(now>=split) Commit();
            }
            if(resolved && now>=end) Clear();
            if(buffer>=now && !Locked) Finish(false);
        }
        void Commit() {
            if(life<=0 || !focus.Alive) { Cancel(); return; }
            resolved=true;
            if(route==Path.Concede) late=split+120;
            focus.hp=0;
            if(route==Path.Concede || route==Path.Hunger) stolen++;
            else {
                if(split<wound) life=Math.Min(4,life+1);
                wound=0;
            }
            oldest=prior; prior=last; last=route;
            if(route==Path.Reclaim || (last==prior && prior!=oldest)) {
                response=route; reactionExpiry=split+8000;
                if(route==Path.Concede) furious=true;
            }
            Break?.Invoke(focus,route,pose);
            if(route==Path.Reclaim) furious=false;
            if(grip==focus) Drop(split);
        }
        public void Edge(Command action,long time) {
            Advance(time); input++;
            if(life<=0) return;
            switch(action) {
                case Command.Evade: Cancel(); break;
                case Command.Grasp:
                    if(grip!=null || now<leftReady || Locked) return;
                    var victim=Pick(3.8f,false);
                    if(victim==null) return;
                    if(victim.heavy && !victim.resisted && !victim.Open(now)) {
                        victim.resisted=true; leftReady=now+460; Signal?.Invoke("resist",victim); return;
                    }
                    grip=victim; grabbedUntil=now+1350; Signal?.Invoke("hold",grip); break;
                case Command.Release: if(grip!=focus) Drop(); break;
                case Command.Hunger:
                    if(now<rightReady || Locked) return;
                    var f=grip??Pick(3.8f,false);
                    if(f==null || !Reach(f,grip==null?3.8f:4.35f)) return;
                    rightReady=now+740;
                    if(!f.Open(now)) {
                        f.Stagger(now,950,true); Signal?.Invoke("snap",f); return;
                    }
                    buffer=-1; focus=f;
                    route=f==grip?Path.Concede:Path.Hunger;
                    Select(f==grip?"D01":f.kneeling?"R03":"R01",now);
                    break;
                case Command.Finish: pressed=true; Finish(true); break;
                case Command.Lift:
                    pressed=false;
                    if(waiting) Select("short",now);
                    break;
            }
        }
        void Finish(bool fresh) {
            if(now<=late) return;
            if(Dispute) {
                if(!fresh || !Reach(focus,2.42f)) return;
                route=Path.Reclaim;
                if(!sliding && focus.intact)second=Neighbour?.Invoke(focus);
                Select(sliding && focus.slideRoom?"T04":second!=null?"T06":"T01",now);
                return;
            }
            if(Locked) return;
            var f=grip!=null && grip.Open(now) && Reach(grip,2.42f)?grip:Pick(2.42f,true);
            if(f==null || !f.Open(now)) { if(fresh) buffer=now+120; return; }
            buffer=-1; focus=f; resolved=false; second=null;
            route=f==grip?Path.Left:f.byHunger?Path.Assisted:Path.Solo;
            if(route==Path.Solo && still && pressed && !f.counter && !airborne && !sliding) {
                waiting=true; start=now; armAt=now+240; touch=split=armAt; end=armAt+100;
                pose="reserve"; Signal?.Invoke("reserve",focus); return;
            }
            string id=route switch {
                Path.Left => f.wall?"L06":sprint?"L01":still?"L03":"brace",
                Path.Assisted => sliding && f.slideRoom?"R05":retreat?"R06":"lift",
                _ => f.counter?"H02":sliding?(f.slideRoom?"H03":"short"):airborne?"H07":sprint?"H01":"short"
            };
            Select(id,now);
        }
        void Select(string id,long at) {
            fallback="";
            if(!focus.intact && id!="D01") { id="short"; fallback="Повреждён сегмент"; }
            else if(id=="brace" || id=="lift" || id=="short") fallback="Базовый контакт";
            pose=id; serial++; start=at;
            clicks=0;
            if(id!="T06")second=null;
            var timing=cues.TryGetValue(id,out var cue)?cue.Timing:Cue.DefaultTiming(id);
            int a=timing.x, b=timing.y, c=timing.z;
            if(c<=0){a=60;b=155;c=300;}
            if(id=="D01") { int window=extended?650:400; c+=window-b; b=window; }
            touch=at+a; split=at+b; end=at+c;
            waiting=middle=resolved=touched=false;
            Signal?.Invoke("begin",focus);
        }
    }
}

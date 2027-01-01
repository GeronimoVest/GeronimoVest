using System;
using System.Threading;

partial class Bridge {
    // Only a shot event may start recoil. Controller state merely disambiguates its side.
    sealed class TriggerState {
        public long edge=-10000, seen=-10000, released=-10000;
        public bool down;
        public bool Fresh(long t){return down && t-seen<=320;}
        public bool Recent(long t){return Fresh(t)||t-released<=115;}
        public void Set(string verb,long t){
            if(verb=="UP"){if(Fresh(t))released=t;down=false;return;}
            if(!Fresh(t)||verb=="DOWN")edge=t;
            down=true;seen=t;
        }
    }
    static readonly object triggerLock=new object();
    static TriggerState lt=new TriggerState(),rt=new TriggerState();
    static volatile string route="Awaiting shot";
    static long recoilAt=-10000;
    static bool gl,gr;
    static long leftGripAt,rightGripAt,lastGripChange=-10000;
    static bool Supporting(string side,long t){
        lock(triggerLock){
            bool left=gl && t-leftGripAt<=1150, right=gr && t-rightGripAt<=1150;
            if(lt.Fresh(t)&&rt.Fresh(t))return false;
            return side=="L"?right&&(left||lt.Recent(t)):side=="R"&&left&&(right||rt.Recent(t));
        }
    }
    static void ResetHands(){
        lock(triggerLock){lt=new TriggerState();rt=new TriggerState();gl=gr=false;lastGripChange=-10000;route="Awaiting shot";}
        Interlocked.Exchange(ref recoilAt,-10000);lastL=lastR=-1000;pending=false;
    }
    static void MarkShot(){Interlocked.Exchange(ref recoilAt,Now);pending=false;}
    static bool ReadHand(string s){
        if(!s.StartsWith("TVR1 TRIGGER ")&&!s.StartsWith("TVR1 GRIP "))return false;
        var a=s.Split(' ');bool trigger=a[1]=="TRIGGER";
        if(!ready||a.Length!=4||(a[2]!="L"&&a[2]!="R")||(a[3]!="DOWN"&&a[3]!="HOLD"&&a[3]!="UP"))return trigger;
        lock(triggerLock){
            if(trigger)(a[2]=="L"?lt:rt).Set(a[3],Now);
            else {
                bool pressed=a[3]!="UP";
                if(pressed!=(a[2]=="L"?gl:gr))lastGripChange=Now;
                if(a[2]=="L"){gl=pressed;leftGripAt=Now;}else{gr=pressed;rightGripAt=Now;}
            }
        }
        if(trigger&&a[3]!="HOLD")Note("OpenXR","Trigger "+a[2],a[3],Now);
        return trigger;
    }
    static string ActiveHand(long t){
        lock(triggerLock){
            bool l=lt.Recent(t),r=rt.Recent(t);
            if(l!=r)return l?"L":"R";
            if(l){
                if(lt.Fresh(t)!=rt.Fresh(t))return lt.Fresh(t)?"L":"R";
                if(Math.Abs(lt.edge-rt.edge)>15)return lt.edge>rt.edge?"L":"R";
            }
            return "U";
        }
    }
    // A process-audio shot may arrive after a quick trigger release. Use a
    // bounded extension only for an unchanged, unambiguous two-hand grip.
    static string AudioHand(long t){
        lock(triggerLock){
            string active=ActiveHand(t);
            if(active!="U"||!gl||!gr||t-leftGripAt>1150||t-rightGripAt>1150)return active;
            if(lt.Fresh(t)||rt.Fresh(t))return "U";
            bool left=lt.released>rt.released;
            TriggerState primary=left?lt:rt,other=left?rt:lt;
            if(t-primary.released>230||primary.released<lastGripChange||
               primary.edge<=other.edge+15||other.released>=primary.edge)return "U";
            return left?"L":"R";
        }
    }
    static string ResolveHand(string side,string origin){
        string mode=handMode,active=origin=="Audio"?AudioHand(Now):ActiveHand(Now);
        if(mode=="L"||mode=="R"){route="Manual "+mode;return mode;}
        // Game haptic callbacks can name the supporting hand first.
        if(active!="U"){route="Trigger "+active;return active;}
        if(side=="L"||side=="R"){route="Game "+side;return side;}
        string fallback=stockLeft?"L":"R";route="Fallback "+fallback;return fallback;
    }
    static string HandStatus(){
        lock(triggerLock){
            long t=Now;
            return "Trigger "+(lt.Fresh(t)?"L":"-")+(rt.Fresh(t)?"R":"-")+"   Grip "+(gl&&t-leftGripAt<=1150?"L":"-")+(gr&&t-rightGripAt<=1150?"R":"-")+"   "+route+"   "+weapon;
        }
    }
    static bool AcceptAudioShot(){
        return !strictShots||AudioHand(Now)!="U";
    }
    static bool SuppressRaw(){
        return Now-Interlocked.Read(ref recoilAt)<125 ||
            (!rawHandling && ((enabled && sound=="Connected") || Adapter));
    }
    static void TestHands(){
        bool was=ready;ready=true;
        foreach(string h in new[]{"L","R"}){
            ResetHands();string other=h=="L"?"R":"L";
            ReadHand("TVR1 GRIP "+other+" DOWN");
            Check(ActiveHand(Now)=="U");
            ReadHand("TVR1 TRIGGER "+h+" DOWN");
            Check(Supporting(h,Now)&&!Supporting(other,Now)&&!Supporting(h,Now+1200));
            Check(ResolveHand(other,"Game")==h && ResolveHand("U","Audio")==h);
            ReadHand("TVR1 TRIGGER "+h+" HOLD");
            Check(ActiveHand(Now+330)=="U");
            handMode=other;Check(ResolveHand("U","Audio")==other);handMode="auto";
            ReadHand("TVR1 TRIGGER "+h+" UP");
            Check(ActiveHand(Now+125)=="U"&&AudioHand(Now+117)=="U");
            ResetHands();
            ReadHand("TVR1 GRIP L DOWN");ReadHand("TVR1 GRIP R DOWN");
            ReadHand("TVR1 TRIGGER "+h+" DOWN");ReadHand("TVR1 TRIGGER "+h+" UP");
            long up=(h=="L"?lt:rt).released;
            Check(ActiveHand(up+117)=="U"&&AudioHand(up+117)==h&&AudioHand(up+230)==h);
            Check(AudioHand(up+231)=="U");
            (other=="L"?lt:rt).Set("DOWN",up+130);Check(AudioHand(up+131)==other);
            (other=="L"?lt:rt).Set("UP",up+145);
            Check(AudioHand(up+270)==other);
            lastGripChange=up+150;Check(AudioHand(up+270)=="U");
        }
        ResetHands();strictShots=true;Check(!AcceptAudioShot());strictShots=false;
        Check(ResolveHand("U","Audio")=="R");MarkShot();Check(SuppressRaw());
        ResetHands();ready=was;
    }
}

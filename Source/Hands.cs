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
    static long leftGripAt,rightGripAt;
    static bool Supporting(string side,long t){
        lock(triggerLock){
            bool left=gl && t-leftGripAt<=1150, right=gr && t-rightGripAt<=1150;
            if(lt.Fresh(t)&&rt.Fresh(t))return false;
            return side=="L"?right&&(left||lt.Recent(t)):side=="R"&&left&&(right||rt.Recent(t));
        }
    }
    static void ResetHands(){
        lock(triggerLock){lt=new TriggerState();rt=new TriggerState();gl=gr=false;route="Awaiting shot";}
        Interlocked.Exchange(ref recoilAt,-10000);lastL=lastR=-1000;pending=false;
    }
    static void MarkShot(){Interlocked.Exchange(ref recoilAt,Now);pending=false;}
    static bool ReadHand(string s){
        if(!s.StartsWith("GRV1 TRIGGER ")&&!s.StartsWith("GRV1 GRIP "))return false;
        var a=s.Split(' ');bool trigger=a[1]=="TRIGGER";
        if(!ready||a.Length!=4||(a[2]!="L"&&a[2]!="R")||(a[3]!="DOWN"&&a[3]!="HOLD"&&a[3]!="UP"))return trigger;
        lock(triggerLock){
            if(trigger)(a[2]=="L"?lt:rt).Set(a[3],Now);
            else if(a[2]=="L"){gl=a[3]!="UP";leftGripAt=Now;}else{gr=a[3]!="UP";rightGripAt=Now;}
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
    static string ResolveHand(string side,string origin){
        string mode=handMode,active=ActiveHand(Now);
        if(mode=="L"||mode=="R"){route="Manual "+mode;return mode;}
        // UE haptic callbacks can name the supporting hand first.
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
        return !strictShots||ActiveHand(Now)!="U";
    }
    static bool SuppressRaw(){
        return Now-Interlocked.Read(ref recoilAt)<125 ||
            (!rawHandling && ((enabled && sound=="Connected") || Adapter));
    }
    static void TestHands(){
        bool was=ready;ready=true;
        foreach(string h in new[]{"L","R"}){
            ResetHands();string other=h=="L"?"R":"L";
            ReadHand("GRV1 GRIP "+other+" DOWN");
            Check(ActiveHand(Now)=="U");
            ReadHand("GRV1 TRIGGER "+h+" DOWN");
            Check(Supporting(h,Now)&&!Supporting(other,Now)&&!Supporting(h,Now+1200));
            Check(ResolveHand(other,"Game")==h && ResolveHand("U","Audio")==h);
            ReadHand("GRV1 TRIGGER "+h+" HOLD");
            Check(ActiveHand(Now+330)=="U");
            handMode=other;Check(ResolveHand("U","Audio")==other);handMode="auto";
            ReadHand("GRV1 TRIGGER "+h+" UP");
            Check(ActiveHand(Now+125)=="U");
        }
        ResetHands();strictShots=true;Check(!AcceptAudioShot());strictShots=false;
        Check(ResolveHand("U","Audio")=="R");MarkShot();Check(SuppressRaw());
        ResetHands();ready=was;
    }
}

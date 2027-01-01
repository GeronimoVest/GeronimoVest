using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Threading;
using System.Collections.Generic;
partial class Bridge {
    sealed class EventLog {
        readonly string path;
        long offset;string tail="";
        public EventLog(string location){
            path=location;
            try{if(File.Exists(path))offset=new FileInfo(path).Length;}catch(IOException){}catch(UnauthorizedAccessException){}
        }
        static long Unix(){return (DateTime.UtcNow.Ticks-621355968000000000L)/10000000;}
        public void Poll(Action<string,string> accept){
            try{
                if(!File.Exists(path))return;
                using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    if(f.Length<offset){offset=0;tail="";}
                    if(f.Length==offset)return;
                    if(f.Length-offset>8192){offset=f.Length-8192;tail="";}
                    f.Position=offset;var bytes=new byte[8192];
                    int n=f.Read(bytes,0,bytes.Length);offset+=n;
                    string[] lines=(tail+Encoding.ASCII.GetString(bytes,0,n)).Split('\n');
                    tail=lines[lines.Length-1];if(tail.Length>128)tail="";
                    for(int i=0;i<lines.Length-1;i++){
                        string[] fields=lines[i].Trim().Split(' ');
                        long stamp;int serial;
                        if(fields.Length!=5||fields[0]!="TVR2"||!long.TryParse(fields[1],out stamp)||!int.TryParse(fields[2],out serial)||
                        stamp<Unix()-2||stamp>Unix()+1||Array.IndexOf(new[]{"L","R","U","FL","FR","BL","BR","F","B"},fields[4])<0)continue;
                        if(Array.IndexOf(new[]{"HOTBLAST","HOLSTER","NVG","SLIDE","RELOAD","BUMP","READY","SHOT","KICK","HIT","STOCK","BLAST","NEAR","BANG","FLASHBANG","AIM","GRAB","HOLD","DRAG","STRUGGLE","RELEASE","PICKUP","WHIZ","PISTOL","RIFLE","SHOTGUN","SMG","PRECISION","SUPPRESSED"},fields[3])>=0)accept(fields[3].ToLowerInvariant(),fields[4]);
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
        static long lastFace=-20000;
    static long shotTime=-20000,flashTime=-20000,estimated=-20000;
    static volatile int targetPid;
    static void ObserveFlash(){
        var reader=new DamageFlash();DamageFlash green=null;
        while(!stop){
            if(flashOn && game && targetPid>0 && !paused && enabled && detected && reader.Poll(targetPid))
                Interlocked.Exchange(ref flashTime,Now);
            if(faceOn&&headPresent&&detected&&!paused&&game&&targetPid>0){
                if(green==null)green=new DamageFlash();
                if(green.PollGreen(targetPid))QueueCue("nvg","U","Mirror");
            }else green=null;
            Thread.Sleep(flashOn||faceOn?50:180);
        }
    }
    static void ObserveInjury(){
        DamageFlash injury=null;SevereInjury severe=null;long priorityUntil=-1;
        while(!stop){
            if((injuryOn||rushOn)&&game&&targetPid>0&&detected&&!paused){
                if(injury==null){injury=new DamageFlash();severe=new SevereInjury();priorityUntil=-1;}
                int power=injury.PollPulse(targetPid,Now);
                long now=Now;
                bool heavy=severe.Push(injury.BilateralRed,enabled&&injuryOn?Interlocked.Read(ref bassAt):-10000,now);
                if(heavy&&injuryOn&&enabled&&game&&!paused){
                    priorityUntil=now+720;
                    QueueCue("injury","L","Severe",160);
                }else if(power>0&&now>=priorityUntil&&injuryOn&&game&&!paused)QueueCue("injury","L","Mirror",power);
                else if(injury.NearMiss&&rushOn&&game&&!paused)QueueCue("rush","L","Mirror");
            }else injury=null;
            Thread.Sleep(125);
        }
    }
    static bool Coincides(long t,long red,long shot){
        return t-red<310 && t-shot<310 && Math.Abs(red-shot)<=285;
    }
    static void Assist(){
        long t=Now;
        if(!enabled || !flashOn || !game || paused || !detected || t-estimated<700)return;
        if(Coincides(t,Interlocked.Read(ref flashTime),Interlocked.Read(ref shotTime))){
            estimated=t;
            QueueCue("hit","U","Estimate");
        }
    }
    static long lastDirect=-20000,signalAt=-20000,heard,directCount;
    static volatile string source="Waiting",lastEvent="None";
    static string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TAV","Saved","TAVVest.events");
    static bool Adapter {get{return Now-Interlocked.Read(ref lastDirect)<11000;}}
    class Effect {
        public string name,side,origin,key;public long time;public int stage,power=100;public long until,began;public int[] frame;public bool echo,travel,support,guarded;
    }
    static readonly object queueLock=new object();
    static readonly List<Effect> queued=new List<Effect>();
    static readonly Dictionary<string,long> recent=new Dictionary<string,long>();
    static readonly List<Effect> activeEffects=new List<Effect>();
    static bool Boom(string n){return n=="blast"||n=="near"||n=="bang"||n=="flashbang";}
    static string Lane(Effect e){
        if(e.name=="injury"||e.name=="rush")return "injury";
        if(e.name=="draw"||e.name=="stow")return "pack"+e.side;
        return Boom(e.name)?"blast":e.name=="shot"?"shot"+e.side:e.name=="hit"?"hit":e.name=="whiz"?"whiz":e.name=="kick"?"kick":"contact";
    }
    static int Priority(string name){
        switch(name){case "near":case "blast":case "bang":case "flashbang":return 5;case "hit":return 4;case "holster":case "kick":case "reload":case "slide":case "bump":return 3;case "shot":case "grab":case "release":case "stock":return 2;default:return 1;}
    }
    static void QueueCue(string name,string side,string origin,int power=100){
        if(paused||!detected){Note(origin,name,"Filtered: "+(paused?"paused":"no vest"),Now);return;}
        if(name=="hotblast"){name="blast";power=150;}
        bool twoHandTest=name=="support"&&origin=="Preview";
        if(twoHandTest){name="rifle";side=handMode=="auto"?(stockLeft?"L":"R"):handMode;}
        bool firing=Gun(name)||name=="shot";
        if(firing&&origin!="Preview")side=ResolveHand(side,origin);
        bool supported=twoHandTest||(firing&&origin!="Preview"&&Supporting(side,Now));
        lock(queueLock){
            if(queued.Count>=16){var old=queued[0];Note(old.origin,old.name,"Filtered: overflow",old.time);queued.RemoveAt(0);}
            queued.Add(new Effect{support=supported,power=power,key=Gun(name)&&weapon!="auto"&&origin!="Preview"?weapon:Key(name),name=Gun(name)?"shot":name,side=side,time=Now,origin=origin});
        }
    }
    static void ReceiveDirect(string name,string side){
        Interlocked.Exchange(ref lastDirect,Now);
        if(name=="ready")return;
        Interlocked.Increment(ref directCount);
        QueueCue(name,side,"Game");
    }
    static void ClearEffects(){
        lock(queueLock)queued.Clear();
        activeEffects.Clear();recent.Clear();pending=false;shotTime=flashTime=-20000;
    }
    static int[] Pattern(string name,int stage,string side,int p){
        int[] frame=new int[40];
        if(name=="blast"||name=="near"){
            if(name=="near")p=Math.Max(1,p/2);
            for(int panel=0;panel<=20;panel+=20)for(int c=0;c<4;c++){
                int i=panel+(4-stage)*4+c;
                frame[i]=p;
                if(stage>0)frame[i+4]=p/3;
            }
        }else if(name=="hit"){
            int front=side.StartsWith("B")?20:0;
            bool sideKnown=side.EndsWith("L")||side.EndsWith("R");
            int first=sideKnown?((side.EndsWith("L")^flip)?0:2):9;
            foreach(int i in new[]{first,first+1,first+4,first+5}){
                frame[front+i]=p;
                if(stage==1)frame[20-front+i]=p*85/100;
            }
        }else if(name=="recoil"){
            bool leftSide=side=="U"?stockLeft:side=="L";
            return leftSide?Mix(p,0):Mix(0,p);
        }else if(name=="kick"){
            for(int i=8;i<=15;i++)frame[i]=(i%4==1||i%4==2)?p:p/2;
        }else if(name=="stock"||name=="optic"){
            if(name=="optic")p/=2;
            int c=((side=="U"?stockLeft:side=="L")^flip)?0:2;
            foreach(int i in new[]{0,1,4,5})frame[i+c]=p;
        }else{
            foreach(int i in new[]{5,6,9,10})frame[i+20*stage]=p;
        }
        return frame;
    }
    // Send one composite frame up to the earliest stage boundary. A fresh
    // shot can update either shoulder without waiting for the blast tail.
    static int[] Composite(List<Effect> voices){
        var output=new int[40];
        foreach(var e in voices)for(int i=0;i<40;i++)
            output[i]=Math.Min(85,Math.Max(output[i],e.frame[i]));
        return output;
    }
    // Use accepted events only. The audio mix cannot prove a grenade was absent.
    static bool GuardBlast(Effect e){
        if(!burstGuard||!dynamicBlast||e.origin!="Audio"||e.name!="blast"||e.power>110)return false;
        long kick,last,previous;
        return (recent.TryGetValue("kick",out kick)&&e.time>=kick&&e.time-kick<=200)||
            (recent.TryGetValue("lastFire",out last)&&recent.TryGetValue("priorFire",out previous)&&
             e.time>=last&&e.time-last<=650&&last-previous<=1100);
    }
    static void TestBurstGuard(){
        var b=new Effect{name="blast",origin="Audio",time=2000,power=105};
        Check(!GuardBlast(b));recent["lastFire"]=1460;Check(!GuardBlast(b));
        recent["priorFire"]=500;Check(GuardBlast(b));b.time=2111;Check(!GuardBlast(b));
        recent["kick"]=2000;Check(GuardBlast(b));b.power=111;Check(!GuardBlast(b));
        b.power=100;b.origin="Game";Check(!GuardBlast(b));b.origin="Audio";
        burstGuard=false;Check(!GuardBlast(b));burstGuard=true;recent.Clear();
    }
    static string FilterEffect(Effect e,long t){
        long prev;
        if(t-e.time>190)return "expired";
        if(e.origin=="Severe"&&(!injuryOn||!enabled))return "severe off";
        if(e.origin=="Mirror"&&e.name=="injury"&&!injuryOn)return "pulse off";
        if(e.origin=="Shoulder"&&!packOn)return "pack off";
        if(e.origin=="Audio"&&!enabled)return "audio off";
        if(e.origin=="Estimate"&&(!flashOn||!enabled))return "assist off";
        if(e.origin=="Grip estimate"&&!gripAssist)return "grip off";
        if(Gain(e.key)==0)return "level zero";
        if(e.origin=="Preview")return null;
        if(e.name=="rush"&&(!rushOn||(recent.TryGetValue("injury",out prev)&&e.time-prev<1000)))return "injury priority";
        bool shot=e.name=="shot";
        int hold=Boom(e.name)?(dynamicBlast?(12*Gain("retrigger")/100)*10:960):
            e.name=="rush"?2500:e.name=="injury"?420:e.key=="pack"?330:e.name=="holster"?400:e.name=="reload"?300:e.name=="bump"?220:e.name=="slide"?180:e.name=="optic"?130:e.name=="stock"?350:e.name=="kick"?175:e.name=="hit"?135:shot?50*100/Gain("rapid"):75;
        if(shot && e.origin=="Audio" && ActiveHand(t)=="U" && recent.TryGetValue("lastGameShot",out prev) && e.time-prev<115)return "paired game shot";
        if(shot && e.origin=="Audio" && queued.Exists(q=>q.origin=="Game" && q.name=="shot" &&
            (q.side==e.side||ActiveHand(t)=="U") && Math.Abs(q.time-e.time)<55))return "direct shot";
        if(shot && recent.TryGetValue(Lane(e)+(e.origin=="Audio"?"Game":"Audio"),out prev)
            && e.time-prev<(e.origin=="Audio"?115:55))return "paired shot";
        if(recent.TryGetValue(shot||Boom(e.name)||e.key=="pack"?Lane(e):e.name,out prev)&&e.time-prev<hold&&!(e.origin=="Game"&&Boom(e.name)&&activeEffects.Exists(q=>q.guarded)))return "repeat";
        if((e.name=="stock"||e.name=="optic")&&recent.TryGetValue(e.name=="stock"?"optic":"stock",out prev)&&e.time-prev<140)return "handling overlap";
        if(e.origin=="Audio"&&(e.name=="stock"||e.name=="optic")&&recent.TryGetValue("gear",out prev)&&e.time-prev<150)return "gear overlap";
        if(e.origin=="Estimate"&&recent.TryGetValue("hit",out prev)&&e.time-prev<480)return "hit priority";
        if(e.origin=="Grip estimate"&&recent.TryGetValue("contact",out prev)&&e.time-prev<500)return "game contact";
        return null;
    }
    static bool Effects(Vest v){
        long t=Now;
        bool changed=false;
        lock(queueLock){
            for(int i=0;i<queued.Count;){
                var e=queued[i];
                string reason=FilterEffect(e,t);
                if(reason!=null){
                    Note(e.origin,e.name,"Filtered: "+reason,e.time);queued.RemoveAt(i);continue;
                }
                if(t-e.time<(e.origin=="Grip estimate"?55:e.origin=="Estimate"?40:0)){i++;continue;}
                queued.RemoveAt(i);
                if(e.name=="nvg"){
                    if(faceOn&&headPresent&&t-lastFace>=3000&&v.FaceTap(strength)){
                        lastFace=t;Note(e.origin,"NVG","Sent head tap",e.time);
                    }else Note(e.origin,"NVG","Filtered: disabled, absent or cooling down",e.time);
                    continue;
                }
                e.guarded=GuardBlast(e);
                if(e.guarded)e.power=(e.power*45+50)/100;
                string lane=Lane(e);
                var old=activeEffects.Find(q=>Lane(q)==lane);
                if(old!=null){
                    if(old.until>t&&Priority(old.name)>Priority(e.name)){
                        Note(e.origin,e.name,"Filtered: priority",e.time);continue;
                    }
                    activeEffects.Remove(old);
                }
                e.echo=echoOn&&Gain("echo")>0;
                e.travel=through;
                if(e.origin!="Preview"){
                    recent[e.name=="shot"||Boom(e.name)||e.key=="pack"?lane:e.name]=e.time;
                    if(e.name=="shot"){
                        long last;
                        if(recent.TryGetValue("lastFire",out last))recent["priorFire"]=last;
                        recent["lastFire"]=e.time;
                        recent[lane+e.origin]=e.time;if(e.origin=="Game")recent["lastGameShot"]=e.time;MarkShot();}
                    if(e.name=="holster"||e.name=="reload"||e.name=="slide"||e.name=="bump")recent["gear"]=e.time;
                    if(e.origin=="Game"&&(lane=="contact"||lane=="kick"))recent["contact"]=e.time;
                }
                activeEffects.Add(e);
            }
        }
        long boundary=t+1000;
        Effect latest=null;
        for(int i=activeEffects.Count-1;i>=0;i--){
            var e=activeEffects[i];
            if(t>=e.until){
                changed=true;
                if(e.stage>=Stages(e)){activeEffects.RemoveAt(i);continue;}
                e.frame=Shape(e);
                e.began=t;e.until=t+Duration(e);e.stage++;
                if(latest==null)latest=e;
            }
            boundary=Math.Min(boundary,e.until);
        }
        if(activeEffects.Count==0)return false;
        if(pending){Note("OpenXR","rumble","Filtered: effect priority",t);pending=false;}
        if(!changed)return true;
        if(latest==null)latest=activeEffects[activeEffects.Count-1];
        source=latest.origin;lastEvent=latest.name;
        Emit(v,Composite(activeEffects),(int)Math.Max(1,boundary-t),source+" / "+latest.name,0);
        foreach(var e in activeEffects)if(e.began==t&&e.stage==1&&e.name=="injury"&&(e.origin=="Severe"||e.origin=="Preview"&&e.power==160))SignalSevere();
        foreach(var e in activeEffects)if(e.began==t)
            Note(e.origin,(e.name=="shot"?"shot "+e.key+(e.support&&Gain("support")>0?" +support":""):e.guarded?"blast [guard]":e.name)+" "+e.side,"Sent "+e.stage+"/"+Stages(e),e.time);
        return true;
    }
    static void CheckPatterns(){
        Check(Pattern("optic",0,"R",25)[2]==12 && Pattern("optic",0,"R",25)[22]==0);
        Check(Pattern("blast",0,"U",25)[36]==25 && Pattern("blast",4,"U",25)[0]==25);
        Check(Pattern("kick",0,"U",25)[13]==25 && Pattern("kick",0,"U",25)[33]==0);
        Check(Pattern("shot",0,"U",25)[5]==25 && Pattern("hit",1,"U",25)[29]==21);
                Check(Pattern("hit",0,"FR",25)[2]==25 && Pattern("hit",0,"FR",25)[22]==0);
        Check(Pattern("hit",1,"BL",25)[20]==25 && Pattern("hit",1,"BL",25)[0]==21);
        Check(Pattern("near",0,"U",25)[16]==12 && Pattern("recoil",0,"R",25)[3]==25);
        Check(Coincides(118570,118450,118570) && Coincides(185300,185250,185250) && !Coincides(123000,118450,122360));
        string test=Path.GetTempFileName();
        try{
            long stamp=(DateTime.UtcNow.Ticks-621355968000000000L)/10000000;
            string start="TVR2 "+stamp+" 1 ";
            File.WriteAllText(test,start+"SHOT U\n");
            var reader=new EventLog(test);string result="";
            Action<string,string> accept=(n,s)=>result+=n+s;
            File.AppendAllText(test,"TVR2 12 2 STOCK L\n"+start+"HIT U\n"+start+"KIC");
            reader.Poll(accept);Check(result=="hitU");
            File.AppendAllText(test,"K U\n"+start+"STOCK R\n"+start+"INVALID U\n");
            File.AppendAllText(test,start+"HIT BR\n"+start+"NEAR U\n");reader.Poll(accept);Check(result=="hitUkickUstockRhitBRnearU");
        }finally{File.Delete(test);}
    }
}

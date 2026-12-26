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
                        if(fields.Length!=5||fields[0]!="GRV2"||!long.TryParse(fields[1],out stamp)||!int.TryParse(fields[2],out serial)||
                        stamp<Unix()-2||stamp>Unix()+1||Array.IndexOf(new[]{"L","R","U","FL","FR","BL","BR","F","B"},fields[4])<0)continue;
                        if(Array.IndexOf(new[]{"READY","SHOT","KICK","HIT","STOCK","BLAST","NEAR","AIM","GRAB","HOLD","DRAG","STRUGGLE","RELEASE","PICKUP","WHIZ","PISTOL","RIFLE","SHOTGUN","SMG","PRECISION","SUPPRESSED"},fields[3])>=0)accept(fields[3].ToLowerInvariant(),fields[4]);
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
        static long shotTime=-20000,flashTime=-20000,estimated=-20000;
    static volatile int targetPid;
    static void ObserveFlash(){
        var reader=new DamageFlash();
        while(!stop){
            if(flashOn && game && targetPid>0 && !paused && enabled && detected && reader.Poll(targetPid))
                Interlocked.Exchange(ref flashTime,Now);
            Thread.Sleep(flashOn?50:180);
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
    static string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Geronimo","Saved","GeronimoVest.events");
    static bool Adapter {get{return Now-Interlocked.Read(ref lastDirect)<11000;}}
    class Effect {
        public string name,side,origin,key;public long time;public int stage;public bool echo,travel;
    }
    static readonly object queueLock=new object();
    static readonly List<Effect> queued=new List<Effect>();
    static readonly Dictionary<string,long> recent=new Dictionary<string,long>();
    static Effect playing;
    static long stageAt;
    static int Priority(string name){
        switch(name){case "near":case "blast":return 5;case "hit":return 4;case "kick":return 3;case "shot":case "grab":case "release":case "stock":return 2;default:return 1;}
    }
    static void QueueCue(string name,string side,string origin){
        if(paused||!detected){Note(origin,name,"Filtered: "+(paused?"paused":"no vest"),Now);return;}
        lock(queueLock){
            if(queued.Count>=16){var old=queued[0];Note(old.origin,old.name,"Filtered: overflow",old.time);queued.RemoveAt(0);}
            queued.Add(new Effect{key=Gun(name)&&weapon!="auto"&&origin!="Preview"?weapon:Key(name),name=Gun(name)?"shot":name,side=side,time=Now,origin=origin});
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
        playing=null;recent.Clear();pending=false;shotTime=flashTime=-20000;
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
    static bool Effects(Vest v){
        long t=Now;
        lock(queueLock){
            Effect best=null;int rank=-1;
            for(int i=0;i<queued.Count;){
                var e=queued[i];long prev;string why=null;
                int hold=e.name=="blast"||e.name=="near"?800:e.name=="optic"?130:e.name=="stock"?350:e.name=="kick"?175:e.name=="hit"?135:e.name=="shot"?70*100/Gain("rapid"):75;
                if(t-e.time>190)why="expired";
                else if(e.origin=="Audio"&&!enabled)why="audio off";
                else if(e.origin=="Estimate"&&(!flashOn||!enabled))why="assist off";
                else if(e.origin=="Grip estimate"&&!gripAssist)why="grip off";
                else if(Gain(e.key)==0)why="level zero";
                else if(e.origin!="Preview"){
                    if(recent.TryGetValue(e.name,out prev)&&e.time-prev<hold)why="repeat";
                    if((e.name=="stock"||e.name=="optic")&&recent.TryGetValue(e.name=="stock"?"optic":"stock",out prev)&&e.time-prev<140)why="handling overlap";
                    if((e.name=="shot"||e.origin=="Estimate")&&recent.TryGetValue("hit",out prev)&&e.time-prev<(e.origin=="Estimate"?480:105))why="hit priority";
                    if(e.name=="near"&&recent.TryGetValue("blast",out prev)&&e.time-prev<800)why="blast priority";
                    if(e.name=="blast"&&e.origin=="Audio"&&(queued.Exists(q=>q.name=="near"&&q.origin=="Game")||(recent.TryGetValue("near",out prev)&&e.time-prev<600)))why="nearby blast";
                    if(e.origin=="Grip estimate"&&recent.TryGetValue("contact",out prev)&&e.time-prev<500)why="game contact";
                }
                if(why!=null){Note(e.origin,e.name,"Filtered: "+why,e.time);queued.RemoveAt(i);continue;}
                i++;
                if(t-e.time<(e.origin=="Grip estimate"?55:e.origin=="Estimate"?40:e.origin=="Audio"&&e.name=="shot"&&Adapter?18:0))continue;
                int pr=Priority(e.name)*4+(e.origin=="Game"?2:0);
                if(pr>rank){best=e;rank=pr;}
            }
            if(best!=null&&(playing==null||Priority(best.name)>Priority(playing.name))){
                if(playing!=null)Note(playing.origin,playing.name,"Interrupted",playing.time);
                playing=best;playing.echo=echoOn&&Gain("echo")>0;playing.travel=through&&best.origin!="Preview";
                stageAt=t;recent[best.name]=t;
                if(best.origin=="Game"&&Array.IndexOf(new[]{"grab","hold","release","drag","pickup","struggle"},best.name)>=0)recent["contact"]=t;
                queued.Remove(best);
            }
        }
        if(playing==null)return false;
        if(t<stageAt)return true;
        Effect cur=playing;
        int ms=Duration(cur),delay=ms;
        bool end=cur.stage==Stages(cur)-1;
        if(end)delay=cur.name=="shot"?Math.Min(ms,55*100/Gain("rapid")):Math.Min(42,ms);
        source=cur.origin;lastEvent=cur.name;
        int[] pattern=Shape(cur);
        if(cur.name=="hit"&&cur.stage==1){
            bool rear=directional&&cur.side.StartsWith("B");
            v.Pulse(pattern,rear?110:75,rear?75:110);
            Interlocked.Increment(ref sends);activity=source+" / hit";next=Now+delay;
        }else Emit(v,pattern,ms,source+" / "+cur.name,delay);
        Note(source,(cur.name=="shot"?"shot "+cur.key:cur.name)+" "+cur.side,"Sent "+(cur.stage+1)+"/"+Stages(cur),cur.time);
        cur.stage++;stageAt=Now+delay;
        if(end)playing=null;
        if(pending)Note("OpenXR","rumble","Filtered: effect priority",Now);
        pending=false;return true;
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
            string start="GRV2 "+stamp+" 1 ";
            File.WriteAllText(test,start+"SHOT U\n");
            var reader=new EventLog(test);string result="";
            Action<string,string> accept=(n,s)=>result+=n+s;
            File.AppendAllText(test,"GRV2 12 2 STOCK L\n"+start+"HIT U\n"+start+"KIC");
            reader.Poll(accept);Check(result=="hitU");
            File.AppendAllText(test,"K U\n"+start+"STOCK R\n"+start+"INVALID U\n");
            File.AppendAllText(test,start+"HIT BR\n"+start+"NEAR U\n");reader.Poll(accept);Check(result=="hitUkickUstockRhitBRnearU");
        }finally{File.Delete(test);}
    }
}





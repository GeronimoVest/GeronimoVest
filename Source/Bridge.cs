using System.Drawing;
using System.Windows.Forms;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

partial class Bridge {
    static int length=68;
    static string home = AppDomain.CurrentDomain.BaseDirectory;
    static string layers = Path.Combine(home,"OpenXR");
    static volatile int strength = 25;
    static volatile bool flip, paused, ready;
    static long events, sends;
    static Stopwatch clock = Stopwatch.StartNew();
    static long Now { get { return clock.ElapsedMilliseconds; } }
    static long lastL=-1000,lastR=-1000;
    static int left,right;
    static volatile string notice="Waiting for TAV";
    static void Put(int[] v,int row,int col,int amount,bool isLeft) {
        int c = (isLeft ^ flip) ? col : 3-col;
        int f = row*4+c, b=20+row*4+c;
        v[f]=Math.Max(v[f],amount);
        v[b]=Math.Max(v[b],amount*72/100);
    }
    static int[] Mix(int l,int r) {
        int[] v=new int[40];
        foreach(bool side in new[]{true,false}) {
            int p=side?l:r;
            Put(v,0,0,p,side); Put(v,0,1,p*68/100,side);
            Put(v,1,0,p*74/100,side); Put(v,1,1,p*45/100,side);
            if(p>=25) Put(v,2,0,p*32/100,side);
        }
        return v;
    }
    static bool Parse(string msg,long t) {
        string[] a=msg.Split(' ');
        float amp,ms,hz;
        if(a.Length!=5 || a[0]!="TVR1" || (a[1]!="L" && a[1]!="R" && a[1]!="U") ||
          !Number(a[2],out amp) || !Number(a[3],out ms) || !Number(a[4],out hz) ||
          amp<=0 || amp>1 || ms<0 || hz<0) return false;
        int p=(int)Math.Round(strength*Math.Sqrt(amp)*(a[1]=="U"?0.72:1.0));
        if(a[1]!="R"){left=Math.Max(t-lastL<35?left:0,p);lastL=t;}
        if(a[1]!="L"){right=Math.Max(t-lastR<35?right:0,p);lastR=t;}
        length=ms==0?65:(int)Math.Min(145,Math.Max(55,ms));
        events++;
        return true;
    }
    static bool Number(string s,out float f) {
        return float.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out f) && !float.IsInfinity(f) && !float.IsNaN(f);
    }
    static int[] Frame(long t) {
        return Mix(t-lastL<42?left:0,t-lastR<42?right:0);
    }
    static void Check(bool ok) { if(!ok) throw new Exception("Self-test failed"); }
    static void Test() {
        var watch=new GameWatch();
        for(int i=0;i<60;i++)Check(!watch.Scan(false)); // Wait indefinitely before first launch.
        Check(!watch.Scan(true) && !watch.Scan(false) && !watch.Scan(false));
        Check(!watch.Scan(true)); // A replacement process cancels pending exit.
        Check(!watch.Scan(false) && !watch.Scan(false) && watch.Scan(false));
        Console.WriteLine("PASS  Initial wait, short process gaps, automatic close after exit");
        ThumpDetector.Test();SevereInjury.Test();TestThump();PaleBlur.Test();InjuryPulse.Test();TestWear();Check(DamageFlash.GreenSelfTest());TestHands();CheckPatterns();TestBurstGuard();TestResponses();strength=45;
        detected=ready=live=gripAssist=true;
        Input("TVR1 STEADY L");Input("TVR1 BELT R");Input("TVR1 SLIDE L");Input("TVR1 BELT Q");
        Check(String.Join(",",queued.Select(q=>q.name))=="aim,pickup,slide");
        var chest=Shape(queued[0]);var belt=Shape(queued[1]);
        Check(chest[4]>0&&chest[6]==0&&chest.Skip(20).Sum()==0);
        Check(belt[14]>0&&belt.Take(12).Sum()==0&&belt[12]==0);
        var pull=Shape(new Effect{name="grab",key="grab",side="R"});
        Check(pull[26]>pull[6]&&pull[24]==0);
        Input("TVR1 GRIP R DOWN");Input("TVR1 GRIP R HOLD");Check(queued.Count==3);
        Input("TVR1 GRIP R UP");Check(queued.Count==4&&queued[3].name=="release");ResetHands();
        ClearEffects();paused=true;Check(HandValue()==-1);
        handsOnly=true;Check(HandValue()==100);handsOnly=false;
        Input("TVR1 STEADY R");Check(queued.Count==0);
        paused=detected=ready=live=gripAssist=false;
        Console.WriteLine("PASS  TAV gesture routing, side, belt height, pull gain, invalid hand, belt suppression, hands only, pause");
        Check(Parse("TVR1 L 1 0 150",0)); int[] v=Frame(1);
        Check(v.Length==40 && v[0]==45 && v[20]>0 && v[3]==0);
        Check(Parse("TVR1 R 0.25 45 0",10)); Check(Frame(11)[3]==22 && Frame(11)[0]==45);
        Check(Frame(60).Max()==0);
        Check(Parse("TVR1 U 1 100 0",90) && Frame(90)[0]==Frame(90)[3]);
        foreach(string s in new[]{"TVR1 X 1 0 0","TVR1 R NaN 0 0","TVR1 R 2 0 0","junk","TVR1 L -1 1 1"}) Check(!Parse(s,99));
        flip=true;Check(Mix(45,0)[3]==45);
        Console.WriteLine("PASS  Input validation, stereo mixing, shoulder mapping, expiry, swap");
    }
    static volatile bool echoOn=true,through,light=true,flashOn; static volatile bool stop,enabled=true,stockLeft,live,game;
    static volatile string player="Connecting",sound="Off",activity="No pulses yet";
    
    static volatile bool connectTaps=true, gameConfirmed;
    static int sequence,beats;
    static long lastHandling=-500; static long due,beatAt,lastEnd=-100000,next;
    static volatile bool detected; static bool pending;
    static string manifest=Path.Combine(layers,"TAVLayer.json");
    static bool mock;
    static volatile string failure;
    [STAThread]
    static int Main(string[] args) {
        try {
            if(args.Contains("--self-test")){Test();return 0;}
            if(args.Contains("--test-override")){NativeOverride.Test();return 0;}
            if(args.Contains("--inspect-game")){Console.WriteLine(NativeOverride.Locate());if(NativeOverride.Running())Console.WriteLine("Native loaded = "+NativeOverride.NativeLoaded());return 0;}
            if(args.Contains("--check")){using(var v=new Vest()){Thread.Sleep(850);Console.WriteLine(v.Device);return v.Connected?0:1;}}
            if(args.Contains("--smoke"))return Smoke();
            mock=args.Contains("--mock");
            if(mock&&args.Contains("--startup")){paused=true;flip=true;}
            if(!File.Exists(Path.Combine(layers,"TAVLayer.dll")) || !File.Exists(manifest))throw new IOException("Extract the complete ZIP, including the OpenXR folder.");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using(var udp=new UdpClient(AddressFamily.InterNetwork)){
                udp.ExclusiveAddressUse=true;
                udp.Client.Bind(new IPEndPoint(IPAddress.Loopback,mock?49331:49330));
                using(var registration=mock?null:new Registration(manifest)){
                    if(!mock){LoadStartupSettings();paused=true;SyncHands();}Thread worker=new Thread(()=>Run(udp));
                    worker.IsBackground=true;worker.Start();
                    if(!mock)new Thread(ObserveInjury){IsBackground=true}.Start();
                    if(!mock)new Thread(ObserveFlash){IsBackground=true}.Start();
                    try{
                        if(mock){while(!stop && Now<12000)Thread.Sleep(20);}
                        else using(var form=new Dashboard())Application.Run(form);
                    } finally {if(!mock){handsOnly=false;paused=true;SyncHands();}stop=true;worker.Join(3200);if(capture!=null)capture.Join(1300);
                        if(!mock&&saveReview)SaveReview();}
                }
            }
            return 0;
        }catch(Exception e){
            if(mock || args.Length>0){Console.Error.WriteLine(e);return 1;}
            MessageBox.Show(e is SocketException?"Another copy may already be waiting for TAV. Close it and retry.":e.Message,"TAVR Vest",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
    static int sentHands=-2;
    static volatile bool handsOnly;
    static long[] lowUntil={-1,-1};
    static int HandValue(){return paused&&!handsOnly?-1:Gain("hands");}
    static void SyncHands(){
        int value=HandValue();
        if(value==sentHands)return;
        try{
            WriteConfig(Path.Combine(Path.GetDirectoryName(configDir),"hands.txt"),value.ToString(CultureInfo.InvariantCulture));
            sentHands=value;
        }catch(IOException){settingsError="Could not sync hand settings";}
         catch(UnauthorizedAccessException){settingsError="Hand settings access denied";}
    }
    static void Input(string s) {
        if(s.StartsWith("TVR1 STEADY ")||s.StartsWith("TVR1 BELT ")||s.StartsWith("TVR1 SLIDE ")){
            string[] fields=s.Split(' ');
            if(ready&&live&&gripAssist&&fields.Length==3&&(fields[2]=="L"||fields[2]=="R"))
            {
                if(fields[1]=="BELT")lowUntil[fields[2]=="L"?0:1]=Now+120;
                QueueCue(fields[1]=="STEADY"?"aim":fields[1]=="BELT"?"pickup":"slide",fields[2],"Grip estimate");
            }
            return;
        }
        if(mock && s.StartsWith("TEST ")){
            if(s=="TEST severe"){QueueCue("injury","L","Severe",160);return;}if(s=="TEST verified"){gameConfirmed=true;return;}if(s=="TEST strict"){strictShots=true;sound="Connected";return;}if(s=="TEST grip"){gripAssist=true;return;}if(s.StartsWith("TEST direct ")){ReceiveDirect(s.Substring(12),"L");return;}if(s=="TEST full"){light=false;return;}if(s!="TEST shot"||AcceptAudioShot())QueueCue(s.Substring(5),"U","Audio");return;
        }
        if(s.StartsWith("TVR1 PACK ")){
            var fields=s.Split(' ');
            if(packOn&&ready&&live&&fields.Length==4&&(fields[2]=="L"||fields[2]=="R")&&(fields[3]=="DRAW"||fields[3]=="STOW"))
                QueueCue(fields[3]=="DRAW"?"draw":"stow",fields[2],"Shoulder");
            return;
        }
        if(ReadHand(s)||Grip(s))return; if(s=="TVR1 READY"){
            if(!ready && Now-lastEnd>5000){beats=0;beatAt=0;}
            ready=true;notice="OpenXR connected";
        } else if(s=="TVR1 END"){
            lowUntil[0]=lowUntil[1]=-1;lastEnd=Now;ResetHands();ClearEffects();ready=live=pending=false;notice="Waiting for TAV";
        } else if(s=="TVR1 LIVE" && ready){if(!live)ResetHands();live=true;notice="VR session ready";}
        else if(ready && Parse(s,Now))pending=true;
    }
    static int[] Heart(){
        var v=new int[40];int p=Math.Min(45,strength);
        // Anatomical left chest. Weapon-side preferences never mirror status cues.
        v[1]=p;v[5]=p;v[4]=p*3/4;v[0]=p/2;return v;
    }
    static void Emit(Vest v,int[] frame,int ms,string name,int gap) {
        v.Pulse(frame,ms);Interlocked.Increment(ref sends);
        if(sequence<2||name.StartsWith("Heartbeat")||name=="VR ready")Note("Connection",name,"Sent",Now);activity=name;next=Now+gap;
    }
    static void Output(Vest v) {
        if(!detected || handsOnly || (paused&&!connectTaps)){ClearEffects();return;}
        if(Now<next && (sequence<2 || beats<4))return;
        if(sequence<2){
            if(Now<due)return;
            int p=Math.Min(45,strength);
            bool leftTap=(sequence==0)^flip;
            Emit(v,leftTap?Mix(p,0):Mix(0,p),175,sequence==0?"Left shoulder":"Right shoulder",350);
            sequence++;due=Now+450;return;
        }
        if(paused&&!gameConfirmed){ClearEffects();return;}
        if(ready && (beats<3 || (beats==3 && live))){
            if(Now<beatAt)return;
            Emit(v,Heart(),beats==3?185:105,beats==3?"VR ready":"Heartbeat "+(beats+1),beats==3?220:165);
            beats++;beatAt=Now+(beats==3?680:380);return;
        }
        if(paused){ClearEffects();return;}
        if(Effects(v))return;
        if(pending && Now>=next){
            if(SuppressRaw()){pending=false;Note("OpenXR","rumble","Filtered: managed recoil",Now);return;}
            pending=false;int[] frame=Frame(Now);
            if(frame.Max()>0){
                if(light){
                    if(Now-lastHandling<110){Note("OpenXR","rumble","Filtered: light handling",Now);return;}
                    for(int k=0;k<40;k++)frame[k]=frame[k]*65/100;
                    lastHandling=Now;
                }
                for(int i=0;i<40;i++)frame[i]=Scale(frame[i],"handling");if(frame.Max()==0){Note("OpenXR","rumble","Filtered: level zero",Now);return;}Emit(v,frame,light?Math.Min(length,72):length,"Controller rumble",30);Note("OpenXR","rumble","Sent",Math.Max(lastL,lastR));
            }
        }
    }
    static long lostAt=-1;
    static volatile int recoveries, audioEpoch;
    static void Presence(bool present){
        if(present==detected)return;
        detected=present;
        if(!present){
            lostAt=Now;audioEpoch++;
            ClearEffects();
            ResetHands();
            Note("Player","vest","Lost contact",Now);
            return;
        }
        bool resume=lostAt>=0 && sequence==2 && (live||game);
        if(lostAt>=0){
            recoveries++;
            Note("Player","vest","Restored after "+(Now-lostAt)+" ms",Now);
            lostAt=-1;
        }
        if(!resume){sequence=0;due=Now+250;}
        else next=0;
        if(!mock && game && enabled && !paused){retryAudio=0;StartAudio(targetPid);}
    }
    // OpenXR can end and restart while the game is still running. Only process
    // scans arm and trigger automatic shutdown, independent of VR or vest status.
    sealed class GameWatch {
        public bool Seen { get; private set; }
        public int Missing { get; private set; }
        public bool Scan(bool running){
            if(running){Seen=true;Missing=0;}
            else if(Missing<3)Missing++;
            return Seen && Missing>=3;
        }
    }
    static volatile bool checkingExit,gameExited;
    static void Run(UdpClient udp){
        var watch=new GameWatch();
        Vest v=null;Task<Vest> task=null;
        long retry=0,scan=0,poll=0;var log=new EventLog(path);
        var src=new IPEndPoint(IPAddress.Any,0);
        try{
            while(!stop){
                if(!mock && Now>=scan){
                    scan=Now+1000;
                    var games=Process.GetProcessesByName("Tactical Assault VR");
                    game=games.Length>0;targetPid=game?games[0].Id:0;
                    foreach(var p in games)p.Dispose();
                    if(watch.Scan(game)){
                        Input("TVR1 END");
                        gameExited=true;
                        break;
                    }
                    checkingExit=watch.Seen && !game;
                    if(!game){
                        if(watch.Missing>=3 && ready)Input("TVR1 END");
                        else if(!ready && (live||pending))ClearEffects();
                    }
                    if(game && enabled && !paused && detected)StartAudio(targetPid);
                }
                if(game && detected && enabled && !paused && capture!=null && !capture.IsAlive)StartAudio(targetPid);
                if(game && Now>=poll){poll=Now+10;log.Poll(ReceiveDirect);}
                if(v==null && task==null && Now>=retry)task=Task.Run(()=>mock?new Vest(50883):new Vest());
                if(task!=null && task.IsCompleted){
                    try{v=task.GetAwaiter().GetResult();}catch{player="Waiting for Player";retry=Now+2000;}
                    task=null;
                }
                for(int i=0;i<128 && udp.Client.Poll(0,SelectMode.SelectRead);i++){
                    byte[] b=udp.Receive(ref src);
                    if(b.Length<129)Input(Encoding.ASCII.GetString(b));
                }
                if(v!=null){
                    try{
                        if(!v.Connected)throw new IOException();
                        string status=v.Device;
                        headPresent=v.HasHead;Presence(status=="vest found");
                        player=detected?"Vest connected":status=="no vest"?"Pair a vest":"Player connected";
                        Assist();Output(v);
                    }catch{Note("Player","socket","Disconnected",Now);ClearEffects();headPresent=false;Presence(false);v.Dispose();v=null;player="Reconnecting";retry=Now+350;}
                }
                // Wake immediately on a controller packet while playing. Keep idle polling bounded.
                if(ready || game)udp.Client.Poll(3000,SelectMode.SelectRead);
                else Thread.Sleep(5);
            }
        }catch(Exception e){failure=e.Message;stop=true;}
        finally{if(v!=null)v.Dispose();}
    }
    static Thread capture;
    static long retryAudio;
    static void StartAudio(int pid){
        if((capture!=null && capture.IsAlive)||Now<retryAudio)return;
        int epoch=audioEpoch;
        capture=new Thread(()=>{
            try{
                var info=new ProcessStartInfo(Path.Combine(home,"TAVAudio.exe"),pid.ToString());
                info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardOutput=true;
                using(var p=Process.Start(info)){
                    try{
                        var reader=p.StandardOutput.BaseStream;byte[] bytes=new byte[960];short[] mono=new short[480];
                        var thumps=new ThumpDetector();var classifier=new Cues();HolsterDetector stow=null;int offset=0;
                        sound="Starting";
                        while(!stop && game && enabled && !paused && detected && epoch==audioEpoch){
                            var read=reader.ReadAsync(bytes,offset,960-offset);
                            while(!read.Wait(150) && !stop && enabled && game && !paused && detected && epoch==audioEpoch){}
                            if(!read.IsCompleted)break;
                            if(read.Result==0)throw new IOException();
                            if(!detected||paused||!enabled||!game||stop||epoch!=audioEpoch)break;
                            sound="Connected";offset+=read.Result;
                            if(offset==960){
                                Buffer.BlockCopy(bytes,0,mono,0,960);offset=0;
                                classifier.StockAssist=stockAssist;classifier.BlastRetrigger=Gain("retrigger");classifier.DynamicBlast=dynamicBlast;
                                classifier.BlastThreshold=Gain("threshold");var hit=classifier.Push(mono);
                                if(thumps.Push(mono,hit=="shot"||hit=="blast"||hit=="near"))Interlocked.Exchange(ref bassAt,Now);
                                for(int j=0;j<mono.Length;j+=4)if(mono[j]>90||mono[j]<-90){Interlocked.Exchange(ref signalAt,Now);break;}
                                if(!holsterAssist)stow=null;
                                else if((stow??(stow=new HolsterDetector())).Push(mono) && (hit==null||hit=="stock"||hit=="optic"))hit="holster";
                                if(hit!=null){if(hit=="shot")Interlocked.Exchange(ref shotTime,Now);Interlocked.Increment(ref heard);if(hit=="shot"&&!AcceptAudioShot())Note("Audio",hit,"Filtered: no trigger",Now);else QueueCue(hit,"U","Audio",classifier.BlastPower);}
                            }
                        }
                    }finally{if(!p.HasExited)p.Kill();}
                }
                sound="Off";
            }catch{sound="Unavailable";if(epoch==audioEpoch)retryAudio=Now+2000;}
        });
        capture.IsBackground=true;capture.Start();
    }
}

partial class Bridge {
    static long bassAt=-10000,severeAt=-10000;
    static volatile bool extraSound;
    // Two original, low-volume decaying thuds aligned with the two motor peaks.
    static byte[] HeartSound(){
        using(var mem=new MemoryStream()){
            var w=new BinaryWriter(mem);int n=16000;
            w.Write(0x46464952);w.Write(36+n*2);w.Write(0x45564157);w.Write(0x20746d66);
            w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(48000);w.Write(96000);
            w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(n*2);
            for(int i=0;i<n;i++){
                double t=i/48000.0;bool second=t>=.185;
                if(second)t-=.185;
                double env=Math.Min(1,t*160)*Math.Exp(-32*t);
                double y=Math.Sin(Math.PI*2*(82*t-78*t*t))+.22*Math.Sin(2*Math.PI*153*t);
                w.Write((short)(env*y*(second?2900:4400)));
            }
            return mem.ToArray();
        }
    }
    static void SignalSevere(){
        Interlocked.Exchange(ref severeAt,Now);
        if(!extraSound||mock)return;
        ThreadPool.QueueUserWorkItem(delegate {
            if(paused||stop||!extraSound)return;
            try{
                using(var m=new MemoryStream(HeartSound()))
                using(var playerSound=new System.Media.SoundPlayer(m))playerSound.PlaySync();
            }catch(Exception e){Note("Severe","Sound",e.Message,Now);}
        });
    }
    static void TestThump(){
        byte[] data=HeartSound();
        Check(data.Length==32044&&BitConverter.ToInt32(data,40)==32000);
        var weak=new Effect{name="injury",key="injury",side="L",power=100};
        var strong=new Effect{name="injury",key="injury",side="L",power=160};
        var v=Shape(strong);
        Check(v[1]>Shape(weak)[1]&&v[1]<=60&&v.Skip(20).Sum()==0);
        Console.WriteLine("PASS  Severe intensity, left chest, optional double-thump WAV");
    }
}

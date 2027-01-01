using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;
partial class Bridge {
    static readonly Queue<string> journal=new Queue<string>();
    static readonly Queue<string> sessionLog=new Queue<string>();
    static void SaveReview(){
        string[] rows;
        lock(journal)rows=sessionLog.ToArray();
        if(rows.Length==0)return;
        WriteConfig(Path.Combine(configDir,"Last-session.txt"),
            "TAVR Vest 1.0.2 | "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz")+Environment.NewLine+
            "Last "+rows.Length+" events | "+ShotStats()+Environment.NewLine+
            "Local time | Source | Event and side | Result and bridge delay"+Environment.NewLine+
            string.Join(Environment.NewLine,rows)+Environment.NewLine);
    }
    static readonly Queue<long> shotDelays=new Queue<long>();
    static string ShotStats(){
        lock(journal){
            if(shotDelays.Count==0)return "First shot frame delay appears after firing.";
            var a=shotDelays.OrderBy(x=>x).ToArray();
            return "Shot queue to send   p95 "+a[(int)Math.Ceiling(.95*a.Length)-1]+" ms   /   "+a.Length+" shots";
        }
    }
    static void Note(string origin,string cue,string result,long start){
        var now=DateTime.Now;
        long delay=Math.Max(0,Now-start);
        string row=now.AddMilliseconds(-delay).ToString("HH:mm:ss.fff")+" | "+origin+" | "+cue+" | "+result+" +"+delay+" ms";
        lock(journal){
            if(origin!="Preview" && cue.StartsWith("shot ") && result.StartsWith("Sent 1/")){
                if(shotDelays.Count>=100)shotDelays.Dequeue();
                shotDelays.Enqueue(delay);
            }
            if(saveReview){if(sessionLog.Count>=5000)sessionLog.Dequeue();sessionLog.Enqueue(row);}
            while(journal.Count>=150)journal.Dequeue();journal.Enqueue(row);}
    }
    static string[] History(){lock(journal)return journal.Reverse().ToArray();}
    static readonly string[] guns={"pistol","smg","rifle","shotgun","precision","suppressed"};
    static bool Gun(string n){return Array.IndexOf(guns,n)>=0;}
    static void Preview(string name){
        if(!detected||paused){Note("Preview",name,"Filtered: pair vest and resume",Now);return;}
        QueueCue(name,"U","Preview");
    }
    static bool Grip(string s){
        if(!s.StartsWith("TVR1 GRIP "))return false;
        var a=s.Split(' ');
        if(a.Length!=4||(a[2]!="L"&&a[2]!="R"&&a[2]!="U"))return true;
        string n=a[3]=="DOWN"?"grab":a[3]=="UP"?"release":a[3]=="HOLD"?"hold":null;
        int i=a[2]=="L"?0:1;
        if(n!=null&&a[2]!="U"&&Now<=lowUntil[i]){
            if(n=="release")lowUntil[i]=-1;
            else {lowUntil[i]=Now+1400;return true;}
        }
        if(n!=null&&ready&&gripAssist)QueueCue(n,a[2],"Grip estimate");
        return true;
    }
    static int Scale(int p,string k){return Math.Min(85,(p*Gain(k)+50)/100);}
    static int[] Shape(Effect e){
        string n=e.name,side=e.side;
        int s=e.stage,p=Scale(strength,e.key);
        if(n=="stock"&&firmStock)p=Math.Min(85,(p*140+50)/100);
        if(n=="hit"&&!directional)side="U";
        bool l=side=="U"?stockLeft:side.EndsWith("L");
        int c=(l^flip)?0:2;
        int[] a=new int[40];
        if(n=="injury"||n=="rush"){
            if(n=="rush"){p=p*(100-15*(s/6))/100;s%=6;}
            // Anatomical left, independent of weapon-hand overrides.
            int q=Math.Min(60,(p*e.power+50)/100);
            if(s==0){a[1]=q;a[5]=q*3/4;a[0]=q/2;}
            if(s==1){a[0]=q*4/5;a[4]=q*3/4;a[5]=q/3;}
            if(s==3){a[1]=q*2/3;a[5]=q/2;a[0]=q/2;}
            if(s==4){a[4]=q/2;a[8]=q/3;a[0]=q/4;}
        }else if(n=="draw"||n=="stow"){
            int row=n=="draw"?3-s:s;
            int edge=(l^flip)?0:3;
            int j=20+4*row+edge;
            int q=p*(n=="draw"?65+s*10:100-s*13)/100;
            a[j]=q;a[j^1]=q*2/3;
            if(row==0)a[edge]=q/3;
        }else if(n=="shot"){
            int rear=Gain("rear")*(e.key=="pistol"?2:3)/3;
            if(e.key=="suppressed")rear=0;
            int edge=(l^flip)?0:3,inner=(l^flip)?1:2;
            if(e.key=="pistol"||e.key=="suppressed"||e.key=="smg"){
                a[edge]=p;a[inner]=p*2/3;a[edge+4]=p/2;
            }else if(e.key=="shotgun"||e.key=="precision"){
                foreach(int i in new[]{0,1,4,5,8,9})a[(s==0?0:20)+c+i]=i>=8?p/2:p;
                if(e.key=="shotgun")foreach(int i in new[]{5,6,9,10})a[20*s+i]=Math.Max(a[20*s+i],p*2/3);
            }else a=Pattern("recoil",s,side,p);
            if(e.key!="shotgun"&&e.key!="precision"){
                for(int i=0;i<20;i++){
                    a[i+20]=(!e.travel||s==1)?Math.Min(85,(a[i]*rear+50)/100):0;
                    if(s==1)a[i]=0;
                }
            }
        }else if(n=="holster"){
            // Centred front impact then a lighter settling pulse.
            int q=s==0?p:p*45/100;
            a[5]=a[6]=q;a[9]=a[10]=q*3/4;
            if(s==0)a[4]=a[7]=q/3;
        }else if(n=="reload"||n=="slide"||n=="bump"){
            int q=s==0?p:p*55/100;
            int start=n=="reload"?(s==0?8:4):n=="slide"?(s==0?4:0):s==0?0:20;
            a[start+c]=q;a[start+c+1]=q*3/4;
        }else if(Boom(n)){
            if(!dynamicBlast&&(n=="near"||n=="blast"))return Pattern(n,s,side,p);
            int power=n=="near"?60:n=="bang"?75:n=="flashbang"?55:100;
            int envelope=s==0?100:s==1?Gain("pressure"):s==2?Gain("rebound"):
                Gain("rebound")*(6-s)/4;
            int level=Math.Min(85,(p*power*e.power*envelope+500000)/1000000);
            for(int i=0;i<40;i++){
                int row=(i%20)/4;
                bool back=i>=20;
                bool opposite=(side.StartsWith("F")&&back)||(side.StartsWith("B")&&!back);
                bool across=(side.EndsWith("L")||side.EndsWith("R"))&&((i%4<2)!=(side.EndsWith("L")^flip));
                int centre=n=="flashbang"?0:s==0?2:s==1?3:s==2?1:2;
                int q=level*(100-20*Math.Abs(row-centre))/100;
                a[i]=opposite||across?q/2:q;
            }
        }else if(n=="kick"&&s==1){
            for(int i=32;i<40;i++)a[i]=p*45/100;
        }else if(n=="aim"||n=="pickup"||n=="grab"||n=="hold"||n=="release"||n=="handling"){
            int q=n=="hold"?p/3:n=="release"?p/3:p;
            if(n=="pickup"||n=="release"){
                // Belt and vest pockets, preserving the tracked side.
                a[12+c]=q;a[13+c]=q;a[16+c]=q/2;a[17+c]=q/2;
            }else{
                a[4+c]=q;a[5+c]=q;a[c]=q/2;
                if(n=="grab"||n=="hold"){
                    int back=Math.Min(85,(q*Gain("pull")+50)/100);
                    a[c+24]=back;a[c+25]=back;a[c+28]=back/2;
                }
            }
        }else if(n=="drag"||n=="struggle"){
            int j = ((s%2==0)^(c==0))?3:0;
            int q=n=="drag"?p*2/3:(s==1?p/2:p);
            a[8+j]=q;a[28+j]=Math.Min(85,q*Gain("pull")/100);a[12+j]=q/2;
        }else if(n=="whiz"){
            // A light edge-to-collar brush. Do not invent a side or panel
            // when the sound location is centered or directly alongside.
            bool lateral=directional&&(side.EndsWith("L")||side.EndsWith("R"));
            for(int panel=0;panel<=20;panel+=20){
                if(directional&&(panel==0?side.StartsWith("B"):side.StartsWith("F")))continue;
                int q=(p*(s==0?60:35)+50)/100;
                if(!lateral||c==0)a[panel+s]=q;
                if(!lateral||c==2)a[panel+3-s]=q;
            }
        }else{
            a=Pattern(n,n=="hit"&&s==2?1:s,side,p);
            if(n=="hit"&&s==2)Array.Clear(a,side.StartsWith("B")?20:0,20);
            if(n=="hit"&&s>=1)for(int i=side.StartsWith("B")?0:20,k=i+20;i<k;i++)a[i]=Scale(a[i],"echo");
        }
        if(n=="shot"&&e.support&&(e.key=="pistol"||e.key=="rifle"||e.key=="smg"||e.key=="suppressed")){
            int percent=Math.Min(65,Gain("support"));
            // Keep the firing side's complete front/back pattern. Confine
            // support to two shoulder points per panel with a softer inner point.
            int edge=(l^flip)?0:3;
            for(int panel=0;panel<=20;panel+=20)for(int j=0;j<2;j++){
                int i=panel+(j==0?edge:edge==3?2:1);
                int echo=(a[i]*percent+50)/100;
                a[i^3]=Math.Max(0,Math.Min(a[i]-1,j==0?echo:echo/2));
            }
        }
        return a;
    }
    static string Key(string name){
        switch(name){
            case "shot":return weapon=="auto"?"rifle":weapon;
            case "hold":case "release":case "drag":case "struggle": return "grab";
            case "draw":case "stow":return "pack";
            case "pickup":return "pickup";
            default:return name;
        }
    }
    static int Stages(Effect e){
        switch(e.name){
            case "rush":return 17;
            case "injury":return 5;
            case "draw":case "stow":return 4;
            case "near":case "blast":return dynamicBlast?6:5;
            case "bang":case "flashbang":return 2;
            case "struggle":return 3;
            case "whiz":case "holster":case "reload":case "slide":case "bump":case "drag":case "kick":return 2;
            case "hit":return e.echo?3:1;
            case "shot":return (e.travel&&e.key!="suppressed"&&Gain("rear")>0)||e.key=="shotgun"||e.key=="precision"?2:1;
            default:return 1;
        }
    }
    static int Duration(Effect e){
        if(e.name=="injury"||e.name=="rush"){int s=e.stage%6;return s==0?65:s==1?55:s==2?65:s==3?55:s==4?80:e.stage==5?155:265;}
        if(e.name=="draw"||e.name=="stow")return 56;
        switch(e.name){
            case "blast":case "near":
                if(!dynamicBlast)return (e.stage==4?100:60)*Gain("decay")/100;
                return e.stage==0?45:(e.stage==1?90:e.stage==2?70:50)*Gain("decay")/100;
            case "bang":return e.stage==0?36:48;
            case "flashbang":return e.stage==0?25:35;
            case "reload":return e.stage==0?48:65;
            case "slide":return e.stage==0?35:48;
            case "bump":return e.stage==0?55:40;
            case "kick":return e.stage==0?100:70;
            case "shot":return e.travel&&e.stage==1&&e.key!="shotgun"&&e.key!="precision"?40:e.key=="smg"?40:e.key=="suppressed"?35:e.key=="pistol"?45:e.key=="precision"?105:e.key=="shotgun"?50:70;
            case "hit":return e.echo?(e.stage==0?55:e.stage==1?75:35):130;
            case "holster":return e.stage==0?78:52;
            case "stock":return 65;
            case "drag":return 95;
            case "struggle":return e.stage==1?45:78;
            case "pickup":return 40;
            case "whiz":return e.stage==0?36:32;
            case "hold":case "aim":return 48;
            case "grab":return 35;
            default:return 70;
        }
    }
    static void TestWear(){
        foreach(var hand in new[]{"L","R"})foreach(var action in new[]{"draw","stow"}){
            var e=new Effect{name=action,key=Key(action),side=hand};
            Check(e.key=="pack"&&Stages(e)==4);
            for(;e.stage<4;e.stage++){
                var a=Shape(e);int row=action=="draw"?3-e.stage:e.stage;
                Check(a[20+4*row+(hand=="L"?0:3)]>0&&a.Skip(20).Count(v=>v>0)==2);
            }
        }
        var beat=new Effect{name="injury",key="injury",side="L"};
        Check(Stages(beat)==5&&Shape(beat)[1]>Shape(beat)[0]);
        for(;beat.stage<5;beat.stage++){
            var a=Shape(beat);
            Check(a.Skip(20).Sum()==0&&a.Where((v,i)=>i%4>=2).Sum()==0);
            Check((a.Sum()==0)==(beat.stage==2));
        }
    }
    static void TestResponses(){
        var profiles=new HashSet<string>();
        var tap=new Effect{name="stock",key="stock",side="R"};
        Check(stockAssist&&firmStock&&Gain("hit")==140);stockAssist=firmStock=false;
        int normal=Shape(tap).Max();
        Check(!stockAssist&&!firmStock);
        firmStock=stockAssist=true;
        Check(Shape(tap).Max()>normal && Shape(tap)[0]==0);
        string enhanced=CaptureSettings();
        ApplySettings(enhanced.Replace("stockAssist=1","stockAssist=0").Replace("firmStock=1","firmStock=0").Replace("gain.hit=140","gain.hit=100"));
        Check(!stockAssist&&!firmStock&&Gain("hit")==100);
        UpgradeDefaults();Check(stockAssist&&firmStock&&Gain("hit")==140);
        SetGain("hit",80);UpgradeDefaults();Check(Gain("hit")==80);
        ApplySettings(null);Check(firmStock&&stockAssist);
        ApplySettings(enhanced);Check(firmStock&&stockAssist);
        ApplySettings(enhanced.Replace("stockAssist=1","").Replace("firmStock=1",""));Check(firmStock&&stockAssist);
        foreach(string key in guns){
            var e=new Effect{name="shot",key=key,side="R"};
            int[] p=Shape(e);
            Check(p.Max()>0&&p.Max()<=85);
            profiles.Add(String.Join(",",p)+"/"+Duration(e));
        }
        Check(profiles.Count==6);
        foreach(string h in new[]{"L","R"})foreach(string k in new[]{"rifle","pistol"})foreach(bool reverse in new[]{true,false}){
            flip=reverse;
            int outer=((h=="L")^flip)?0:3;
            var test=new Effect{name="shot",key=k,side=h,support=true};
            int[] frame=Shape(test);
            Check(frame[outer]>frame[outer^3]&&frame[outer^3]>0);
            Check(frame[outer+4]>0&&frame[(outer^3)+4]==0);
            test.travel=true;test.stage=1;frame=Shape(test);
            Check(frame[20+outer]>frame[20+(outer^3)]&&frame[20+(outer^3)]>0);
            Check(frame.Take(20).Sum()==0&&frame[24+(outer^3)]==0);
            test.stage=0;test.travel=false;
            SetGain("support",0);Check(Shape(test)[outer^3]==0);SetGain("support",35);
        }
        flip=false;
        foreach(string gun in new[]{"pistol","rifle"})foreach(string hand in new[]{"L","R"})
        foreach(bool travel in new[]{true,false}){
            var e=new Effect{name="shot",key=gun,side=hand,travel=travel};
            Check(Duration(e)==(gun=="pistol"?45:70));
            for(;e.stage<Stages(e);e.stage++){
                int[] shot=Shape(e);Check(shot.Max()>0);
                for(int k=0;k<40;k++)if((hand=="L")!=(k%4<2))Check(shot[k]==0);
            }
        }
        var brush=new Effect{name="whiz",key="whiz",side="FL"};
        Check(Stages(brush)==2 && Shape(brush)[0]>0 && Shape(brush).Count(i=>i>0)==1);
        brush.stage=1;Check(Shape(brush)[1]>0 && Shape(brush).Count(i=>i>0)==1);
        brush.side="BR";Check(Shape(brush)[22]>0 && Shape(brush).Count(i=>i>0)==1);
        brush.side="L";Check(Shape(brush)[1]>0 && Shape(brush)[21]>0 && Shape(brush).Count(i=>i>0)==2);
        flip=true;Check(Shape(brush)[2]>0 && Shape(brush)[22]>0);flip=false;
        brush.side="B";Check(Shape(brush)[21]>0 && Shape(brush)[22]>0 && Shape(brush).Count(i=>i>0)==2);
        directional=false;Check(Shape(brush).Count(i=>i>0)==4);directional=true;
        Check(Lane(brush)!=Lane(new Effect{name="hit"})&&Lane(brush)!=Lane(new Effect{name="stock"}));
        SetGain("whiz",0);Check(Shape(brush).Max()==0);SetGain("whiz",100);
        var x=new Effect{name="blast",key="blast",side="U"};
        var close=new Effect{name="blast",key="blast",side="U",power=150};
        Check(Shape(close).Max()>Shape(x).Max()&&Shape(close).Max()<=85);
        var y=new Effect{name="shot",key="rifle",side="L"};
        x.frame=Shape(x);y.frame=Shape(y);
        var mixed=Composite(new List<Effect>{x,y});
        Check(mixed[0]>=y.frame[0]&&mixed[11]==x.frame[11]&&mixed.Max()<=85);
        foreach(string name in new[]{"holster","reload","slide","bump","grab","hold","drag","struggle","release","aim","pickup","whiz","kick","blast","near","bang","flashbang","hit","optic","stock"}){
            var e=new Effect{name=name,key=Key(name),side="L",echo=true};
            for(int i=0;i<Stages(e);i++){
                e.stage=i;var frame=Shape(e);
                Check(frame.Length==40&&frame.Max()>0&&frame.Max()<=85&&Duration(e)>0);
                if(name=="holster")Check(frame[5]==frame[6]&&frame[5]>0&&frame.Skip(20).Sum()==0);
                if(name=="kick"&&i==1)Check(frame.Take(20).Sum()==0&&frame.Skip(20).Sum()>0);
            }
        }
        Check(!gripAssist);
        detected=ready=true;Grip("TVR1 GRIP L DOWN");Check(queued.Count==0);
        gripAssist=true;
        foreach(string action in new[]{"DOWN","HOLD","UP"})Grip("TVR1 GRIP L "+action);
        Check(String.Join(",",queued.Select(q=>q.name))=="grab,hold,release");
        ClearEffects();gripAssist=detected=ready=false;
        string file=Path.GetTempFileName();
        try{
            var reader=new EventLog(file);int hits=0;
            string[] names={"RELOAD","SLIDE","BUMP","NVG","AIM","PISTOL","GRAB","HOLD","DRAG","STRUGGLE","RELEASE","PICKUP","SMG","RIFLE","SHOTGUN","PRECISION","SUPPRESSED","WHIZ"};
            long stamp=(DateTime.UtcNow.Ticks-621355968000000000L)/10000000;
            File.AppendAllLines(file,names.Select((name,i)=>"TVR2 "+stamp+" "+i+" "+name+" L"));
            reader.Poll((n,s)=>{Check(n==names[hits++].ToLowerInvariant()&&s=="L");});
            Check(hits==names.Length);
        }finally{File.Delete(file);}
        Console.WriteLine("PASS  6 weapon signatures, staged effects, grip opt-in and 18 adapter event types");
    }
}

using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;
partial class Bridge {
    static readonly Queue<string> journal=new Queue<string>();
    static void Note(string origin,string cue,string result,long start){
        var now=DateTime.Now;
        long delay=Math.Max(0,Now-start);
        string row=now.AddMilliseconds(-delay).ToString("HH:mm:ss.fff")+" | "+origin+" | "+cue+" | "+result+" +"+delay+" ms";
        lock(journal){while(journal.Count>=150)journal.Dequeue();journal.Enqueue(row);}
    }
    static string[] History(){lock(journal)return journal.Reverse().ToArray();}
    static readonly string[] guns={"pistol","smg","rifle","shotgun","precision","suppressed"};
    static bool Gun(string n){return Array.IndexOf(guns,n)>=0;}
    static void Preview(string name){
        if(!detected||paused){Note("Preview",name,"Filtered: pair vest and resume",Now);return;}
        QueueCue(name,"U","Preview");
    }
    static bool Grip(string s){
        if(!s.StartsWith("GRV1 GRIP "))return false;
        var a=s.Split(' ');
        if(a.Length!=4||(a[2]!="L"&&a[2]!="R"&&a[2]!="U"))return true;
        string n=a[3]=="DOWN"?"grab":a[3]=="UP"?"release":a[3]=="HOLD"?"hold":null;
        if(n!=null&&ready&&gripAssist)QueueCue(n,a[2],"Grip estimate");
        return true;
    }
    static int Scale(int p,string k){return Math.Min(85,p*Gain(k)/100);}
    static int[] Shape(Effect e){
        string n=e.name,side=e.side;
        int s=e.stage,p=Scale(strength,e.key);
        if(n=="hit"&&!directional)side="U";
        bool l=side=="U"?stockLeft:side.EndsWith("L");
        int c=(l^flip)?0:2;
        int[] a=new int[40];
        if(n=="shot"){
            if(e.travel)return Pattern("shot",s,side,p);
            if(e.key=="pistol"||e.key=="suppressed"||e.key=="smg"){
                a[c]=p;a[c+1]=p*2/3;a[c+4]=p/2;
                if(e.key!="suppressed")a[20+c]=p/3;
            }else if(e.key=="shotgun"||e.key=="precision"){
                foreach(int i in new[]{0,1,4,5,8,9})a[(s==0?0:20)+c+i]=i>=8?p/2:p;
                if(e.key=="shotgun")foreach(int i in new[]{5,6,9,10})a[20*s+i]=Math.Max(a[20*s+i],p*2/3);
            }else return Pattern("recoil",s,side,p);
        }else if(n=="kick"&&s==1){
            for(int i=32;i<40;i++)a[i]=p*45/100;
        }else if(n=="aim"||n=="pickup"||n=="grab"||n=="hold"||n=="release"||n=="handling"){
            int q=n=="hold"?p/4:n=="release"?p/3:n=="aim"?p/2:n=="pickup"?p*2/3:p;
            a[c]=q;a[c+1]=q;a[4+c]=q*2/3;
            if(n=="grab"||n=="hold"){a[c+5]=q;a[c+9]=q/2;a[c+20]=q/3;}
        }else if(n=="drag"||n=="struggle"){
            int j=((s%2==0)^(c==0))?3:0;
            int q=n=="drag"?p*2/3:(s==1?p/2:p);
            a[8+j]=a[28+j]=q;a[12+j]=q/2;
        }else if(n=="whiz"){
            if(!directional) c=0;
            int j=(side.StartsWith("B")?20:0)+(c==0?0:3);
            a[j]=p/2;a[j+4]=p/3;
            if(!directional||side=="U")a[j+(c==0?3:-3)]=p/2;
        }else{
            a=Pattern(n,s,side,p);
            if(n=="hit"&&s==1)for(int i=side.StartsWith("B")?0:20,k=i+20;i<k;i++)a[i]=Scale(a[i],"echo");
        }
        return a;
    }
    static string Key(string name){
        switch(name){
            case "shot":return weapon=="auto"?"rifle":weapon;
            case "hold":case "release":case "drag":case "struggle": return "grab";
            case "pickup":return "pickup";
            default:return name;
        }
    }
    static int Stages(Effect e){
        switch(e.name){
            case "near":case "blast":return 5;
            case "struggle":return 3;
            case "drag":case "kick":return 2;
            case "hit":return e.echo?2:1;
            case "shot":return e.travel||e.key=="shotgun"||e.key=="precision"?2:1;
            default:return 1;
        }
    }
    static int Duration(Effect e){
        switch(e.name){
            case "blast":case "near":return (e.stage==4?100:60)*Gain("decay")/100;
            case "kick":return e.stage==0?105:70;
            case "shot":return e.travel?(e.stage==0?55:85):e.key=="smg"?43:e.key=="suppressed"?45:e.key=="pistol"?58:e.key=="precision"?105:e.key=="shotgun"?85:80;
            case "hit":return e.echo?55:130;
            case "stock":return 125;
            case "drag":return 95;
            case "struggle":return e.stage==1?45:78;
            case "hold":case "pickup":case "whiz":case "aim":return 48;
            case "grab":return 105;
            default:return 70;
        }
    }
    static void TestResponses(){
        var profiles=new HashSet<string>();
        foreach(string key in guns){
            var e=new Effect{name="shot",key=key,side="R"};
            int[] p=Shape(e);
            Check(p.Max()>0&&p.Max()<=85);
            profiles.Add(String.Join(",",p)+"/"+Duration(e));
        }
        Check(profiles.Count==6);
        foreach(string name in new[]{"grab","hold","drag","struggle","release","aim","pickup","whiz","kick","blast","near","hit","optic","stock"}){
            var e=new Effect{name=name,key=Key(name),side="L",echo=true};
            for(int i=0;i<Stages(e);i++){
                e.stage=i;var frame=Shape(e);
                Check(frame.Length==40&&frame.Max()>0&&frame.Max()<=85&&Duration(e)>0);
                if(name=="kick"&&i==1)Check(frame.Take(20).Sum()==0&&frame.Skip(20).Sum()>0);
            }
        }
        Check(!gripAssist);
        detected=ready=true;Grip("GRV1 GRIP L DOWN");Check(queued.Count==0);
        gripAssist=true;
        foreach(string action in new[]{"DOWN","HOLD","UP"})Grip("GRV1 GRIP L "+action);
        Check(String.Join(",",queued.Select(q=>q.name))=="grab,hold,release");
        ClearEffects();gripAssist=detected=ready=false;
        string file=Path.GetTempFileName();
        try{
            var reader=new EventLog(file);int hits=0;
            string[] names={"AIM","PISTOL","GRAB","HOLD","DRAG","STRUGGLE","RELEASE","PICKUP","SMG","RIFLE","SHOTGUN","PRECISION","SUPPRESSED","WHIZ"};
            long stamp=(DateTime.UtcNow.Ticks-621355968000000000L)/10000000;
            File.AppendAllLines(file,names.Select((name,i)=>"GRV2 "+stamp+" "+i+" "+name+" L"));
            reader.Poll((n,s)=>{Check(n==names[hits++].ToLowerInvariant()&&s=="L");});
            Check(hits==names.Length);
        }finally{File.Delete(file);}
        Console.WriteLine("PASS  6 weapon signatures, staged effects, grip opt-in and 14 adapter event types");
    }
}


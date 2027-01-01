using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
partial class Bridge {
    static readonly string[] gainKeys={"pistol","smg","rifle","shotgun","precision","suppressed","stock","hit","echo","kick","grab","handling","optic","aim","blast","near","decay","whiz","rapid","pickup","threshold","rear","pressure","rebound","retrigger","bang","flashbang","support","reload","slide","bump","holster","injury","pack","rush","hands","pull"};
    static readonly string[] weaponKeys={"auto","pistol","smg","rifle","shotgun","precision","suppressed"};
    static volatile string weapon="auto";
    static volatile bool directional=true,gripAssist=false;
    static volatile string handMode="auto";
    static volatile bool rushOn=true,injuryOn=true,packOn=true,burstGuard=true,saveReview,holsterAssist,stockAssist=true,firmStock=true,faceOn,headPresent;
    static volatile bool dynamicBlast=true,strictShots=false,rawHandling=false;
    static int DefaultGain(string k){
        switch(k){
            case "hit":return 140;
            case "support":return 35;
            case "reload":return 45;
            case "slide":return 40;
            case "rush":return 45;
            case "injury":return 55;
            case "pack":return 65;
            case "holster":return 110;
            case "bump":return 50;
            case "pistol":return 70;
            case "smg":return 65;
            case "rear":case "suppressed":return 45;
            case "stock":case "rebound":return 35;
            case "pressure":return 60;
            case "kick":return 75;
            case "grab":return 50;
            case "aim":return 50;
            case "pull":return 125;
            case "pickup":return 75;
            case "echo":return 85;
            default:return 100;
        }
    }
    static readonly int[] gains=Array.ConvertAll(gainKeys,DefaultGain);
    static int MinimumGain(string k){return k=="rapid"||k=="threshold"||k=="decay"||k=="retrigger"?50:0;}
    static int Gain(string name){
        int i=Array.IndexOf(gainKeys,name);
        return i<0?100:Volatile.Read(ref gains[i]);
    }
    static int MaxGain(string key){return key=="hands"?200:key=="support"?65:150;}
    static void SetGain(string key,int value){
        int i=Array.IndexOf(gainKeys,key);
        if(i>=0)Volatile.Write(ref gains[i],Math.Max(MinimumGain(key),Math.Min(MaxGain(key),value)));
    }
    static readonly string configDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TAVVest","1.0.0");
    static readonly string configFile=Path.Combine(configDir,"current.ini");
    static string vestSlot="General";
    static bool ValidSlot(string slot){return slot=="General"||slot=="X40"||slot=="Pro";}
    static string SlotFile(string slot){
        if(!ValidSlot(slot))throw new InvalidDataException("Unknown vest profile.");
        return Path.Combine(configDir,"Vest-"+slot+".ini");
    }
    static string CurrentConfig(){return "vest="+vestSlot+Environment.NewLine+CaptureSettings();}
    static void SwitchSlot(string slot){
        if(slot==vestSlot)return;
        string path=SlotFile(slot);
        string previous=CaptureSettings();
        string target=File.Exists(path)?File.ReadAllText(path):previous;
        string oldSlot=vestSlot;
        WriteConfig(SlotFile(oldSlot),previous);
        try{
            ApplySettings(target);
            vestSlot=slot;
            WriteConfig(configFile,CurrentConfig());
        }catch{vestSlot=oldSlot;ApplySettings(previous);throw;}
    }
    static readonly string profileDir=Path.Combine(configDir,"Profiles");
    static bool settingsLoaded;
    static string settingsError="";
    static string ProfileFile(string name){
        if(!Regex.IsMatch(name,@"\A[\p{L}\p{Nd}][\p{L}\p{Nd} _-]{0,39}\z") ||
           Regex.IsMatch(name,@"^(CON|NUL|AUX|PRN|COM[0-9]|LPT[0-9])$",RegexOptions.IgnoreCase))
            throw new ArgumentException("Use 1 to 40 letters, digits, spaces, hyphens or underscores. Start with a letter or number.");
        return Path.Combine(profileDir,name+".ini");
    }
    static readonly string[] switchNames={"flip","audio","stockLeft","echo","through","flash","light","directional","gripAssist","dynamicBlast","strictShots","rawHandling"};
    static string CaptureSettings(){
        var s=new StringBuilder();
        s.AppendLine("format=2").AppendLine("strength="+strength).AppendLine("weapon="+weapon).AppendLine("handMode="+handMode);
        bool[] flags={flip,enabled,stockLeft,echoOn,through,flashOn,light,directional,gripAssist,dynamicBlast,strictShots,rawHandling};
        for(int i=0;i<flags.Length;i++)s.AppendLine(switchNames[i]+"="+(flags[i]?"1":"0"));
        foreach(var key in gainKeys)s.AppendLine("gain."+key+"="+Gain(key));
        s.AppendLine("rushOn="+(rushOn?"1":"0"));
        s.AppendLine("injuryOn="+(injuryOn?"1":"0")).AppendLine("packOn="+(packOn?"1":"0"));
        s.AppendLine("burstGuard="+(burstGuard?"1":"0")).AppendLine("saveReview="+(saveReview?"1":"0"));
        s.AppendLine("holsterAssist="+(holsterAssist?"1":"0"));
        s.AppendLine("stockAssist="+(stockAssist?"1":"0")).AppendLine("firmStock="+(firmStock?"1":"0"));
        return s.ToString();
    }
    static void ApplySettings(string data){
        var d=new Dictionary<string,string>();
        if(data!=null){
            foreach(var line in data.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
                int pos=line.IndexOf('=');
                if(pos<=0)throw new InvalidDataException("Invalid profile entry.");
                d.Add(line.Substring(0,pos),line.Substring(pos+1));
            }
            if(!d.ContainsKey("format")||d["format"]!="2")throw new InvalidDataException("Unknown profile format.");
        }
        Func<string,int,int,int,int> number=(k,def,min,max)=>{
            if(data==null)return def;
            int v;
            if(!d.ContainsKey(k)||!int.TryParse(d[k],out v)||v<min||v>max)
                throw new InvalidDataException("Invalid profile field "+k);
            return v;
        };
        string choice=data==null?"auto":d["weapon"],hand=data==null?"auto":d["handMode"];
        if(hand!="auto"&&hand!="L"&&hand!="R")throw new InvalidDataException("Unknown trigger hand.");
        if(Array.IndexOf(weaponKeys,choice)<0)throw new InvalidDataException("Unknown weapon.");
        bool rush=!d.ContainsKey("rushOn")||number("rushOn",0,0,1)==1;
        bool injury=!d.ContainsKey("injuryOn")||number("injuryOn",0,0,1)==1;
        bool pack=!d.ContainsKey("packOn")||number("packOn",0,0,1)==1;
        bool guard=!d.ContainsKey("burstGuard")||number("burstGuard",0,0,1)==1;
        bool review=d.ContainsKey("saveReview")&&number("saveReview",0,0,1)==1;
        bool stow=d.ContainsKey("holsterAssist") && number("holsterAssist",0,0,1)==1;
        bool assist=!d.ContainsKey("stockAssist") || number("stockAssist",0,0,1)==1;
        bool firm=!d.ContainsKey("firmStock") || number("firmStock",0,0,1)==1;
        int level=number("strength",25,10,85);
        bool[] flags={false,true,false,true,false,false,true,true,true,true,false,false};
        for(int i=0;i<flags.Length;i++)flags[i]=number(switchNames[i],flags[i]?1:0,0,1)==1;
        int[] values=Array.ConvertAll(gainKeys,k=>!d.ContainsKey("gain."+k) && (k=="rush"||k=="injury"||k=="pack"||k=="holster"||k=="reload"||k=="slide"||k=="bump"||k=="support")?DefaultGain(k):number("gain."+k,DefaultGain(k),MinimumGain(k),MaxGain(k)));
        for(int i=0;i<values.Length;i++)Volatile.Write(ref gains[i],values[i]);
        rushOn=rush;injuryOn=injury;packOn=pack;burstGuard=guard;saveReview=review;holsterAssist=stow;stockAssist=assist;firmStock=firm;weapon=choice;strength=level;flip=flags[0];enabled=flags[1];stockLeft=flags[2];echoOn=flags[3];
        through=flags[4];flashOn=flags[5];light=flags[6];directional=flags[7];gripAssist=flags[8];
        dynamicBlast=flags[9];strictShots=flags[10];rawHandling=flags[11];handMode=hand;
    }
    static void WriteConfig(string path,string data){
        if(mock)return;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,data,new UTF8Encoding(false));
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    static void UpgradeDefaults(){
        stockAssist=firmStock=true;
        if(Gain("hit")==100)SetGain("hit",140);
    }
    static void LoadStartupSettings(){
        if(settingsLoaded||mock)return;
        settingsLoaded=true;
        try{
            gripAssist=true;
            var previous=Path.Combine(Path.GetDirectoryName(configDir),"1.5.4","current.ini");
            if(!File.Exists(previous))previous=Path.Combine(Path.GetDirectoryName(configDir),"1.5.3","current.ini");
            if(!File.Exists(previous))previous=Path.Combine(Path.GetDirectoryName(configDir),"1.5.2","current.ini");
            bool legacyDefaults=!File.Exists(previous);
            if(legacyDefaults)previous=Path.Combine(Path.GetDirectoryName(configDir),"1.5.1","current.ini");
            if(!File.Exists(previous))previous=Path.Combine(Path.GetDirectoryName(configDir),"1.5.0","current.ini");
            if(File.Exists(configFile)||File.Exists(previous)){
                bool upgrade=!File.Exists(configFile);
                string data=File.ReadAllText(upgrade?previous:configFile);
                Match m=Regex.Match(data,@"\Avest=([^\r\n]+)");
                if(!ValidSlot(m.Groups[1].Value))throw new InvalidDataException("Unknown vest profile.");
                ApplySettings(data);vestSlot=m.Groups[1].Value;
                if(upgrade){
                    if(legacyDefaults)UpgradeDefaults();
                    WriteConfig(configFile,CurrentConfig());
                }
            }else{
                string legacy=Path.Combine(Path.GetDirectoryName(configDir),"1.4.0","current.ini");
                if(File.Exists(legacy)){
                    foreach(string line in File.ReadAllLines(legacy)){
                        int value;
                        if(line.StartsWith("strength=",StringComparison.Ordinal)&&int.TryParse(line.Substring(9),out value)&&value>=10&&value<=85){
                            strength=value;break;
                        }
                    }
                }
                WriteConfig(configFile,CurrentConfig());
            }
        }
        catch(Exception ex){settingsError="Could not load settings. "+ex.Message;}
    }
}

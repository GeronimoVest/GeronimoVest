using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
partial class Bridge {
    static readonly string[] gainKeys={"pistol","smg","rifle","shotgun","precision","suppressed","stock","hit","echo","kick","grab","handling","optic","aim","blast","near","decay","whiz","rapid","pickup","threshold"};
    static readonly string[] weaponKeys={"auto","pistol","smg","rifle","shotgun","precision","suppressed"};
    static volatile string weapon="auto";
    static volatile bool directional=true,gripAssist=false;
    static readonly int[] gains=Array.ConvertAll(gainKeys,k=>k=="shotgun"?125:100);
    static int MinimumGain(string k){return k=="rapid"||k=="threshold"||k=="decay"?50:0;}
    static int Gain(string name){
        int i=Array.IndexOf(gainKeys,name);
        return i<0?100:Volatile.Read(ref gains[i]);
    }
    static void SetGain(string key,int value){
        int i=Array.IndexOf(gainKeys,key);
        if(i>=0)Volatile.Write(ref gains[i],Math.Max(MinimumGain(key),Math.Min(150,value)));
    }
    static readonly string configDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GeronimoVest","1.4.0");
    static readonly string configFile=Path.Combine(configDir,"current.ini");
    static readonly string profileDir=Path.Combine(configDir,"Profiles");
    static bool settingsLoaded;
    static string settingsError="";
    static string ProfileFile(string name){
        if(!Regex.IsMatch(name,@"\A[\p{L}\p{Nd}][\p{L}\p{Nd} _-]{0,39}\z") ||
           Regex.IsMatch(name,@"^(CON|NUL|AUX|PRN|COM[0-9]|LPT[0-9])$",RegexOptions.IgnoreCase))
            throw new ArgumentException("Use 1 to 40 letters, digits, spaces, hyphens or underscores. Start with a letter or number.");
        return Path.Combine(profileDir,name+".ini");
    }
    static readonly string[] switchNames={"flip","audio","stockLeft","echo","through","flash","light","directional","gripAssist"};
    static string CaptureSettings(){
        var s=new StringBuilder();
        s.AppendLine("format=1").AppendLine("strength="+strength).AppendLine("weapon="+weapon);
        bool[] flags={flip,enabled,stockLeft,echoOn,through,flashOn,light,directional,gripAssist};
        for(int i=0;i<flags.Length;i++)s.AppendLine(switchNames[i]+"="+(flags[i]?"1":"0"));
        foreach(var key in gainKeys)s.AppendLine("gain."+key+"="+Gain(key));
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
            if(!d.ContainsKey("format")||d["format"]!="1")throw new InvalidDataException("Unknown profile format.");
        }
        Func<string,int,int,int,int> number=(k,def,min,max)=>{
            if(data==null)return def;
            int v;
            if(!d.ContainsKey(k)||!int.TryParse(d[k],out v)||v<min||v>max)
                throw new InvalidDataException("Invalid profile field "+k);
            return v;
        };
        string choice=data==null?"auto":d["weapon"];
        if(Array.IndexOf(weaponKeys,choice)<0)throw new InvalidDataException("Unknown weapon.");
        int level=number("strength",25,10,85);
        bool[] flags={false,true,false,true,false,false,true,true,false};
        for(int i=0;i<flags.Length;i++)flags[i]=number(switchNames[i],flags[i]?1:0,0,1)==1;
        int[] values=Array.ConvertAll(gainKeys,k=>number("gain."+k,k=="shotgun"?125:100,MinimumGain(k),150));
        for(int i=0;i<values.Length;i++)Volatile.Write(ref gains[i],values[i]);
        weapon=choice;strength=level;flip=flags[0];enabled=flags[1];stockLeft=flags[2];echoOn=flags[3];
        through=flags[4];flashOn=flags[5];light=flags[6];directional=flags[7];gripAssist=flags[8];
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
    static void LoadStartupSettings(){
        if(settingsLoaded||mock)return;
        settingsLoaded=true;
        try{if(File.Exists(configFile))ApplySettings(File.ReadAllText(configFile));}
        catch(Exception ex){settingsError="Could not load settings. "+ex.Message;}
    }
}



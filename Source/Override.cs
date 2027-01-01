using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;

// Session-only exclusion. Never move, replace, patch or write the game's plug-in.
internal sealed class NativeOverride : IDisposable {
    const string Title="Tactical Assault VR";
    const string Plugin="bhaptics_library.dll";
    FileStream hold;
    internal bool Active {get{return hold!=null;}}
    static IEnumerable<string> Libraries(){
        string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        if(String.IsNullOrEmpty(steam))yield break;
        yield return steam;
        string list=Path.Combine(steam,"steamapps","libraryfolders.vdf");
        if(File.Exists(list))foreach(string line in File.ReadLines(list)){
            Match m=Regex.Match(line,"^\\s*\"path\"\\s*\"([^\"]+)\"");
            if(m.Success)yield return m.Groups[1].Value.Replace(@"\\",@"\");
        }
    }
    internal static string Locate(){
        foreach(string root in Libraries()){
            if(!Path.IsPathRooted(root))continue;
            string apps=Path.Combine(root,"steamapps");
            string dir=Path.Combine(apps,"common",Title);
            string dll=Path.Combine(dir,Title+"_Data","Plugins","x86_64",Plugin);
            if(File.Exists(Path.Combine(apps,"appmanifest_2314160.acf")) &&
               File.Exists(Path.Combine(dir,Title+".exe")) && File.Exists(dll))return Path.GetFullPath(dll);
        }
        throw new FileNotFoundException("Steam installation or native bHaptics plug-in not found.");
    }
    internal static bool Running(){
        var games=Process.GetProcessesByName(Title);
        foreach(var game in games)game.Dispose();
        return games.Length>0;
    }
    internal static bool NativeLoaded(){
        var games=Process.GetProcessesByName(Title);
        try{
            if(games.Length!=1)throw new IOException("Expected one game process.");
            foreach(ProcessModule module in games[0].Modules)
                if(String.Equals(module.ModuleName,Plugin,StringComparison.OrdinalIgnoreCase))return true;
            return false;
        }finally{foreach(var g in games)g.Dispose();}
    }
    internal void Begin(){
        if(Running())throw new IOException("Exit Tactical Assault VR before launching with override.");
        Take(Locate());
        if(Running()){Dispose();throw new IOException("Game started during setup. Relaunch from this window.");}
    }
    void Take(string file){
        if(Active)throw new InvalidOperationException("Already armed.");
        hold=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.None);
    }
    public void Dispose(){if(hold!=null){hold.Dispose();hold=null;}}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr LoadLibrary(string name);
    [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr handle);
    internal static void Test(){
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".dll");
        File.Copy(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OpenXR","TAVLayer.dll"),file);
        try{
            using(var session=new NativeOverride()){
                session.Take(file);
                var h=LoadLibrary(file);
                if(h!=IntPtr.Zero){FreeLibrary(h);throw new Exception("Plug-in exclusion failed.");}
                Console.WriteLine("PASS  Temporary test DLL load blocked, Windows error "+Marshal.GetLastWin32Error());
            }
            var restored=LoadLibrary(file);
            if(restored==IntPtr.Zero)throw new Exception("Test DLL load failed after release.");
            FreeLibrary(restored);
            Console.WriteLine("PASS  Test DLL loads again after release");
        }finally{File.Delete(file);}
    }
}

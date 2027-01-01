using System;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;

// Call on one thread at about 20 Hz with one instance per mode.
// Damage estimation also requires a recent shot. Green tint is an NVG estimate.
public sealed class DamageFlash
{
    const int W=5, H=25;
    readonly int[] dots = new int[W*2*H];
    readonly StringBuilder path = new StringBuilder(1024);
    IntPtr previousWindow;
    long lastPoll;
    int previousLeft, previousRight, clear, cooldown;
    int greenFrames, transition;
    bool armed, initialized;

    // No desktop DC, PrintWindow, inactive window capture, screenshots or files.
    // Read two narrow strips from the foreground game's own client DC.
    public int BilateralRed {get;private set;}
    public int PulseLevel {get;private set;}
    InjuryPulse pulse;PaleBlur blur;
    public bool NearMiss {get;private set;}
    long pulseTime;
    public int PollPulse(int pid,long t){
        pulseTime=t;BilateralRed=0;PulseLevel=0;NearMiss=false;
        if(pulse==null)pulse=new InjuryPulse();
        Sample(pid,false);
        return PulseLevel;
    }
    public bool Poll(int gamePid) { return Sample(gamePid,false); }
    public bool PollGreen(int gamePid) { return Sample(gamePid,true); }
    bool Sample(int gamePid,bool green)
    {
        IntPtr window = GetForegroundWindow();
        long now=Stopwatch.GetTimestamp();
        if (window!=previousWindow || now-lastPoll>Stopwatch.Frequency/4) initialized=false;
        previousWindow=window;
        lastPoll=now;
        if (gamePid<=0 || window==IntPtr.Zero || !Matches(window,gamePid) || IsIconic(window))
            return Disarm();
        try
        {
            if(!IsGame(gamePid)) return Disarm();
            Rect rect;
            if (!GetClientRect(window,out rect) || rect.right<320 || rect.bottom<180) return Disarm();
            if (!ReadEdges(window,gamePid,rect.right,rect.bottom,green)) return Disarm();
            if(pulse!=null){
                if(!initialized){pulse=new InjuryPulse();blur=new PaleBlur();initialized=true;}
                NearMiss=blur.Push(dots,pulseTime);
                int left=0,right=0;
                for(int i=0;i<dots.Length;i++){
                    int p=dots[i],d=((p>>16)&255)-Math.Max(p&255,(p>>8)&255);
                    if(i%(2*W)<W)left+=d;else right+=d;
                }
                BilateralRed=Math.Min(left,right)/(W*H);
                PulseLevel=pulse.Push((int)Math.Round(left/(double)(W*H)),(int)Math.Round(right/(double)(W*H)),pulseTime);
                return PulseLevel>0;
            }
            return green ? AnalyzeGreen(dots) : Analyze(dots);
        }
        catch (ArgumentException) { return Disarm(); }
        catch (InvalidOperationException) { return Disarm(); }
        catch (System.ComponentModel.Win32Exception) { return Disarm(); }
        finally { Array.Clear(dots,0,dots.Length); }
    }

    bool Disarm() { initialized=false; return false; }

    bool IsGame(int pid)
    {
        IntPtr handle=OpenProcess(0x1000,false,pid);
        if(handle==IntPtr.Zero) return false;
        try
        {
            int size=path.Capacity;
            if(!QueryFullProcessImageName(handle,0,path,ref size)) return false;
            string name=System.IO.Path.GetFileName(path.ToString());
            return String.Equals(name,"Tactical Assault VR.exe",StringComparison.OrdinalIgnoreCase);
        }
        finally { path.Clear(); CloseHandle(handle); }
    }

    static bool Matches(IntPtr window,int gamePid)
    {
        uint pid;
        return window==GetForegroundWindow() && GetWindowThreadProcessId(window,out pid)!=0 && pid==(uint)gamePid;
    }

    bool ReadEdges(IntPtr window,int gamePid,int width,int height,bool green)
    {
        // DCX_CACHE | DCX_CLIPSIBLINGS | DCX_CLIPCHILDREN.
        IntPtr src=GetDCEx(window,IntPtr.Zero,0x1A);
        if(src==IntPtr.Zero) return false;
        IntPtr mem=IntPtr.Zero, bmp=IntPtr.Zero, old=IntPtr.Zero;
        try
        {
            mem=CreateCompatibleDC(src);
            if(mem==IntPtr.Zero || SetStretchBltMode(mem,3)==0) return false; // COLORONCOLOR
            BitmapInfo info=new BitmapInfo { size=40, width=2*W, height=-H, planes=1, bits=32 };
            IntPtr ptr;
            bmp=CreateDIBSection(src,ref info,0,out ptr,IntPtr.Zero,0);
            if(bmp==IntPtr.Zero || ptr==IntPtr.Zero) return false;
            old=SelectObject(mem,bmp);
            if(old==IntPtr.Zero || old==new IntPtr(-1)) return false;
            int x=width/96, y=height*15/54, w=width*W/96, h=height*H/54;
            if(green) x=width/4-w/2;
            if(!Matches(window,gamePid) ||
                !StretchBlt(mem,0,0,W,H,src,x,y,w,h,0x00CC0020) ||
                !StretchBlt(mem,W,0,W,H,src,width-x-w,y,w,h,0x00CC0020) ||
                !GdiFlush() || !Matches(window,gamePid)) return false;
            Marshal.Copy(ptr,dots,0,dots.Length);
            return true;
        }
        finally
        {
            if(old!=IntPtr.Zero && old!=new IntPtr(-1)) SelectObject(mem,old);
            if(bmp!=IntPtr.Zero) DeleteObject(bmp);
            if(mem!=IntPtr.Zero) DeleteDC(mem);
            ReleaseDC(window,src);
        }
    }

    // A green circular view can cover only half of each inner strip.
    // Establish a neutral baseline first. Ignore entry into an already
    // green scene, one-sided glints, single frames and sustained tint.
    internal bool AnalyzeGreen(int[] pixels)
    {
        int left=0,right=0;
        for(int i=0;i<pixels.Length;i++){
            int p=pixels[i], g=(p>>8)&255;
            if(g-Math.Max(p&255,(p>>16)&255)<30)continue;
            if(i%(2*W)<W)left++;else right++;
        }
        if(!initialized){
            initialized=true;armed=false;
            clear=cooldown=greenFrames=transition=0;
        }
        if(cooldown>0)--cooldown;
        if(left<10 && right<10){
            greenFrames=transition=0;
            if(clear<6)++clear;
            if(clear>=6 && cooldown==0)armed=true;
            return false;
        }
        clear=0;
        // Both sides must turn green within half a second of neutral.
        // A lingering one-sided green view must not keep the trigger armed.
        if(transition<11)++transition;
        if(transition>10)armed=false;
        if(left<45 || right<45){greenFrames=0;return false;}
        if(!armed || ++greenFrames<2)return false;
        armed=false;greenFrames=0;cooldown=40;
        return true;
    }

    public static bool GreenSelfTest()
    {
        var state=new DamageFlash();
        var neutral=new int[2*W*H];
        var single=new int[neutral.Length];
        var green=new int[neutral.Length];
        for(int i=0;i<green.Length;i++){
            if(i%(2*W)<W)single[i]=0x207820;
            if(i<green.Length/2)green[i]=0x207820;
        }
        for(int i=0;i<10;i++)if(state.AnalyzeGreen(green))return false;
        for(int i=0;i<8;i++)if(state.AnalyzeGreen(neutral))return false;
        for(int i=0;i<16;i++)if(state.AnalyzeGreen(single))return false;
        if(state.AnalyzeGreen(green)||state.AnalyzeGreen(green))return false;
        for(int i=0;i<8;i++)if(state.AnalyzeGreen(neutral))return false;
        for(int i=0;i<4;i++)if(state.AnalyzeGreen(single))return false;
        if(state.AnalyzeGreen(green)||state.AnalyzeGreen(neutral))return false;
        if(state.AnalyzeGreen(green)||!state.AnalyzeGreen(green))return false;
        for(int i=0;i<10;i++)if(state.AnalyzeGreen(neutral))return false;
        for(int i=0;i<60;i++)if(state.AnalyzeGreen(green))return false;
        for(int i=0;i<8;i++)if(state.AnalyzeGreen(neutral))return false;
        if(state.AnalyzeGreen(green)||!state.AnalyzeGreen(green))return false;
        state.Disarm();
        return !state.AnalyzeGreen(green) && !state.AnalyzeGreen(green);
    }

    // Top-down 10 x 25 BGRX. Each row holds five left and five right samples.
    internal bool Analyze(int[] pixels)
    {
        int l=0,r=0,ml=0,mr=0;
        for(int i=0;i<pixels.Length;i++)
        {
            int p=pixels[i], other=Math.Max(p&255,(p>>8)&255);
            int red=((p>>16)&255)-other;
            bool deep=red>=45 && other<45;
            if(i%(2*W)<W){l+=red; if(deep) ++ml;}
            else {r+=red; if(deep) ++mr;}
        }
        l/=W*H; r/=W*H;
        bool strong=l>=60 && r>=60 && ml>=90 && mr>=90;
        bool rising=l-previousLeft>=12 && r-previousRight>=12 && l+r-previousLeft-previousRight>=40;
        previousLeft=l; previousRight=r;
        if(!initialized)
        {
            initialized=true;
            armed=!strong;
            clear=0;
            cooldown=0;
            return false;
        }
        if(cooldown>0) --cooldown;
        if(!strong)
        {
            if(clear<6) ++clear;
            if(clear>=6 && cooldown==0) armed=true;
            return false;
        }
        clear=0;
        bool hit=armed && rising;
        armed=false;
        if(hit) cooldown=16;
        return hit;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int left,top,right,bottom; }
    [StructLayout(LayoutKind.Sequential)]
    struct BitmapInfo
    {
        public uint size;
        public int width,height;
        public ushort planes,bits;
        public uint compression,imageSize;
        public int xPixels,yPixels;
        public uint used,important;
    }
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr handle,uint flags,StringBuilder file,ref int size);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd,out Rect rect);
    [DllImport("user32.dll")] static extern IntPtr GetDCEx(IntPtr hwnd,IntPtr region,uint flags);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr dc,int mode);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapInfo info,uint usage,out IntPtr ptr,IntPtr section,uint offset);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr dst,int x,int y,int w,int h,IntPtr src,int sx,int sy,int sw,int sh,uint mode);
    [DllImport("gdi32.dll")] static extern bool GdiFlush();
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
}

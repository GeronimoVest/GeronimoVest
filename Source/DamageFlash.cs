using System;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;

// Call on one thread at about 20 Hz. The caller must corroborate the visual
// transition with a recent shot. This alone is not proof that damage occurred.
public sealed class DamageFlash
{
    const int W=5, H=25;
    readonly int[] dots = new int[W*2*H];
    readonly StringBuilder path = new StringBuilder(1024);
    IntPtr previousWindow;
    long lastPoll;
    int previousLeft, previousRight, clear, cooldown;
    bool armed, initialized;

    // No desktop DC, PrintWindow, inactive window capture, screenshots or files.
    // Read two narrow strips from the foreground game's own client DC.
    public bool Poll(int gamePid)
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
            if (!ReadEdges(window,gamePid,rect.right,rect.bottom)) return Disarm();
            return Analyze(dots);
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
            return String.Equals(name,"Geronimo-Win64-Shipping.exe",StringComparison.OrdinalIgnoreCase) ||
                   String.Equals(name,"Geronimo.exe",StringComparison.OrdinalIgnoreCase);
        }
        finally { path.Clear(); CloseHandle(handle); }
    }

    static bool Matches(IntPtr window,int gamePid)
    {
        uint pid;
        return window==GetForegroundWindow() && GetWindowThreadProcessId(window,out pid)!=0 && pid==(uint)gamePid;
    }

    bool ReadEdges(IntPtr window,int gamePid,int width,int height)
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

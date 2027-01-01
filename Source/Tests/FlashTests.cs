using System;
using System.IO;
static class Test
{
    static void Check(bool condition) { if(!condition) throw new Exception("edge detector assertion"); }
    static void Main()
    {
        int[] dots=new int[250];
        var state=new DamageFlash();
        Check(!state.Analyze(dots));
        for(int j=0;j<dots.Length;j++) if(j%10<5)dots[j]=0x700000;
        Check(!state.Analyze(dots));
        for(int j=0;j<dots.Length;j++)dots[j]=0;
        Check(!state.Analyze(dots));
        for(int j=0;j<dots.Length;j++)dots[j]=0x700000;
        Check(state.Analyze(dots));
        for(int j=0;j<100;j++)Check(!state.Analyze(dots));
        state=new DamageFlash();
        Check(!state.Analyze(dots));
        Array.Clear(dots,0,dots.Length);
        for(int i=0;i<100;i++)Check(!state.Analyze(dots));
        for(int i=0;i<dots.Length;i++)dots[i]=0x700000;
        Check(state.Analyze(dots));
        Check(!state.Analyze(dots));
        Check(DamageFlash.GreenSelfTest());
        PaleBlur.Test();
        InjuryPulse.Test();
        Console.WriteLine("PASS synthetic initial, unilateral, held, rearmed, NVG and pulse detectors");
    }
}

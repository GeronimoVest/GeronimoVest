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
        int frames=0, count=0;
        double[] expected={14.9,31.15,118.45,185.25};
        using(var reader=new BinaryReader(Console.OpenStandardInput()))
        {
            for(;;) {
                byte[] b=reader.ReadBytes(96*54*3);
                if(b.Length<96*54*3)break;
                int j=0;
                for(int y=15;y<40;y++)for(int x=0;x<10;x++)
                {
                    int i=(y*96+(x<5?1+x:85+x))*3;
                    dots[j++]=b[i]|b[i+1]<<8|b[i+2]<<16;
                }
                if(state.Analyze(dots)) {
                    Console.WriteLine("Onset "+frames/20.0);
                    Check(count<expected.Length && Math.Abs(expected[count++]-frames/20.0)<.1);
                }
                frames++;
            }
        }
        Check(frames>=4240 && count==4);
        Console.WriteLine("PASS "+frames+" frames. One-sided, held, initial flash suppression passed.");
    }
}

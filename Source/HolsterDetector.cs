// Optional estimate for a short fabric sweep with a bright, abrupt ending.
// Use one instance per mono 48 kHz stream. No samples are retained.
public sealed class HolsterDetector
{
    const int Size=17;
    readonly double[] treble=new double[Size];
    readonly double[] energy=new double[Size];
    readonly double[] edge=new double[Size];
    double top,previous;
    int cursor,hold,filled;

    double Sum(double[] values,int age,int count)
    {
        double result=0;
        for(int i=0;i<count;i++)result+=values[(cursor+Size-age-i)%Size];
        return result;
    }

    public bool Push(short[] block)
    {
        if(block==null||block.Length!=480)return false;
        double e=0,h=0,d=0;
        for(int i=0;i<480;i++)
        {
            double x=block[i];
            top+=.47*(x-top);
            e+=x*x;
            h+=(x-top)*(x-top);
            d+=(x-previous)*(x-previous);
            previous=x;
        }
        cursor=(cursor+1)%Size;
        treble[cursor]=h/480;
        energy[cursor]=e/480;
        edge[cursor]=d/480;
        if(filled<Size)filled++;
        if(hold>0){hold--;return false;}
        if(filled<Size)return false;
        // Compare the last 30 ms of friction with its lead-in and quiet tail.
        double peak=Sum(treble,2,3);
        if(peak<10000||peak>250000||Sum(treble,0,2)>.065*peak)return false;
        if(Sum(treble,8,3)<.18*peak)return false;
        double rise=Sum(treble,5,3);
        if(rise<.35*peak||rise>1.65*peak||Sum(treble,11,6)>.14*peak)return false;
        double power=Sum(energy,2,3),slope=Sum(edge,2,3);
        if(peak<.10*power||peak>.36*power||slope<2.8*peak||slope>4.15*peak)return false;
        hold=40;
        return true;
    }
}


using System;

// Bilateral edge colour estimate. No image, health value or raw pose is logged.
public sealed class InjuryPulse {
    bool initialized;
    int last, trough, crest;
    long at=-1, surge=-10000, confirmed=-10000, next, neutral=-1;
    bool rising;
    public bool Active(long t){return t-confirmed<4700 && (neutral<0||t-neutral<650);}
    public int Push(int left,int right,long t){
        if(at<0||t-at>300||t<at){
            initialized=false;surge=confirmed=-10000;next=0;rising=false;neutral=-1;
        }
        at=t;
        int value=Math.Max(-20,Math.Min(80,Math.Min(left,right)));
        last=initialized?(last*3+value+2)/4:value;
        if(!initialized){trough=crest=last;initialized=true;}
        if(last<9){if(neutral<0)neutral=t;}else neutral=-1;
        if(last<trough)trough=last;
        if(rising){
            if(last>crest)crest=last;
            if(crest-last>=7){rising=false;trough=last;}
        }
        if(!rising && last>=18 && last-trough>=9 && t-surge>=2200){
            long interval=t-surge;
            if(interval>=2900 && interval<=5250){
                confirmed=t;
                if(next<=t)next=t;
            }
            surge=t;crest=last;rising=true;
        }
        if(!Active(t)||t<next)return 0;
        int amount=Math.Max(0,Math.Min(24,last-16));
        next=t+860-amount*16;
        return 70+amount*2;
    }
    public static void Test(){
        foreach(int mode in new[]{0,1,2,3}){
            var p=new InjuryPulse();int count=0;
            for(int i=0;i<360;i++){
                int level=mode==0?45:mode==1?0:mode==2&&i>=80?0:15+(int)(14*(1-Math.Cos(i*Math.PI/40)));
                if(p.Push(level,level,i*50)>0)count++;
            }
            if(mode==3?count<10:count!=0)throw new Exception("Injury cycle");
            if(p.Push(0,0,30000)!=0||p.Active(30000))throw new Exception("Injury reset");
        }
    }
}

// Each side must brighten and lose fine contrast together. Reject steady
// light, single-sided motion, saturated flashes, red damage and long fades.
public sealed class PaleBlur {
    double left,right,texture;
    long last=-1,fired=-10000;
    int warm;bool pending;double baseL,baseR,baseDetail;
    public bool Push(int[] dots,long t){
        if(dots==null||dots.Length!=250)return false;
        double l=0,r=0,detail=0,chroma=0,red=0;
        for(int i=0;i<250;i++){
            int p=dots[i],a=p>>16&255,b=p>>8&255,c=p&255;
            int v=(a+2*b+c)/4;
            if(i%10<5)l+=v;else r+=v;
            chroma+=Math.Max(a,Math.Max(b,c))-Math.Min(a,Math.Min(b,c));
            red+=a-Math.Max(b,c);
            if(i>=10){int q=dots[i-10];detail+=Math.Abs(v-((q>>16&255)+2*(q>>8&255)+(q&255))/4);}
        }
        l/=125;r/=125;detail/=240;chroma/=250;red/=250;
        if(last<0||t-last>300||t<last){left=l;right=r;texture=detail;warm=0;pending=false;}
        last=t;
        bool hit=pending&&red<12&&chroma<=30&&l>=baseL+7&&r>=baseR+7&&l+r<465&&detail<baseDetail*.88&&detail>.3;
        pending=false;
        bool candidate=!hit&&warm>=5 && t-fired>=2500 && red<12 && chroma<=30 &&
          l>left+10 && r>right+10 && l+r>left+right+34 &&
          l+r>125 && l+r<465 && texture>6 && detail<texture*.74 && detail>0.3;
        if(candidate){pending=true;baseL=left;baseR=right;baseDetail=texture;}
        warm=Math.Min(8,warm+1);
        left+=(l-left)*.28;right+=(r-right)*.28;texture+=(detail-texture)*.28;
        if(hit)fired=t;
        return hit;
    }
    public static void Test(){
        var x=new PaleBlur();var a=new int[250];
        for(int k=0;k<11;k++){
            for(int i=0;i<250;i++){
                int u=k<7?40+(i/10%2)*50:108+(i/10%2)*9;
                a[i]=u*65793;
            }
            if(x.Push(a,k*125)!=(k==8))throw new Exception("Pale blur cadence");
        }
        foreach(int mode in new[]{0,1,2}){
            x=new PaleBlur();
            for(int k=0;k<9;k++){
                for(int i=0;i<250;i++){
                    int u=40+(i/10%2)*50;
                    a[i]=k<7?u*65793:mode==0?0xffffff:mode==1?0xea5353:i%10<5?u*65793:0xb0b0b0;
                }
                if(x.Push(a,k*125))throw new Exception("Pale blur rejection");
            }
        }
    }
}

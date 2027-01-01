using System;

// Experimental sound cues. Push accepts 10 ms of mono PCM at 48 kHz.
// A transient must be followed by the expected frequency changes.
// Thresholds mostly compare ratios of energy to reduce volume dependence.
public sealed class Cues
{
    public int BlastThreshold=100;
    public bool StockAssist=false;
    int clackAge, clackHold;
    double clackHigh, hardClack;
    int Cutoff {get{return Math.Max(50,Math.Min(150,BlastThreshold));}}
    double low, mid, top, previous, background, priorHigh, olderHigh, priorEnergy;
    int shotHold, blastHold, stockHold, kickHold;
    int rumble, crack, click, thud;
    double rumbleHigh, rumbleBass, rumbleEnergy, initial, crackEnergy, clickHigh, clickMin, thudEnergy;
    int thudBody, opticHold, bassRun, bassAge; double opticPeak;
    int filteredCrack;
    double filteredEnergy, ridgeEnergy;
    int denseFrames;
    public bool DynamicBlast=true;
    public int BlastRetrigger=100, BlastPower=100;
    int accentAge, accentCount, shotMute, tailWindow;
    double accentEnergy,accentBass,accentBody,minEdge,accentFloor;
    string Explosion(double total)
    {
        bassAge=bassRun=filteredCrack=crack=click=thud=thudBody=rumble=0;
        bool repeat=DynamicBlast && tailWindow>0;accentAge=0;
        blastHold=DynamicBlast?Math.Max(6,Math.Min(18,12*BlastRetrigger/100)):96;
        tailWindow=55;shotMute=DynamicBlast?5:26;
        stockHold=kickHold=DynamicBlast?10:34;
        BlastPower=DynamicBlast?(int)Math.Min(120,65+25*Math.Sqrt(total/Cutoff)):100;
        // Cue level only. The mix cannot identify actual distance or damage.
        if(repeat)return "bang";
        // Expand the top of the full-blast curve only. Audio power is not range.
        if(DynamicBlast && BlastPower>105)BlastPower=Math.Min(150,105+3*(BlastPower-105));
        return total>=Cutoff ? "blast" : "near";
    }
    public string Push(short[] samples)
    {
        if(samples==null || samples.Length!=480) throw new ArgumentException("Expected 480 samples.");
        double lastClack=hardClack;
        hardClack=0;
        double energy=0, bass=0, body=0, bright=0, high=0, edge=0, peak=0;
        foreach(short sample in samples)
        {
            double x=sample/32768.0;
            low+=.014*(x-low);
            mid+=.12*(x-mid);
            top+=.45*(x-top);
            double b=mid-low, c=top-mid, d=x-top, e=x-previous;
            previous=x;
            energy+=x*x;
            bass+=low*low;
            body+=b*b;
            bright+=c*c;
            high+=d*d;
            edge+=e*e;
            peak=Math.Max(peak,x*x);
        }
        if(shotHold>0) --shotHold;
        if(blastHold>0) --blastHold; if(shotMute>0)--shotMute; if(tailWindow>0)--tailWindow;
        if(stockHold>0) --stockHold;
        if(clackHold>0) --clackHold;
        if(kickHold>0) --kickHold;
        double last=priorEnergy;
        background+=.12*(last-background);
        double noise=Math.Min(priorHigh,olderHigh);
        bool attack=high>3*noise;
        olderHigh=priorHigh;
        priorHigh=high;
        priorEnergy=energy;

        // A sharp rise in the lower mids and a sustained noisy bass wave can
        // re-arm over a previous tail. Reject the bright, sharper muzzle crack.
        if(DynamicBlast && blastHold==0 && shotHold==0){
            if((accentAge==0||energy>accentEnergy*2) && energy>.10*Cutoff && energy>(tailWindow>0?1.55:10)*background &&
               body>.22*energy && high<.085*energy && bright>.018*energy && edge<2.24*high){
                accentFloor=background;minEdge=9;accentAge=4;accentCount=0;accentEnergy=accentBass=accentBody=0;
            }
            if(accentAge>0){
                --accentAge;
                if(energy>.05*Cutoff && high<.085*energy && edge<2.30*high){
                    minEdge=Math.Min(minEdge,edge/high);++accentCount;accentEnergy+=energy;accentBass+=bass;accentBody+=body;
                    if(accentCount>=3 && accentEnergy>1.63*Cutoff && accentEnergy>5.5*accentFloor && (minEdge<1.18 || (tailWindow==0 && accentEnergy>2.50*Cutoff)) && accentBass>.19*accentEnergy &&
                       accentBody>.28*accentEnergy && bass>.20*energy && high<.020*energy)
                        return Explosion(accentEnergy);
                }else accentAge=0;
            }
        }else accentAge=0;

        // Confirm a short, bright mechanical click by its decay.
        if(opticHold>0)--opticHold;
        if(opticPeak>0){
            double candidate=opticPeak;opticPeak=0;
            if(energy<candidate*.20 && shotHold==0 && kickHold==0){
                opticHold=15;click=0;return "optic";
            }
        }
        if(opticHold==0 && stockHold==0 && shotHold==0 && energy>.002 && energy<10 &&
            energy>background*4 && body<.09*energy && high>.19*energy && high<.48*energy &&
            bright>.11*energy && bright<.36*energy && peak*480>energy*6 && edge>1.55*high)
            opticPeak=energy;

        // A nearby blast can start with a sharp transient that resembles a kick.
        // Count the sustained low-frequency ridge even if its first frame clips.
        if(blastHold==0 && shotHold==0 && kickHold==0 && energy>.65 && energy>background*10 &&
            body>.19*energy && bass>.023*energy && high<.040*energy && bright>.009*energy &&
            bassAge==0){bassAge=11;bassRun=denseFrames=0;ridgeEnergy=0;}
        if(bassAge==0)bassRun=0;
        if(bassAge>0){
            --bassAge;
            if(energy>.4 && bass>.14*energy && high<.055*energy && body>.085*energy &&
                high>.0008*energy && edge<2.48*high){
                bassRun++;ridgeEnergy+=energy;
                if(body>.25*energy && high<.016*energy)denseFrames++;
            }
            if(bassRun>=6 && denseFrames>=3 && ridgeEnergy>.09*Cutoff && energy>.04*ridgeEnergy &&
                bass>.14*energy && high>.006*energy && edge>1.48*high && edge<2.48*high &&
                blastHold==0 && kickHold==0 && shotHold==0)
                return Explosion(ridgeEnergy);
        }
        // Sustained bass and lower mids with a noisy attack, unlike a pure tone.
        if(rumble==0 && shotHold==0 && kickHold==0 && blastHold==0 && energy>.15 && energy>10*background &&
            bass>.08*energy && body>.17*energy && bright>.009*energy && high<.025*energy)
        {
            rumble=1;
            initial=energy; rumbleHigh=high; rumbleBass=bass; rumbleEnergy=energy;
        }
        else if(rumble>0)
        {
            rumbleHigh+=high; rumbleBass+=bass; rumbleEnergy+=energy;
            if(energy<initial*.15 || bass<.12*energy || high>.065*energy || body<.08*energy)
                rumble=0;
            else if(++rumble==6)
            {
                rumble=0;
                if(rumbleHigh>=.005*rumbleEnergy && rumbleBass>=.275*rumbleEnergy && high>=.008*energy &&
                    edge>1.48*high && edge<2.48*high && rumbleEnergy>=.08*Cutoff)
                    return Explosion(rumbleEnergy);
            }
        }

        // A compressed or partially occluded shot has a duller edge than
        // the original muzzle crack. Require a sharp change in treble and
        // broadband energy followed by a bass bloom within two frames.
        if(filteredCrack>0){
            --filteredCrack;
            if(shotHold==0 && !(thud>0 && body>.34*energy && high<.035*energy) && energy>.35*filteredEnergy && bass>.185*energy &&
                body>.12*energy && high>.013*energy && high<.062*energy && edge>1.45*high){
                filteredCrack=crack=click=thud=thudBody=rumble=0;
                shotHold=8; stockHold=kickHold=13;
                return "shot";
            }
        }
        if(shotHold==0 && shotMute==0 && energy>.45 && energy>1.55*background &&
            high>4*noise && high>.035*energy && high<.14*energy && bright>.085*energy &&
            body>.13*energy && body<.52*energy && bass<.43*energy &&
            edge>1.36*high && edge<2.12*high){
            filteredCrack=2;filteredEnergy=energy;
        }

        // Muzzle crack followed by bass bloom within 40 ms. This rejects many
        // loud key clicks, voices and impacts with little low-frequency energy.
        if(crack>0)
        {
            --crack;
            if(thudBody==0 && !(thud>0 && body>.35*energy && high<.034*energy && (edge<2.35*high || bass<.36*energy || energy<.60*crackEnergy)) &&
                bass>.23*energy && energy>.38*crackEnergy && high<.052*energy && high>.006*energy && edge>2.04*high && body<.45*energy)
            {
                shotHold=7;
                stockHold=kickHold=13;
                crack=click=thud=rumble=0;
                return "shot";
            }
        }
        if(shotHold==0 && shotMute==0 && energy>.12 && body>.14*energy &&
            body<.51*energy && bright>.082*energy && high>.049*energy &&
            high<.21*energy && edge>1.96*high && bass<.18*energy &&
            ((attack && energy>background*1.30) || (stockHold>0 && energy>background*.9)))
        {
            crack=4;
            crackEnergy=energy;
        }

        // A door strike begins with a click, swells in the low mids and decays into bass.
        if(thud>0)
        {
            ++thud;
            if(thud<=7 && body>.26*energy && high<.048*energy && energy>.75*thudEnergy && edge<2.06*high)
                ++thudBody;
            // Two dense low-mid frames immediately after the strike allow
            // early feedback without waiting for the long bass tail.
            bool solid=thud<=5 && body>.37*energy && bass>.125*energy &&
                high<.019*energy && edge>.92*high && edge<1.76*high && energy>3*thudEnergy;
            bool tail=thud>=5 && bass>.39*energy && high<.006*energy &&
                energy>2.15*thudEnergy && energy<70*thudEnergy;
            if(bassRun<4 && energy<140*thudEnergy && thudBody>=2 && energy>.024 && (solid || tail))
            {
                kickHold=24;
                stockHold=25;
                rumble=click=crack=thud=thudBody=0;
                return "kick";
            }
            if(thud>=10) thud=thudBody=0;
        }
        if((thud==0 || (thud==2 && energy>3*thudEnergy)) && kickHold==0 && energy>.004 && (energy>background*4 || (energy>background*.72 && high>32*noise)) &&
            body>.11*energy && (body>.20*energy || bass>.02*energy) && bass<.38*energy && high>.047*energy && high<.26*energy && edge>1.9*high && attack)
        {
            thud=1; thudBody=0; thudEnergy=energy;
        }

        // Optional shoulder clack. Shots and impacts take precedence.
        if(!StockAssist || clackHold>0 || stockHold>0 || shotHold>0 || kickHold>0 || shotMute>0 || opticHold>0)
            clackAge=0;
        else {
            // A hard contact may have two consecutive bright blocks without
            // the gap of a soft tap. Require a strong first block, then a
            // decaying second block with the same narrow spectral profile.
            bool metallic=energy>.20 && energy<4 && high>.19*energy && high<.30*energy &&
                bright>.23*energy && bright<.30*energy && body>.055*energy && body<.145*energy &&
                bass<.14*energy && edge>1.58*high && edge<2.16*high;
            if(metallic && lastClack>0 && high>.14*lastClack && high<.99*lastClack){
                clackAge=click=0;
                clackHold=14;
                return "stock";
            }
            if(metallic && energy>1.0 && body<.12*energy && high>.215*energy &&
               edge>1.75*high && attack && peak*480>energy*7 && peak*480<energy*24)
                hardClack=high;
            if(clackAge>0){
                ++clackAge;
                if(clackAge>=3 && high>.08*clackHigh && high<.72*clackHigh &&
                   bright>.20*energy && high>.085*energy && high<.30*energy &&
                   body>.045*energy && body<.30*energy && bass<.30*energy &&
                   edge>1.20*high && edge<2.2*high){
                    hardClack=0;
                    clackAge=click=0;
                    clackHold=14;
                    return "stock";
                }
                if(clackAge>=4)clackAge=0;
            }
            bool sharp=high>.23*energy && high<.30*energy && body>.055*energy &&
                       body<.105*energy && bright>.23*energy && bright<.28*energy;
            bool muted=high>.10*energy && high<.215*energy && body>.105*energy &&
                       body<.22*energy && bright>.23*energy && bright<.36*energy;
            if((sharp||muted) && energy>.06 && energy<4 && energy>8*background && attack &&
               bass<.16*energy && edge>1.24*high && edge<2.10*high &&
               peak*480>energy*9 && peak*480<energy*28 &&
               (clackAge==0 || high>clackHigh)){
                clackAge=1;
                clackHigh=high;
            }
        }
        // Mechanical stock tap: brief midrange click, sharp decay and a
        // quieter return click or fading tail 40-60 ms later.
        if(click>0)
        {
            ++click;
            if(click<=4) clickMin=Math.Min(clickMin,high);
            if((click>=5 && clickMin<.10*clickHigh && high>.10*clickHigh &&
                high<.60*clickHigh && high>3*clickMin && bright>.075*energy) ||
                (click==6 && clickMin>.06*clickHigh && high<.04*clickHigh))
            {
                stockHold=14;
                click=0;
                return "stock";
            }
            if(click>=7) click=0;
        }
        if(stockHold==0 && clackHold==0 && energy>.0018 && energy<2 && energy>1.1*last &&
            body>.10*energy && body<.34*energy && bright>.14*energy && bright<.36*energy &&
            high>.08*energy && high<.245*energy && peak*480>energy*7 &&
            edge>1.30*high && edge<1.9*high && attack && (click==0 || high>clickHigh))
        {
            click=1;
            clickHigh=clickMin=high;
        }
        return null;
    }
}

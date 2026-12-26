using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
// Compile with the .NET Framework C# compiler: csc /out:CueRegression.exe ..\Cues.cs CueRegression.cs
// Times are approximate audio landmarks, not authoritative game events.
class ReplayChecks {
  static byte[] pcm;
  static List<double> Events(double start, double end,string label,int shift,double gain, string alternate=null) {
    var list=new List<double>();
    var c=new Cues();var block=new short[480];
    for(int i=(int)(start*48000)+shift;i+480<(int)(end*48000);i+=480){
      Buffer.BlockCopy(pcm,i*2,block,0,960);
      if(gain!=1)for(int j=0;j<480;j++)block[j]=(short)(gain*block[j]);
      var cue=c.Push(block);if(cue==label||(alternate!=null&&cue==alternate)) list.Add((i+480)/48000d);
    }
    return list;
  }
  static void Main(string[] args){
    // Controls use generated samples only. No microphone or game access.
    foreach (int frequency in new[]{0,55,440,8000}) {
      var probe=new Cues();var frame=new short[480];
      for(int i=0;i<300;i++){
        for(int j=0;j<480;j++)frame[j]=(short)(16000*Math.Sin((480*i+j)*frequency*2*Math.PI/48000));
        if(probe.Push(frame)!=null)throw new Exception("False positive on steady tone or silence");
      }
    }
    bool rejected=false;
    try{new Cues().Push(new short[479]);}catch(ArgumentException){rejected=true;}
    if(!rejected)throw new Exception("Wrong frame size accepted");
    Console.WriteLine("PASS: silence, steady tones and input validation");
    if(args.Length==0)return;
    // Optional: pass the original recording decoded by ffmpeg as mono 48 kHz s16le.
    // The fixture is private and is not part of the release.
    pcm=File.ReadAllBytes(args[0]);
    if(pcm.Length<899*96000)throw new Exception("Expected at least 899 seconds");
    var kicks=new[]{231.79,232.95,233.66,282.15,282.69,283.22,291.37,291.99,292.58,709.37,710.01,710.76};
    var shots=new[]{894.71,895.12,895.33,895.55,895.69,896.40,896.97,897.32,897.55,897.72,897.94};
    var blasts=new[]{241.43,266.03,306.73,323.14,553.45};
    foreach(double gain in new[]{1,.5,.25,.125}) {
      int nk=0,ns=0,nb=0,extra=0,near=0;
      for(int shift=0;shift<480;shift+=48){
        foreach(var mark in kicks)if(Events(mark-.6,mark+.15,"kick",shift,gain).Any(t=>t>mark-.03&&t<mark+.11))nk++;
        var events=Events(893,898.2,"shot",shift,gain);
        int found=shots.Count(mark=>events.Any(t=>t>=mark-.015&&t<mark+.09));
        ns+=found; extra+=events.Count-found;
        foreach(var mark in blasts) {
          if(Events(mark-.6,mark+.17,"blast",shift,gain).Any(t=>t>mark-.03&&t<mark+.14))nb++;
          if(Events(mark-.6,mark+.17,"near",shift,gain).Any(t=>t>mark-.03&&t<mark+.14))near++;
        }
      }
      if(gain==1 && (nk<116 || ns<95 || nb+near<40 || extra>5))throw new Exception("Recording regression");
      if(gain==.25 && near<30)throw new Exception("Reduced level regression");
      Console.WriteLine("gain={0} kick={1}/120 shot={2}/110 extra={3} blast={4}/50 near={5}/50",gain,nk,ns,extra,nb,near);
    }
  }
}



using System;
using System.IO;
static class Test {
    static void Main(string[] args) {
        using (var f=new BinaryReader(Console.OpenStandardInput())) {
            int skip=args.Length==0?0:int.Parse(args[0]);
            f.ReadBytes(skip*2);
            var c=new Cues();
            var block=new short[480];
            for(int t=1;;++t) {
                byte[] bytes=f.ReadBytes(960);
                if(bytes.Length<960)break;
                Buffer.BlockCopy(bytes,0,block,0,960);
                if(args.Length>1)for(int i=0;i<480;i++)block[i]=(short)(block[i]*double.Parse(args[1]));
                var cue=c.Push(block);
                if(cue!=null)Console.WriteLine("{0:0.000} {1}",t*.01+skip/48000.0,cue);
            }
        }
    }
}

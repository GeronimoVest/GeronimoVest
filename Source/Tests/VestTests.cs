using System;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Threading;

class VestTests {
    static void Check(bool ok, string s) { if(!ok) throw new Exception(s); }
    static void Status(NetworkStream stream, int op, string msg){
        var b=Encoding.UTF8.GetBytes(msg);
        stream.WriteByte((byte)op);
        if (b.Length>125){ stream.WriteByte(126); stream.WriteByte((byte)(b.Length>>8)); }
        stream.WriteByte((byte)b.Length);
        stream.Write(b,0,b.Length);
    }
    static string Read(BinaryReader br,int op){
        Check(br.ReadByte()==op, "opcode");
        int n=br.ReadByte();
        Check((n&128)!=0,"mask");
        n&=127;
        if(n==126)n=br.ReadByte()*256+br.ReadByte();
        var mask=br.ReadBytes(4);
        var body=br.ReadBytes(n);
        for(int i=0;i<n;i++) body[i]^=mask[i%4];
        return Encoding.UTF8.GetString(body);
    }
    static void Expect(Vest v,string s){
        Check(SpinWait.SpinUntil(()=>v.Device==s,1500),"status "+s+" was "+v.Device);
    }
    static void Main(){
        var listener=new TcpListener(IPAddress.Loopback,0);
        listener.Start();
        try{
            int port=((IPEndPoint)listener.LocalEndpoint).Port;
            var task=Task.Run(()=>new Vest(port));
            using(var client=listener.AcceptTcpClient()){
                client.ReceiveTimeout=3000;
                var stream=client.GetStream();
                string key=null,line;
                var sr=new StreamReader(stream);
                Check(sr.ReadLine().StartsWith("GET /v2/feedbacks?app_id="),"url");
                while((line=sr.ReadLine())!=""){
                    if(line.StartsWith("Sec-WebSocket-Key:",StringComparison.OrdinalIgnoreCase)) key=line.Split(':')[1].Trim();
                }
                string accept=Convert.ToBase64String(SHA1.Create().ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                var bytes=Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: "+accept+"\r\n\r\n");
                stream.Write(bytes,0,bytes.Length);
                using(var vest=task.GetAwaiter().GetResult()){
                    Expect(vest,"connected");
                    Status(stream,129,@"{""ConnectedPositions"":[""NotVest"",""Head""]}");
                    Expect(vest,"no vest");
                    Status(stream,1,@"{""extra"":"""+new string('z',10000)+@""",""ConnectedPos");
                    Status(stream,128,@"itions"":[""Head"", ""Vest""]}");
                    Expect(vest,"vest found");
                    Check(vest.HasHead&&vest.FaceTap(85),"head device");
                    string head=Read(new BinaryReader(stream),129);
                    Check(head.Contains("Head")&&head.Contains("intensity\":10")&&!head.Contains("Vest"),"bounded head tap");
                    Status(stream,129,@"{""ConnectedPositions"":[]}");
                    Expect(vest,"no vest");
                    Status(stream,129,@"{""ConnectedPositions"":[""VestFront"",""VestBack""]}");
                    Expect(vest,"vest found");
                    Console.WriteLine("PASS status, no device, 10k fragmented device report, reconnect");
                    Check(!vest.HasHead&&!vest.FaceTap(25),"missing head");var br=new BinaryReader(stream);
                    var motors=new int[40];
                    motors[0]=20;motors[20]=16;motors[39]=130;
                    var senders=new Task[16];
                    for(int j=0;j<16;j++)
                        senders[j]=Task.Factory.StartNew(()=>vest.Pulse(motors,85), TaskCreationOptions.LongRunning);
                    for(int i=0;i<16;i++) {
                        string json=Read(br,129);
                        Check(json==Vest.Frame(motors,85) && json.Contains(@"""index"":19,""intensity"":100"),"frame");
                    }
                    Task.WaitAll(senders);
                    Console.WriteLine("PASS 16 concurrent sends and clamping");
                    Parallel.Invoke(()=>vest.Dispose(),()=>vest.Dispose());
                    Check(!vest.Connected && vest.Device=="no vest","stale status");
                    Read(br,136);
                    try{ vest.Pulse(motors,85); throw new Exception("sent after close"); }catch(IOException){}
                    Console.WriteLine("PASS idempotent close, handshake, stale status and send rejection");
                }
            }
        }finally{listener.Stop();}
    }
}

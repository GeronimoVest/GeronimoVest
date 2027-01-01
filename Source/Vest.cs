using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

// bHaptics Player legacy local feedback socket. Only bounded one-shot frames.
public sealed class Vest : IDisposable
{
    readonly ClientWebSocket socket = new ClientWebSocket();
    readonly object gate = new object();
    readonly Task reader;
    public Vest() : this(15881) {}
    internal Vest(int port)
    {
        try
        {
            socket.Options.Proxy = null;
            using (var timeout = new CancellationTokenSource(2300))
                socket.ConnectAsync(new Uri("ws://127.0.0.1:" + port + "/v2/feedbacks?app_id=local.tavr.vest&app_name=TAVR%20Vest"), timeout.Token).GetAwaiter().GetResult();
            reader = Drain();
        }
        catch (Exception ex)
        {
            socket.Dispose();
            throw new IOException("Start bHaptics Player and check its local feedback server (port 15881).", ex);
        }
    }
    volatile string device = "connected"; // Connected socket, no device report yet.
    volatile bool disposed,head;
    public bool HasHead { get { return Connected && head; } }
    static readonly Regex headEntry=new Regex(@"(?:^|,)\s*""Head""\s*(?:,|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    public string Device { get { return Connected ? device : "no vest"; } }
    public bool Connected { get { return !disposed && !reader.IsCompleted && socket.State == WebSocketState.Open; } }

    // Only concrete entries in ConnectedPositions count. Status can include
    // motors from inactive devices, and a socket can be open without a vest.
    static readonly Regex positions = new Regex(
        @"""ConnectedPositions""\s*:\s*\[([^\]]*)\]", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    static readonly Regex vestEntry = new Regex(
        @"(?:^|,)\s*""Vest(?:Front|Back)?""\s*(?:,|$)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    async Task Drain()
    {
        // ReceiveAsync returns chunks, not necessarily whole messages.
        // Accumulate a bounded message and decode UTF-8 only at its end.
        const int limit = 128 * 1024;
        var buffer = new ArraySegment<byte>(new byte[8192]);
        using (var data = new MemoryStream())
        try
        {
            while (!disposed && socket.State == WebSocketState.Open)
            {
                var msg = await socket.ReceiveAsync(buffer, CancellationToken.None).ConfigureAwait(false);
                if (msg.MessageType == WebSocketMessageType.Close) return;
                if (msg.MessageType != WebSocketMessageType.Text) continue;
                if (data.Length + msg.Count > limit) return;
                data.Write(buffer.Array, 0, msg.Count);
                if (!msg.EndOfMessage) continue;
                var status = positions.Match(Encoding.UTF8.GetString(data.GetBuffer(), 0, (int)data.Length));
                data.SetLength(0);
                if (status.Success){
                    head=headEntry.IsMatch(status.Groups[1].Value);
                    device = vestEntry.IsMatch(status.Groups[1].Value) ? "vest found" : "no vest";
                }
            }
        }
        catch (WebSocketException) {}
        catch (InvalidOperationException) {}
        catch (OperationCanceledException) {}
        catch (IOException) {}
    }
    internal static string Frame(int[] values, int durationMs,int backMs=0)
    {
        if (values == null || values.Length != 40) throw new ArgumentException("Supply 40 motor values.");
        if (backMs<0 || backMs>1000)throw new ArgumentOutOfRangeException("backMs");
        if (durationMs < 1 || durationMs > 1000) throw new ArgumentOutOfRangeException("durationMs");
        var json = new StringBuilder(@"{""Submit"":[");
        for (int side = 0; side < 2; side++)
        {
            var panel = side == 0 ? "VestFront" : "VestBack";
            if (side != 0) json.Append(',');
            json.Append(@"{""Type"":""frame"",""Key"":""TAV_").Append(panel).Append(@""",""Frame"":{""Position"":""").Append(panel)
                .Append(@""",""DurationMillis"":").Append(side==1 && backMs>0?backMs:durationMs).Append(@",""PathPoints"":[],""DotPoints"":[");
            for (int i = 0; i < 20; i++)
            {
                if (i != 0) json.Append(',');
                int strength = Math.Max(0, Math.Min(100, values[side * 20 + i]));
                json.Append(@"{""index"":").Append(i).Append(@",""intensity"":").Append(strength).Append('}');
            }
            json.Append("]}}");
        }
        return json.Append("]}").ToString();
    }
    public void Pulse(int[] values, int durationMs,int backMs=0)
    {
        Send(Frame(values,durationMs,backMs));
    }
    public bool FaceTap(int strength){
        if(!HasHead||Device!="vest found")return false;
        int level=Math.Min(10,Math.Max(1,strength/4));
        var s=new StringBuilder(@"{""Submit"":[{""Type"":""frame"",""Key"":""TAV_NVG"",""Frame"":{""Position"":""Head"",""DurationMillis"":45,""PathPoints"":[],""DotPoints"":[");
        for(int i=0;i<6;i++){
            if(i>0)s.Append(',');
            s.Append(@"{""index"":").Append(i).Append(@",""intensity"":").Append(level).Append('}');
        }
        Send(s.Append("]}}]}").ToString());
        return true;
    }
    void Send(string json){
        var bytes = new ArraySegment<byte>(Encoding.UTF8.GetBytes(json));
        lock (gate)
        {
            if (!Connected) throw new IOException("Lost bHaptics Player connection.");
            using (var timeout = new CancellationTokenSource(450))
                socket.SendAsync(bytes, WebSocketMessageType.Text, true, timeout.Token).GetAwaiter().GetResult();
        }
    }
    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            try
            {
                // Send the closing handshake without waiting indefinitely for Player.
                if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                    using (var timeout = new CancellationTokenSource(200))
                        socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", timeout.Token).GetAwaiter().GetResult();
            }
            catch (WebSocketException) {}
            catch (InvalidOperationException) {}
            catch (OperationCanceledException) {}
            catch (IOException) {}
            finally { socket.Dispose(); }
        }
    }
}

using System;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Newtonsoft.Json;

namespace GhostLab
{
    // The observation query is the only outbound message this transport can construct.
    public sealed class LiveObserverClient : IDisposable
    {
        public sealed class Reply { public LiveJointFrame Frame; public long Poll; public double ReceivedAt, RoundTrip; }
        public readonly string Id = Guid.NewGuid().ToString("N");
        readonly IPEndPoint remote;
        readonly int periodMs;
        volatile bool stopped;
        Reply pending;
        public static double Now => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;

        public LiveObserverClient(string host, int port, int hz)
        {
            if (hz < 1 || hz > 20) throw new ArgumentOutOfRangeException(nameof(hz));
            remote = new IPEndPoint(IPAddress.Parse(host),port);
            periodMs = 1000 / hz;
            new Thread(Run) { IsBackground=true, Name="GhostLab read-only monitor" }.Start();
        }
        public Reply TakeLatest() => Interlocked.Exchange(ref pending,null);
        public void Dispose() { stopped = true; Interlocked.Exchange(ref pending,null); }
        void Run()
        {
            long poll = 0;
            while (!stopped)
            {
                try
                {
                    using var socket = new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
                    socket.ReceiveTimeout = 200;
                    socket.SendTimeout = 200;
                    socket.Connect(remote);
                    var buffer = new byte[2048];
                    while (!stopped)
                    {
                        double start = Now;
                        poll++;
                        byte[] query = Encoding.ASCII.GetBytes("OBS1 "+Id+" "+poll.ToString(CultureInfo.InvariantCulture));
                        socket.Send(query);
                        double deadline=start+.2;
                        while(!stopped)
                        {
                            int remainingUs=(int)Math.Ceiling((deadline-Now)*1000000);
                            if(remainingUs<=0 || !socket.Poll(remainingUs,SelectMode.SelectRead))break;
                            try
                            {
                                int size=socket.Receive(buffer);
                                double end=Now;
                                if(end>deadline)break;
                                if(size<=0 || size>=buffer.Length)continue;
                                var frame = JsonConvert.DeserializeObject<LiveJointFrame>(Encoding.ASCII.GetString(buffer,0,size));
                                if(frame==null || frame.observerId!=Id || frame.poll!=poll)continue;
                                if(!stopped)Interlocked.Exchange(ref pending,new Reply{Frame=frame,Poll=poll,ReceivedAt=end,RoundTrip=end-start});
                                break;
                            }
                            catch(SocketException error) when(error.SocketErrorCode==SocketError.TimedOut ||
                                error.SocketErrorCode==SocketError.WouldBlock){break;}
                            catch(JsonException){ }
                        }
                        int wait = periodMs - (int)((Now-start)*1000);
                        if (!stopped && wait > 0) Thread.Sleep(wait);
                    }
                }
                catch (SocketException) { if (!stopped) Thread.Sleep(300); }
            }
        }
    }
}

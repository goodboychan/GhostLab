using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace GhostLab
{
    // Pull one bounded JPEG at a time. A slow headset never queues up older camera frames.
    sealed class WristCameraClient : IDisposable
    {
        internal const int Frame = 0, Starting = 1, Busy = 2, Unavailable = 3, Unchanged = 4;
        internal sealed class Reply
        {
            public int State;
            public uint Sequence;
            public byte[] Jpeg;
            public double FreshUntil;
        }
        static readonly byte[] Request = Encoding.ASCII.GetBytes("WRIST1\n");
        readonly IPEndPoint endpoint;
        readonly object sync = new object();
        TcpClient active;
        volatile bool stopped;
        Reply pending;
        public static double Now => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;

        public WristCameraClient(IPAddress host, int port)
        {
            endpoint = new IPEndPoint(host,port);
            new Thread(Run) { IsBackground=true, Name="GhostLab wrist camera" }.Start();
        }

        public Reply TakeLatest() => Interlocked.Exchange(ref pending,null);

        public void Dispose()
        {
            lock (sync) { stopped = true; active?.Close(); }
            Interlocked.Exchange(ref pending,null);
        }

        void Run()
        {
            while (!stopped)
            {
                using var client = new TcpClient(AddressFamily.InterNetwork);
                lock (sync) { if (stopped) return; active = client; }
                try
                {
                    client.NoDelay = true;
                    client.ReceiveTimeout = 1500; client.SendTimeout = 750;
                    var connect = client.ConnectAsync(endpoint.Address,endpoint.Port);
                    if (!connect.Wait(1500)) throw new IOException("Camera connection timed out");
                    using NetworkStream stream = client.GetStream();
                    var header = new byte[20];
                    while (!stopped)
                    {
                        double sent = Now;
                        stream.Write(Request,0,Request.Length);
                        ReadAll(stream,header);
                        if (header[0]!='G' || header[1]!='L' || header[2]!='W' || header[3]!='1')
                            throw new InvalidDataException("Bad wrist frame header");
                        uint state = UInt32(header,4), seq = UInt32(header,8), ageMs = UInt32(header,12), length = UInt32(header,16);
                        if (state>Unchanged || length>192*1024 || (state==Frame) != (length>0) || (state==Frame && seq==0))
                            throw new InvalidDataException("Bad wrist frame metadata");
                        var reply = new Reply { State=(int)state, Sequence=seq };
                        if (state == Frame)
                        {
                            reply.Jpeg = new byte[(int)length];
                            ReadAll(stream,reply.Jpeg);
                            if (!IsWristJpeg(reply.Jpeg)) throw new InvalidDataException("Invalid wrist JPEG");
                            reply.FreshUntil = sent + .75 - ageMs/1000.0;
                        }
                        if (!stopped && state != Unchanged) Interlocked.Exchange(ref pending,reply);
                        int wait = 100 - (int)((Now-sent)*1000);
                        if (!stopped && wait>0) Thread.Sleep(wait);
                    }
                }
                catch (Exception e) when (stopped || e is IOException || e is SocketException || e is InvalidOperationException || e is AggregateException || e is InvalidDataException)
                {
                    if (!stopped) Interlocked.Exchange(ref pending,new Reply { State=Unavailable });
                }
                finally { lock (sync) { active = null; } }
                if (!stopped) Thread.Sleep(600);
            }
        }

        static uint UInt32(byte[] data,int offset) => ((uint)data[offset]<<24) | ((uint)data[offset+1]<<16) |
            ((uint)data[offset+2]<<8) | data[offset+3];

        static void ReadAll(NetworkStream stream,byte[] buffer)
        {
            int offset = 0;
            while (offset < buffer.Length)
            {
                int n = stream.Read(buffer,offset,buffer.Length-offset);
                if (n==0) throw new EndOfStreamException();
                offset += n;
            }
        }

        static bool IsWristJpeg(byte[] bytes)
        {
            if (bytes.Length<11 || bytes[0]!=0xff || bytes[1]!=0xd8) return false;
            for (int i=2; i+4<=bytes.Length && bytes[i]==0xff;)
            {
                int marker=bytes[i+1], size=(bytes[i+2]<<8)|bytes[i+3];
                if (size<2 || i+2+size>bytes.Length) return false;
                if (marker==0xc0 || marker==0xc2)
                    return size>=8 && ((bytes[i+5]<<8)|bytes[i+6])==200 && ((bytes[i+7]<<8)|bytes[i+8])==320;
                if (marker==0xda || marker==0xd9) return false;
                i+=2+size;
            }
            return false;
        }
    }
}

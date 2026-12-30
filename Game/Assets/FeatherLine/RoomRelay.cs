using System;
using System.IO;
using System.Collections.Concurrent;
using System.Net;

using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace FeatherLine {
    public sealed partial class RoomRelay : MatchLink {
        public const string Endpoint="wss://featherline-test120.pages.dev/v1/";
        public volatile bool Registered,Direct;
        public readonly bool Four;
        public bool PreferDirect=true;
        public byte[] Roster;
        readonly ConcurrentQueue<byte[]> lobby=new ConcurrentQueue<byte[]>();
        public int Seat=>Roster==null?0:Roster[1];
        public bool P2P=>single?.Direct==true;
        public MatchLink Transport=>Direct?(MatchLink)candidate:single?.Transport??this;
        public bool Negotiating=>paired && !Ready;
        readonly ConcurrentQueue<byte[]> negotiation=new ConcurrentQueue<byte[]>();
        volatile bool paired;
        StarLink single;
        internal int SingleAttempts=>single?.Attempts??0;
        internal bool OnlyV6;
        internal string[] LabStun;
        internal bool BlockIce,InterruptTest,MappedOnly;
        public volatile string Failure="";
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR_WIN
        readonly MacSocket socket=new MacSocket();
#else
        readonly WindowsSocket socket=new WindowsSocket();
#endif
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        readonly ConcurrentQueue<byte[]> inbox=new ConcurrentQueue<byte[]>(),pending=new ConcurrentQueue<byte[]>();
        readonly ConcurrentQueue<byte[]> speechQueue=new ConcurrentQueue<byte[]>();
        readonly SemaphoreSlim signal=new SemaphoreSlim(0);
        readonly IPAddress local;
        readonly bool test;
        CourtLink candidate;
        public RoomRelay(string code,IPAddress address,string endpoint=Endpoint,bool testMode=false,bool four=false){
            Four=four;if(four)endpoint=endpoint.Replace("/v1/","/v4/");
            Host=code==null;local=address;test=testMode;
            if(Host){
                var bytes=new byte[4];
                using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);
                code=(BitConverter.ToUInt32(bytes,0)%1000000).ToString("D6");
            }
            Invite=code;
            Task.Run(()=>Run(new Uri(endpoint+(Host?"host/":"join/")+code)));
        }
        bool Nearby(IPAddress ip){
            if(local==null)return false;
            if(test && IPAddress.IsLoopback(ip) && IPAddress.IsLoopback(local))return true;
            var a=local.GetAddressBytes();var b=ip.GetAddressBytes();
            return b.Length==4 && (a[0]==10 || a[0]==192 && a[1]==168 || a[0]==172 && a[1]>=16 && a[1]<=31)
                && a[0]==b[0] && a[1]==b[1] && a[2]==b[2] && !ip.Equals(local);
        }
        void Control(string text){socket.Send(Encoding.ASCII.GetBytes(text),true);}
        void Run(Uri uri){
            try{
                socket.Connect(uri);
                if(test)UnityEngine.Debug.Log("ROOM_CONNECTED host="+uri.Host+" proxy=none");
                if(Closed){socket.Dispose();return;}
                var buffer=new byte[Four?60100:Host?516:60000];
                while(!Closed){
                    bool text;
                    int used=socket.Receive(buffer,out text);
                    if(!text){
                        if(!paired || used<1 || inbox.Count>=150 || (!Four && Host && used>64 && used!=VoiceFrame.Size && used!=VoiceFrame.OpusSize))throw new InvalidDataException();
                        byte[] data=new byte[used];Buffer.BlockCopy(buffer,0,data,0,used);
                        if(Four && used==48 && (data[0]>=11 && data[0]<=13))lobby.Enqueue(data);
                        else if(Four && data[0]==244){
                            if(surveyQueue.Count>=256)throw new InvalidDataException();
                            surveyQueue.Enqueue(data);
                        }else if(Four && data[0]==243){
                            if(starQueue.Count>=512)throw new InvalidDataException();
                            starQueue.Enqueue(data);
                        }else if(!Four){
                            if(negotiation.Count>=512)throw new InvalidDataException();
                            negotiation.Enqueue(data);
                        }else if(!Timing(data))inbox.Enqueue(data);
                        continue;
                    }
                    if(paired || Ready)throw new InvalidDataException();
                    string msg=Encoding.ASCII.GetString(buffer,0,used);
                    if(Four && msg=="PAIR"){
                        paired=Registered=true;Task.Run(Pump);continue;
                    }
                    if(msg=="WAIT" && Host){Registered=true;continue;}
                    if(msg=="OFFER" && Host){
                        if(PreferDirect && local!=null && (test || !IPAddress.IsLoopback(local))){
                            try{candidate=new CourtLink(local,CourtLink.Port);}catch(System.Net.Sockets.SocketException){}
                        }
                        Control(candidate==null?"RELAY":candidate.Invite);
                    }else if(msg.StartsWith("FL6/") && !Host){
                        string[] p=msg.Split('/');
                        IPAddress ip;
                        if(PreferDirect && p.Length==4 && p[2]=="45860" && IPAddress.TryParse(p[1],out ip) && Nearby(ip)){
                            candidate=new CourtLink(msg);
                            for(int i=0;i<65 && !candidate.Ready && !candidate.Closed;i++)Thread.Sleep(20);
                        }
                        Control(candidate!=null && candidate.Ready?"DIRECT":"RELAY");
                    }else if(msg=="DIRECT"){
                        if(candidate==null || !candidate.Ready)throw new IOException();
                        Direct=true;Ready=true;
                        socket.Dispose();
                        return;
                    }else if(msg=="RELAY"){
                        if(candidate!=null)candidate.Dispose();
                        candidate=null;paired=true;
                        Task.Run(Pump);
                    }else throw new InvalidDataException();
                }
            }catch(Exception ex){
                if(Closed){socket.Dispose();return;}
                Failure=ex.GetType().Name;
                if(test)UnityEngine.Debug.Log("ROOM_CAUSE "+ex.GetBaseException().Message);
                Dispose();socket.Dispose();
            }
        }
        void Pump(){
            try{
                while(!Closed){
                    signal.Wait(stop.Token);
                    byte[] data;
                    if(pending.TryDequeue(out data) || speechQueue.TryDequeue(out data))
                        socket.Send(data);
                }
            }catch(Exception){Dispose();}
        }
        // Only the Unity thread owns the WebRTC connection. WinHTTP stays alive for recovery.
        public void TickPeer(){
            if(!paired || Closed)return;
            if(Four){
                while(lobby.TryDequeue(out var row)){
                    Roster=row;Ready=row[0]==12;
                    if(Ready){EndSurvey();Host=Seat==0;}
                }
                if(Surveying)Survey();else if(Ready)TickStar();
                return;
            }
            if(single==null){
                single=new StarLink(Host,Host?1:0,QueueRelay,inbox.Enqueue,test,BlockIce,LabStun,true,MappedOnly,OnlyV6,PreferDirect);
                Ready=true;
            }
            single.Blocked=BlockIce;
            while(negotiation.TryDequeue(out var packet))single.RelayPacket(packet);
            single.Tick(UnityEngine.Time.realtimeSinceStartup);
            if(InterruptTest && single.Direct){InterruptTest=false;single.Fallback();}
        }
        public void ReleasePeer(){
            EndSurvey();foreach(var leg in legs)leg?.Dispose();
            single?.Dispose();single=null;
        }
        public override void Send(byte[] msg){
            if(Closed)return;
            if(Four && Ready){
                if(VoiceFrame.IsVoice(msg)){
                    // The opposing pair never sends private audio through the host.
                    if(msg[2]==0){
                        if(Seat<2 && legs[Seat^1].Voice(msg))return;
                    }else if(Host){
                        ForwardRoomVoice(msg);return;
                    }else if(legs[0].Voice(msg))return;
                    QueueRelay(msg);return;
                }
                if(!Host && msg.Length==51){legs[0].Game(msg);return;}
            }
            if(Direct){candidate.Send(msg);return;}
            if(single!=null){
                if(VoiceFrame.IsVoice(msg)){
                    if(!single.Voice(msg))QueueRelay(msg);
                }else single.Game(msg);
                return;
            }
            QueueRelay(msg);
        }
        void QueueRelay(byte[] msg){
            // Preserve the order of gameplay and ICE; never let stale voice delay a shot.
            if(VoiceFrame.IsVoice(msg) || msg.Length==VoiceFrame.OpusSize+2 && msg[0]==243 && msg[2]==250){
                if(pending.Count>32 || speechQueue.Count>=16)return;
                speechQueue.Enqueue(msg);signal.Release();return;
            }
            if(pending.Count>=(Four?256:90)){Dispose();return;}
            pending.Enqueue(msg);signal.Release();
        }
        public override byte[] Receive(){
            if(Direct){
                if(candidate.Closed){Dispose();return null;}
                return candidate.Receive();
            }
            byte[] data;return inbox.TryDequeue(out data)?data:null;
        }
        public override void Dispose(){
            if(Closed)return;
            Closed=true;Ready=false;stop.Cancel();
            if(candidate!=null)candidate.Dispose();
            if(!Direct)Task.Run(()=>socket.Dispose());
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

namespace FeatherLine {
    // A leg has its own ICE, relay echo, ordered gameplay stream and failover.
    // The room remains connected while any subset of the three legs is direct.
    internal sealed class StarLink : MatchLink {
        readonly Action<byte[]> relay,deliver;
        readonly int remote;
        readonly SnapshotDelta snapshots=new SnapshotDelta();
        internal bool Blocked;
        readonly bool singles,mapped,onlyV6;
        readonly string[] stun;
        float retryAt,compareAt;
        int slower;
        float lastProgress,repairAt;
        int repairedThrough;
        bool waiting,relayOnly;
        public long RawBytes,WireBytes;
        readonly bool trace;
        PeerPath peer;
        float nextProbe,started,nextAck;
        int written,read,acknowledged,lastAck;
        readonly Queue<byte[]> pending=new Queue<byte[]>();
        readonly Queue<byte[]> relayTail=new Queue<byte[]>();
        bool onDirect;
        readonly Dictionary<int,byte[]> early=new Dictionary<int,byte[]>();
        public bool Direct=>peer!=null && peer.Active;
        public MatchLink Transport=>Direct?(MatchLink)peer:this;
        internal int InFlight=>written-acknowledged;
        public int Latency=>Transport.Rtt;
        internal int Attempts {get;private set;}
        public StarLink(bool host,int seat,Action<byte[]> send,Action<byte[]> receive,bool test,bool blocked,string[] stun,bool solo=false,bool mappedOnly=false,bool v6=false,bool prefer=true){
            Host=host;remote=seat;Blocked=blocked;singles=solo;mapped=mappedOnly;onlyV6=v6;this.stun=stun;relay=send;deliver=receive;trace=test;
            relayOnly=!prefer;
            if(relayOnly)Send(PeerPath.Frame(PeerPath.Op.RelayOnly));else Restart(false);
            Probe();nextProbe=started+.5f;
        }
        // Only relay/control data goes through this method. The Worker stamps the source.
        public override void Send(byte[] packet){
            if(singles){relay(packet);return;}
            var envelope=new byte[packet.Length+2];envelope[0]=243;envelope[1]=(byte)remote;
            Buffer.BlockCopy(packet,0,envelope,2,packet.Length);relay(envelope);
        }
        public void RelayPacket(byte[] packet){
            if((singles || !Host) && VoiceFrame.IsVoice(packet)){deliver(packet);return;}
            if(PeerPath.IsSignal(packet)){
                if(packet[4]==(byte)PeerPath.Op.RelayOnly){
                    relayOnly=true;if(peer!=null)Fallback();return;
                }
                if(relayOnly)return;
                if(packet[4]==(byte)PeerPath.Op.Retry && !Host){
                    // The host is the sole retry initiator. Discard the previous ICE
                    // agent even if its failure notification was delayed.
                    if(peer!=null)Fallback();
                    Restart(false);return;
                }
                if(peer==null)return;
                if(waiting){
                    if(packet[4]!=(byte)PeerPath.Op.Hello)return;
                    waiting=false;
                }
                try{peer.Accept(packet);}catch(Exception){Fallback();}
            }else if(!Timing(packet))ReceiveFrame(packet);
        }
        public void Game(byte[] data){
            byte kind=5;
            if(Host && !singles){
                var encoded=snapshots.Encode(data);
                if(encoded!=data)kind=7;
                RawBytes+=data.Length;WireBytes+=encoded.Length;data=encoded;
            }
            var frame=new byte[data.Length+9];frame[0]=kind;
            Buffer.BlockCopy(BitConverter.GetBytes(++written),0,frame,1,4);
            Buffer.BlockCopy(BitConverter.GetBytes(lastAck=read),0,frame,5,4);
            Buffer.BlockCopy(data,0,frame,9,data.Length);
            if(Direct){
                if(pending.Count==0)lastProgress=UnityEngine.Time.realtimeSinceStartup;
                pending.Enqueue(frame);
                peer.Send(frame);
                if(peer.Failed || pending.Count>=48)Fallback();
            }else{
                if(!singles && !relayOnly){
                    if(relayTail.Count==24)relayTail.Dequeue();
                    relayTail.Enqueue(frame);
                }
                Send(frame);
            }
        }
        void ReceiveFrame(byte[] frame){
            if(frame.Length==10 && frame[0]==6){Acknowledge(BitConverter.ToInt32(frame,1));return;}
            if(frame.Length<10 || (frame[0]!=5 && (Host || frame[0]!=7)) || (Host && (singles ? frame.Length!=59 && frame.Length!=18 : frame.Length!=60)))throw new InvalidDataException();
            int seq=BitConverter.ToInt32(frame,1);
            Acknowledge(BitConverter.ToInt32(frame,5));
            if(seq<=read)return;
            if(seq-read>256)throw new InvalidDataException();
            early[seq]=frame;
            while(early.TryGetValue(read+1,out var item)){
                early.Remove(++read);
                int offset=Host && !singles?1:0;
                var body=new byte[item.Length-9+offset];
                if(offset!=0)body[0]=(byte)remote;
                Buffer.BlockCopy(item,9,body,offset,item.Length-9);deliver(Host || singles?body:snapshots.Decode(body,item[0]==7));
            }
        }
        void Acknowledge(int seq){
            if(seq<=acknowledged || seq>written)return;
            acknowledged=seq;
            lastProgress=UnityEngine.Time.realtimeSinceStartup;
            while(pending.Count!=0 && BitConverter.ToInt32(pending.Peek(),1)<=seq)pending.Dequeue();
            while(relayTail.Count!=0 && BitConverter.ToInt32(relayTail.Peek(),1)<=seq)relayTail.Dequeue();
        }
        void Restart(bool retry){
            Attempts++;
            started=UnityEngine.Time.realtimeSinceStartup;
            peer=new PeerPath(Host,Send,trace,Blocked,mapped,onlyV6,stun,singles);
            if(retry){waiting=true;Send(PeerPath.Frame(PeerPath.Op.Retry));}
            Send(PeerPath.Frame(PeerPath.Op.Hello));
        }
        // Rescue a stalled ordered stream without waiting for the entire ICE leg to fail.
        // Retransmit original sequence numbers only. The receiver deduplicates BEFORE
        // delta decoding, so an ACK race cannot double-apply a shot or corrupt a baseline.
        void Rescue(float now){
            if(singles || !Direct || pending.Count==0 || now<repairAt)return;
            float grace=Math.Max(.14f,Math.Min(.55f,.085f+.0016f*Math.Max(0,peer.Rtt)));
            if(now-lastProgress<grace)return;
            if(now-lastProgress>Math.Max(.48f,2*grace)){Fallback();return;}
            int budget=4;
            foreach(var packet in pending){
                int seq=BitConverter.ToInt32(packet,1);
                if(seq<=repairedThrough)continue;
                Send(packet);repairedThrough=seq;
                if(--budget==0)break;
            }
            repairAt=now+.065f;
        }
        public void Tick(float now){
            if(now>=nextProbe){Probe();nextProbe=now+(Direct?2f:.5f);}
            if(peer==null){
                if(Host && !relayOnly && retryAt>0 && now>=retryAt){retryAt=0;Restart(true);}
                return;
            }
            if(Direct && now>=compareAt){
                compareAt=now+2;
                slower=Rtt>0 && peer.Rtt>60 && peer.Rtt>Rtt+20?slower+1:0;
                if(slower>=4){Fallback();return;}
            }
            try{
                peer.Advance(now,Rtt);
                byte[] data;
                while((data=peer.Receive())!=null){
                    if(VoiceFrame.IsVoice(data)){
                        if(Host && !singles){
                            if(data[2]==0 && remote!=1)continue;
                            data[3]=(byte)remote;
                        }
                        deliver(data);
                    }else ReceiveFrame(data);
                }
                if(peer.Failed || (!peer.Active && now-started>6)){Fallback();return;}
                // When a faster path opens, bridge the relay tail before the next
                // delta. Never replay a partial tail or skip a sequence number.
                if(Direct && !onDirect){
                    onDirect=true;
                    if(relayTail.Count>0 && BitConverter.ToInt32(relayTail.Peek(),1)==acknowledged+1)
                        foreach(var frame in relayTail)peer.Send(frame);
                    relayTail.Clear();
                }
                Rescue(now);
                if(Direct && lastAck!=read && now>=nextAck){
                    var ack=new byte[10];ack[0]=6;
                    Buffer.BlockCopy(BitConverter.GetBytes(lastAck=read),0,ack,1,4);
                    peer.Send(ack);nextAck=now+(singles?.12f:.046f);
                }
            }catch(Exception){Fallback();}
        }
        public bool Voice(byte[] data)=>Direct && peer.SendVoice(data);
        public void Fallback(){
            if(peer==null)return;
            if(trace)UnityEngine.Debug.Log("STAR_RELAY seat="+remote+" cause="+peer.Failure+" replay="+pending.Count);
            Send(PeerPath.Frame(PeerPath.Op.Fallback));
            waiting=false;slower=0;onDirect=false;
            // A short pause bounds signalling traffic; there is no lifetime attempt limit.
            if(Host)retryAt=UnityEngine.Time.realtimeSinceStartup+2f;
            Dispose();
            // Re-send only unconfirmed direct data. Duplicate and out-of-order arrivals
            // are filtered before applying a strike or a differential flight snapshot.
            while(pending.Count>0)Send(pending.Dequeue());
        }
        public override byte[] Receive()=>null;
        public override void Dispose(){var old=peer;peer=null;old?.Dispose();}
    }
}

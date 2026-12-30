using System;
using System.IO;

namespace FeatherLine {
    public enum DelayCall : byte { None, Reminder, Yellow, Red }
    public sealed partial class Singles {
        public const double ReadyLimit=25;
        const double Grace=5;
        public DelayCall CallA,CallB,LastCall;
        public bool CalledHome,PenaltyPoint,ServerSet,ReceiverSet=true;
        public double ReadySeconds=ReadyLimit,Notice;
        double still;
        ServeKind? queuedServe;
        V3 queuedTarget;
        public bool WaitingForPlay {get{return Tactical && Toss==TossPhase.Done && State==RallyState.Serve;}}
        public bool BothReady {get{return ServerSet && ReceiverSet;}}
        public int ClockNumber {get{return (int)Math.Ceiling(Math.Max(0,ReadySeconds-1e-7));}}
        void ResetReadiness(){
            queuedServe=null;ServerSet=false;ReceiverSet=true;still=0;
            if(State!=RallyState.Point || PenaltyPoint)ReadySeconds=ReadyLimit;
            PenaltyPoint=false;
        }
        public void ConfirmServer(bool home){
            if(WaitingForPlay && home==Score.AServes)ServerSet=true;
        }
        void RequestService(ServeKind kind,V3 target){
            ServerSet=true;
            if(!ReceiverSet){queuedServe=kind;queuedTarget=target;return;}
            LaunchServe(kind,target);
        }
        void ReceiverMovement(double distance){
            if(distance>1e-6){still=0;ReceiverSet=false;}
            else if(!ReceiverSet){still+=Practice.Tick;ReceiverSet=still>=.16;}
        }
        // The host advances this clock in real time, independent of rally speed.
        public bool AdvanceClock(double seconds){
            if(!Tactical || Toss!=TossPhase.Done || Show!=Segment.Live || seconds<=0)return false;
            Notice=Math.Max(0,Notice-seconds);
            if(State==RallyState.Point && !PenaltyPoint){
                ReadySeconds=Math.Max(0,ReadySeconds-seconds);return false;
            }
            if(!WaitingForPlay || BothReady)return false;
            ReadySeconds-=seconds;
            if(ReadySeconds>1e-7)return false;
            CalledHome=ServerSet?!Score.AServes:Score.AServes;
            DelayCall previous=CalledHome?CallA:CallB;
            LastCall=previous==DelayCall.None?DelayCall.Reminder:
                previous==DelayCall.Reminder?DelayCall.Yellow:DelayCall.Red;
            if(CalledHome)CallA=LastCall;else CallB=LastCall;
            Notice=4;
            if(LastCall!=DelayCall.Red){ReadySeconds=Grace;return false;}
            ReadySeconds=0;queuedServe=null;PenaltyPoint=true;
            WonA=!CalledHome;
            if(WonA)TotalA++;else TotalB++;
            if(Doubles)RotatePair();
            AwardPoint();
            return true;
        }
        void WriteReadiness(BinaryWriter w,bool flip){
            w.Write((byte)(flip?CallB:CallA));w.Write((byte)(flip?CallA:CallB));w.Write((byte)LastCall);w.Write(flip!=CalledHome);
            w.Write(PenaltyPoint);w.Write(ServerSet);w.Write(ReceiverSet);
            w.Write((float)ReadySeconds);w.Write((float)Notice);
        }
        void ReadReadiness(BinaryReader r){
            CallA=(DelayCall)r.ReadByte();CallB=(DelayCall)r.ReadByte();LastCall=(DelayCall)r.ReadByte();
            if(CallA>DelayCall.Red || CallB>DelayCall.Red || LastCall>DelayCall.Red)throw new InvalidDataException();
            CalledHome=r.ReadBoolean();PenaltyPoint=r.ReadBoolean();ServerSet=r.ReadBoolean();ReceiverSet=r.ReadBoolean();
            ReadySeconds=Bound(r.ReadSingle(),ReadyLimit);Notice=Bound(r.ReadSingle(),4);
        }
    }
}

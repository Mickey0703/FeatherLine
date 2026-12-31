using System;
using System.Collections.Concurrent;
using System.IO;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class RoomRelay {
        readonly ConcurrentQueue<byte[]> surveyQueue=new ConcurrentQueue<byte[]>();
        readonly StarLink[] trials=new StarLink[4];
        public bool Surveying=>Roster!=null && Roster[0]==13;
        float surveyStart,nextReport;
        void TrialSignal(byte[] data){data[0]=244;QueueRelay(data);}
        void EndSurvey(){
            for(int i=0;i<4;i++){trials[i]?.Dispose();trials[i]=null;}
        }
        // Probe each pair before deciding who will simulate the match. Keep the lobby owner
        // independent of the game host and use fresh sequence spaces once teams are assigned.
        void Survey(){
            float now=Time.realtimeSinceStartup;
            if(trials[Seat^1]==null){
                surveyStart=now;
                for(int i=0;i<4;i++)if(i!=Seat)
                    trials[i]=new StarLink(Seat<i,i,TrialSignal,_=>{},test,BlockIce,LabStun,prefer:PreferDirect);
            }
            while(surveyQueue.TryDequeue(out var frame)){
                if(frame.Length<8 || frame[1]>3 || frame[1]==Seat)continue;
                var data=new byte[frame.Length-2];
                Buffer.BlockCopy(frame,2,data,0,data.Length);
                trials[frame[1]].RelayPacket(data);
            }
            bool done=true;
            foreach(var trial in trials)if(trial!=null){
                trial.Tick(now);done&=trial.Direct && trial.Latency>0;
            }
            if(now<nextReport || (!done && now-surveyStart<4.5f))return;
            var report=new byte[9];report[0]=245;
            for(int i=0;i<4;i++)if(i!=Seat){
                int ms=trials[i].Latency;
                int cost=(ms<1?2000:Math.Min(ms,2000))+(trials[i].Direct?0:15);
                report[1+i*2]=(byte)cost;report[2+i*2]=(byte)(cost>>8);
            }
            QueueRelay(report);nextReport=now+1;
        }
        readonly StarLink[] legs=new StarLink[4];
        readonly ConcurrentQueue<byte[]> starQueue=new ConcurrentQueue<byte[]>();
        public bool DirectTo(int seat)=>legs[seat]?.Direct==true;
        public int RoundTrip(int seat)=>legs[seat]?.Latency??-1;
        internal float StateSpacing(int seat){
            var leg=legs[seat];
            int rtt=leg.Latency;
            // Allow one round trip of frames before treating outstanding ACKs as congestion.
            if(leg.InFlight>Math.Max(5,rtt*60/1000+4))return 1f/24;
            if(!leg.Direct && rtt>100)return 1f/30;
            return 0;
        }
        public void SendTo(int seat,byte[] state)=>legs[seat].Game(state);
        internal string Traffic(int i)=>legs[i].WireBytes+"/"+legs[i].RawBytes;
        internal StarLink TestLeg(int seat)=>legs[seat];
        internal void InterruptLeg(int seat)=>legs[seat].Fallback();
        void ForwardRoomVoice(byte[] data){
            for(int i=1;i<4;i++){
                if(i==data[3])continue;
                if(!legs[i].Voice(data) && pending.Count<8)legs[i].Send(data);
            }
        }
        void FromLeg(byte[] data){
            if(Host && VoiceFrame.IsVoice(data) && data[2]==1)ForwardRoomVoice(data);
            inbox.Enqueue(data);
        }
        void TickStar(){
            if(legs[Host?1:0]==null){
                for(int i=Host?1:0;i<(Host?4:1);i++)
                    legs[i]=new StarLink(Host,i,QueueRelay,FromLeg,test,BlockIce,LabStun,prefer:PreferDirect);
            }
            while(starQueue.TryDequeue(out var frame)){
                if(frame.Length<3 || frame[1]>3 || legs[frame[1]]==null)throw new InvalidDataException();
                var data=new byte[frame.Length-2];
                Buffer.BlockCopy(frame,2,data,0,data.Length);
                legs[frame[1]].RelayPacket(data);
            }
            float now=Time.realtimeSinceStartup;
            foreach(var leg in legs)leg?.Tick(now);
        }
    }
}

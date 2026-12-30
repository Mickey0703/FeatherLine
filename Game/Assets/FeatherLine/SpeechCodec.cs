using System;
using System.Collections.Generic;
using Concentus.Enums;
using Concentus.Structs;

namespace FeatherLine {
    // 48 kHz mono, 20 ms, 64 kb/s. Reset the encoder across privacy boundaries.
    sealed class SpeechCodec {
        internal const int Rate=48000,Samples=960;
        OpusEncoder encoder;
        OpusDecoder decoder;
        ushort sent;
        bool previousAll;
        public void CloseMic(){encoder=null;}
        public byte[] Encode(float[] samples,bool all){
            if(encoder==null || all!=previousAll){
                encoder=OpusEncoder.Create(Rate,1,OpusApplication.OPUS_APPLICATION_AUDIO);
                encoder.Bitrate=64000;encoder.UseVBR=false;encoder.Complexity=9;
                previousAll=all;
            }
            var data=new byte[VoiceFrame.OpusSize];
            data[0]=250;data[1]=76;data[2]=(byte)(all?1:0);
            sent++;data[4]=(byte)sent;data[5]=(byte)(sent>>8);
            int n=encoder.Encode(samples,0,Samples,data,6,data.Length-6);
            if(n!=data.Length-6)throw new InvalidOperationException("Unexpected Opus frame size");
            return data;
        }
        public bool Decode(byte[] data,float[] samples){
            if(data!=null && data.Length!=VoiceFrame.OpusSize)return false;
            if(decoder==null || data!=null && previousAll!=(data[2]==1)){
                if(data==null)return false;
                decoder=OpusDecoder.Create(Rate,1);
                previousAll=data[2]==1;
            }
            try{
                // A zero-length packet requests Opus packet-loss concealment.
                return decoder.Decode(data, data==null?0:6,data==null?0:data.Length-6,samples,0,Samples,false)==Samples;
            }catch(Exception){decoder=null;return false;}
        }
    }

    // Queue separately per talker. Wait for reordered packets until their play deadline.
    sealed class SpeechBuffer {
        readonly Dictionary<int,byte[]> queue=new Dictionary<int,byte[]>();
        SpeechCodec codec;
        int expected,latest;
        double arrived,due,jitter=.006;
        public double Delay=>Math.Min(.15,.055+3*jitter);
        public void Push(byte[] data,double now){
            int seq=data[4]|data[5]<<8;
            int gap=(seq-expected)&65535;
            if(codec!=null && gap>=32768 && now-arrived<1)return;
            if(codec==null || now-arrived>.4 || gap>16){
                queue.Clear();expected=latest=seq;due=now+Delay;arrived=now;codec=new SpeechCodec();
            }
            int diff=(seq-latest)&65535;
            if(diff>0 && diff<32768){
                jitter+=.125*(Math.Min(.08,Math.Abs(now-arrived-.02*diff))-jitter);
                latest=seq;arrived=now;
            }
            queue[seq]=data;
        }
        public bool Pull(double now,float[] samples,out double start){
            start=0;
            if(queue.Count==0 || due>now+.095)return false;
            byte[] packet;
            if(!queue.TryGetValue(expected,out packet) && due>now+.025)return false;
            queue.Remove(expected);expected=(expected+1)&65535;
            if(due<now+.012)due=now+Delay;
            start=due;due+=.020;
            return codec.Decode(packet,samples);
        }
    }
}

using System;
using System.IO;

namespace FeatherLine {
    // Reliable per-seat sequence numbers are restored before decoding a delta.
    // Each mask describes the changed bytes in the next group of eight.
    public sealed class SnapshotDelta {
        byte[] baseline;
        int chain;
        public byte[] Encode(byte[] state){
            var previous=baseline;baseline=state;
            if(previous==null || previous.Length!=state.Length || state.Length>4096 || chain>=59){
                chain=0;return state;
            }
            var delta=new byte[state.Length];
            int pos=0;
            for(int i=0;i<state.Length;i+=8){
                if(pos>=delta.Length){chain=0;return state;}
                int mask=pos++;
                for(int j=i;j<Math.Min(i+8,state.Length);j++){
                    if(previous[j]==state[j])continue;
                    if(pos>=delta.Length){chain=0;return state;}
                    delta[mask]|=(byte)(1<<(j-i));delta[pos++]=state[j];
                }
            }
            chain++;Array.Resize(ref delta,pos);return delta;
        }
        public byte[] Decode(byte[] payload,bool delta){
            if(!delta)return baseline=payload;
            if(baseline==null || baseline.Length>4096)throw new InvalidDataException();
            var state=(byte[])baseline.Clone();int pos=0;
            for(int i=0;i<state.Length;i+=8){
                if(pos>=payload.Length)throw new InvalidDataException();
                int mask=payload[pos++];
                for(int j=i;j<Math.Min(i+8,state.Length);j++)if((mask&(1<<(j-i)))!=0){
                    if(pos>=payload.Length)throw new InvalidDataException();
                    state[j]=payload[pos++];
                }
            }
            if(pos!=payload.Length)throw new InvalidDataException();
            return baseline=state;
        }
    }
}

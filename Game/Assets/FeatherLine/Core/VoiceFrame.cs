using System;

namespace FeatherLine {
    // 20 ms of 16 kHz mono with logarithmic companding. Each packet decodes independently.
    public static class VoiceFrame {
        public const int Rate=16000, Samples=320, Size=Samples+4, OpusSize=166;
        public static bool IsVoice(byte[] data){
            return (data.Length==Size || data.Length==OpusSize) && data[0]==250 && data[1]==76 && data[2]<=1 && data[3]<=3;
        }
        public static byte[] Encode(float[] samples,bool all){
            var data=new byte[Samples+4];
            data[0]=250;data[1]=76;data[2]=(byte)(all?1:0);
            for(int i=0;i<Samples;i++){
                double level=Math.Min(1,Math.Abs(samples[i]));
                int code=(int)Math.Round(127*Math.Log(1+255*level)/Math.Log(256));
                data[4+i]=(byte)(code+(samples[i]<0?128:0));
            }
            return data;
        }
        public static bool Decode(byte[] data,float[] samples){
            if(data.Length!=Size || !IsVoice(data))return false;
            for(int i=0;i<Samples;i++){
                int code=data[i+4];
                samples[i]=(float)((Math.Pow(256,(code&127)/127.0)-1)/(code>=128?-255:255));
            }
            return true;
        }
    }
}

using UnityEngine;
using System;

namespace FeatherLine {
    public sealed partial class CourtView {
        AudioClip mic;
        readonly SpeechCodec outgoing=new SpeechCodec();
        readonly SpeechBuffer[] incoming=new SpeechBuffer[4];
        AsyncOperation permission;
        int cursor,hangover;
        bool roomVoice,voiceMuted,micEnabled;
        float lastSample;
        float micWarning,micLevel,feedbackUntil,filterLast,filterOut,noiseEnvelope;
        readonly float[] talkLevel=new float[4],talkUntil=new float[4];
        string voiceNotice="";
        bool voiceStarted;
        void EnableMic(){
            micEnabled=true;micWarning=0;
            if(!Application.HasUserAuthorization(UserAuthorization.Microphone))
                permission=Application.RequestUserAuthorization(UserAuthorization.Microphone);
        }
        void StartRoomVoice(){
            if(voiceStarted)return;
            Array.Clear(lastPing,0,4);Array.Clear(swingMs,0,4);warnUntil=0;
            voiceStarted=true;roomVoice=media[9]!=0;
            if(media[10]!=0 && Application.isFocused)EnableMic();
            if(micEnabled)NotifyVoice("麦克风已开启");
        }
        void NotifyVoice(string text){voiceNotice=text;feedbackUntil=NowUI+1.5f;}
        void ClearTalkers(){
            Array.Clear(talkUntil,0,4);Array.Clear(incoming,0,4);Array.Clear(at,0,4);
            foreach(var src in voices)if(src)src.Stop();
        }
        readonly float[] pcm=new float[SpeechCodec.Samples];
        readonly float[] legacy=new float[VoiceFrame.Samples];
        float[] capture;
        readonly AudioSource[,] voices=new AudioSource[4,12];
        readonly int[] index=new int[4];
        readonly double[] at=new double[4];
        void ReleaseMic(){
            micEnabled=false;micLevel=filterLast=filterOut=noiseEnvelope=0;hangover=0;outgoing.CloseMic();
            if(!mic)return;
            Microphone.End(inputDevice);Destroy(mic);mic=null;
        }
        void StopVoice(){
            ReleaseMic();ClearTalkers();roomVoice=voiceMuted=voiceStarted=false;micWarning=feedbackUntil=0;
            foreach(var src in voices)if(src){Destroy(src.clip);Destroy(src);}
            Array.Clear(incoming,0,4);Array.Clear(voices,0,voices.Length);Array.Clear(at,0,4);
        }
        void VoiceTick(){
            if(!testMic && Input.GetKeyDown(KeyCode.N)){
                voiceMuted=!voiceMuted;ClearTalkers();NotifyVoice(voiceMuted?"已停止收听":"已恢复收听");
                foreach(var src in voices)if(src)src.mute=voiceMuted;
            }
            if(!voiceMuted)PlayVoices();
            if(!Application.isFocused){ReleaseMic();testMic=false;return;}
            if(!testMic && Squad!=null && Input.GetKeyDown(KeyCode.Y)){
                roomVoice=!roomVoice;NotifyVoice(roomVoice?"全房语音":"队内语音");
                // Never forward a buffered team conversation into the room.
                if(mic)cursor=Mathf.Max(0,Microphone.GetPosition(inputDevice));
                hangover=0;outgoing.CloseMic();
            }
            if(!testMic && Input.GetKeyDown(KeyCode.T)){
                if(micEnabled){ReleaseMic();NotifyVoice("麦克风已关闭");return;}
                EnableMic();NotifyVoice("麦克风已开启");
            }
            micLevel=Mathf.MoveTowards(micLevel,0,Time.unscaledDeltaTime*2.8f);
            if(!micEnabled || permission!=null && !permission.isDone)return;
            if(!Application.HasUserAuthorization(UserAuthorization.Microphone)){
                ReleaseMic();micWarning=NowUI+2;return;
            }
            try{
                if(!mic){
                    if(Microphone.devices.Length>0)mic=Microphone.Start(inputDevice,true,1,SpeechCodec.Rate);
                    if(!mic || mic.channels<1 || mic.frequency!=SpeechCodec.Rate){ReleaseMic();micWarning=NowUI+2;return;}
                    capture=mic.channels==1?pcm:new float[pcm.Length*mic.channels];
                    cursor=0;lastSample=NowUI;
                }
                int end=Microphone.GetPosition(inputDevice);
                if(end<0){ReleaseMic();micWarning=NowUI+2;return;}
                int available=(end+mic.samples-cursor)%mic.samples;
                if(available>=pcm.Length)lastSample=NowUI;
                if(NowUI-lastSample>2){ReleaseMic();micWarning=NowUI+2;return;}
                if(available>pcm.Length*12){cursor=end;return;}
                while(available>=pcm.Length){
                    if(!mic.GetData(capture,cursor)){ReleaseMic();micWarning=NowUI+2;return;}
                    if(capture!=pcm){
                        for(int i=0;i<pcm.Length;i++){
                            float sum=0;
                            for(int c=0;c<mic.channels;c++)sum+=capture[i*mic.channels+c];
                            pcm[i]=sum/mic.channels;
                        }
                    }
                    // Keep quiet microphones from filling the relay queue. Preserve soft syllable tails.
                    float energy=0;
                    float gain=media[6]*.1f;
                    for(int i=0;i<pcm.Length;i++){
                        float sample=pcm[i];
                        if(media[8]!=0){
                            filterOut=sample-filterLast+.99f*filterOut;filterLast=sample;
                            noiseEnvelope=Mathf.Max(Mathf.Abs(filterOut),noiseEnvelope*.9995f);
                            sample=filterOut*Mathf.Lerp(.16f,1,Mathf.InverseLerp(.001f,.009f,noiseEnvelope));
                        }
                        pcm[i]=Mathf.Clamp(sample*gain,-1,1);energy+=pcm[i]*pcm[i];
                    }
                    micLevel=Mathf.Max(micLevel,Mathf.Clamp01(Mathf.Sqrt(energy/pcm.Length)*8));
                    if(energy>pcm.Length*.00000004f)hangover=35;
                    if(!testMic && hangover>0){
                        hangover--;link.Send(outgoing.Encode(pcm,Squad==null || roomVoice));
                    }
                    cursor=(cursor+pcm.Length)%mic.samples;available-=pcm.Length;
                }
            }catch(Exception){ReleaseMic();micWarning=NowUI+2;}
        }
        bool ReceiveVoice(byte[] data){
            if(!VoiceFrame.IsVoice(data))return false;
            if(voiceMuted)return true;
            int id=Squad!=null?data[3]:0;
            if(id>=incoming.Length)return true;
            double now=AudioSettings.dspTime;
            if(data.Length==VoiceFrame.OpusSize){
                var stream=incoming[id]??(incoming[id]=new SpeechBuffer());
                stream.Push(data,now);
            }else if(VoiceFrame.Decode(data,legacy)){
                if(at[id]<now+.015)at[id]=now+.08;
                PlayPacket(id,legacy,VoiceFrame.Rate,at[id]);at[id]+=.02;
            }
            return true;
        }
        void PlayVoices(){
            double now=AudioSettings.dspTime;
            for(int id=0;id<4;id++){
                var stream=incoming[id];
                if(stream==null)continue;
                while(stream.Pull(now,pcm,out double start))PlayPacket(id,pcm,SpeechCodec.Rate,start);
            }
        }
        void PlayPacket(int id,float[] audio,int rate,double start){
            int slot=index[id]++%12;
            var src=voices[id,slot];
            if(!src){
                src=voices[id,slot]=gameObject.AddComponent<AudioSource>();
                src.playOnAwake=false;src.spatialBlend=0;src.volume=.82f*media[4]/10f;
                src.clip=AudioClip.Create("Chat",audio.Length,1,rate,false);
            }
            if(src.clip.frequency!=rate || src.clip.samples!=audio.Length){
                src.Stop();Destroy(src.clip);
                src.clip=AudioClip.Create("Chat",audio.Length,1,rate,false);
            }
            src.clip.SetData(audio,0);src.PlayScheduled(start);
            float energy=0;
            foreach(float v in audio)energy+=v*v;
            float level=Mathf.Clamp01(Mathf.Sqrt(energy/audio.Length)*8);
            if(level>.018f){talkLevel[id]=level;talkUntil[id]=NowUI+.3f;}
        }
    }
}

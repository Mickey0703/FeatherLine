using System;
using System.Collections;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        IEnumerator CheckStar(){
            var rooms=new RoomRelay[4];
            var check=Array.IndexOf(Environment.GetCommandLineArgs(),"--solo-check")>=0?SoloTraffic(rooms):StarTraffic(rooms);
            int result=0;
            for(;;){
                try{if(!check.MoveNext())break;}
                catch(Exception e){Debug.LogException(e);result=7;break;}
                yield return check.Current;
            }
            foreach(var room in rooms){room?.ReleasePeer();room?.Dispose();}
            Application.Quit(result);
        }
        IEnumerator SoloTraffic(RoomRelay[] rooms){
            var host=rooms[0]=new RoomRelay(null,null,MatchEndpoint,true);
            RoomRelay guest=null;
            var game=new Singles();game.FriendMatch(1);
            var client=new Singles();client.FriendMatch(1);
            var talk=new[]{new SpeechCodec(),new SpeechCodec()};
            var listen=new[]{new SpeechCodec(),new SpeechCodec()};
            var samples=new float[SpeechCodec.Samples];
            var decoded=new float[samples.Length];
            for(int j=0;j<samples.Length;j++)samples[j]=(float)Math.Sin(.19*j)*.2f;
            int sent=0,controls=0,states=0,phase=0,waitFor=0;
            int[,] heard=new int[2,3];
            float deadline=Time.realtimeSinceStartup+70,next=0;
            while(Time.realtimeSinceStartup<deadline){
                host.TickPeer();guest?.TickPeer();
                if(host.Closed || guest!=null && guest.Closed)throw new Exception("solo disconnected");
                if(host.Registered && guest==null)guest=rooms[1]=new RoomRelay(host.Invite,null,MatchEndpoint,true);
                if(!host.Ready || guest==null || !guest.Ready){yield return null;continue;}
                bool direct=host.P2P && guest.P2P;
                if(sent==0){
                    var card=KitPacket.Encode("TEST",0,0,0,0,0,0,0,true);
                    host.Send(card);guest.Send(card);
                }
                if(phase<3 && Time.realtimeSinceStartup>=next){
                    next=Time.realtimeSinceStartup+.032f;
                    sent++;game.Timer=sent;
                    host.Send(game.Snapshot());
                    guest.Send(client.Controls(0,0,false,false,false,null,0,0));
                    for(int i=0;i<2;i++)rooms[i].Send(talk[i].Encode(samples,true));
                }
                for(int i=0;i<2;i++){
                    byte[] data;
                    while((data=rooms[i].Receive())!=null){
                        if(VoiceFrame.IsVoice(data)){
                            if(phase<3 && (phase==1?!host.P2P && !guest.P2P:direct) && listen[i].Decode(data,decoded))
                                heard[i,phase]++;
                        }else if(data.Length==9 && data[0]==4)continue;
                        else if(i==0){
                            game.AcceptControls(data);
                            if(game.Acknowledged!=++controls)throw new Exception("solo input order");
                        }else{
                            client.Mirror(data);
                            if(client.Timer!=++states)throw new Exception("solo state order");
                        }
                    }
                }
                if(phase==0 && heard[0,0]>8 && heard[1,0]>8){
                    Debug.Log("SOLO_DIRECT ms="+host.Transport.Rtt);
                    host.BlockIce=guest.BlockIce=true;host.InterruptTest=true;
                    phase=1;waitFor=host.SingleAttempts+4;
                }
                if(phase==1 && host.SingleAttempts>=waitFor && guest.SingleAttempts>=waitFor){
                    if(heard[0,1]<20 || heard[1,1]<20)throw new Exception("solo relay voice");
                    host.BlockIce=guest.BlockIce=false;
                    if(direct)phase=2;
                }
                if(phase==2 && heard[0,2]>8 && heard[1,2]>8)phase=3;
                if(phase==3 && sent==states && sent==controls){
                    Debug.Log($"SOLO_PASS attempts={host.SingleAttempts} ms={host.Transport.Rtt} sent={sent} inputs={controls} states={states} voice={heard[0,0]}/{heard[1,0]} relay={heard[0,1]}/{heard[1,1]} restored={heard[0,2]}/{heard[1,2]}");
                    yield break;
                }
                yield return null;
            }
            throw new Exception("solo timeout "+phase+" attempts="+host.SingleAttempts);
        }
        void CheckSpeech(){
            var codec=new SpeechCodec();
            var stream=new SpeechBuffer();
            var input=new float[SpeechCodec.Samples];var output=new float[input.Length];
            var frames=new byte[12][];
            // Synthetic multiband test signal. Invert two deliveries and lose one.
            for(int f=0;f<frames.Length;f++){
                for(int j=0;j<input.Length;j++){
                    double t=(j+f*input.Length)/(double)SpeechCodec.Rate;
                    input[j]=(float)(.23*Math.Sin(2*Math.PI*500*t)+.1*Math.Sin(2*Math.PI*10000*t));
                }
                frames[f]=codec.Encode(input,false);
            }
            int played=0;double end=0,low=0,high=0;
            for(int tick=0;tick<100;tick++){
                double now=.005*tick;
                int frame=tick/4;
                if(tick%4==0 && frame<frames.Length && frame!=7)
                    stream.Push(frames[frame==3?4:frame==4?3:frame],now);
                while(stream.Pull(now,output,out double start)){
                    if(played!=0 && Math.Abs(start-end-.02)>.00001)throw new Exception("playout gap");
                    if(played==5){
                        double Band(int freq){
                            double a=0,b=0;
                            for(int j=0;j<output.Length;j++){
                                double phase=2*Math.PI*j*freq/SpeechCodec.Rate;
                                a+=output[j]*Math.Cos(phase);b+=output[j]*Math.Sin(phase);
                            }
                            return 2*Math.Sqrt(a*a+b*b)/output.Length;
                        }
                        low=Band(500);high=Band(10000);
                    }
                    played++;end=start;
                }
            }
            Debug.Log($"STAR_AUDIO frames={played} 500Hz={low:F3} 10kHz={high:F3} bytes={frames[0].Length}");
            if(played!=12 || low<.1 || high<.02)throw new Exception("voice continuity or bandwidth");
        }
        IEnumerator StarTraffic(RoomRelay[] rooms){
            CheckSpeech();
            var host=rooms[0]=new RoomRelay(null,null,MatchEndpoint,true,true);
            float deadline=Time.realtimeSinceStartup+65;
            int count=1;bool sorted=false;
            var joined=new bool[4];
            var ready=new bool[4];
            var rx=new int[4];var tx=new int[4];
            int sent=0,voice=0,phase=0;
            int[] heard=new int[4];
            var voiceOut=new SpeechCodec();var groupOut=new SpeechCodec();
            var decoded=new float[SpeechCodec.Samples];
            var voiceIn=new SpeechCodec();
            var speech=new float[SpeechCodec.Samples];
            for(int j=0;j<speech.Length;j++)speech[j]=(float)Math.Sin(.22*j)*.1f;
            float next=0,switched=0;
            while(Time.realtimeSinceStartup<deadline){
                float now=Time.realtimeSinceStartup;
                for(int i=0;i<count;i++){
                    var room=rooms[i];room.TickPeer();
                    if(room.Closed)throw new Exception("STAR_CLOSED "+i+" "+room.Failure);
                    if(room.Registered && !joined[i]){
                        joined[i]=true;
                        room.Send(KitPacket.Encode("ABCD".Substring(i,1),0,0,0,0,0,0,0,true));
                    }
                    if(room.Roster!=null && room.Roster[3]==4 && !ready[i]){
                        ready[i]=true;room.Send(new byte[]{6});
                    }
                    byte[] data;
                    while((data=room.Receive())!=null){
                        if(VoiceFrame.IsVoice(data)){
                            if(data[2]==0){
                                if(i!=0 || data[3]!=1)throw new Exception("voice isolation");
                                if(voiceIn.Decode(data,decoded))voice++;
                            }else{
                                if(i==3 || data[3]!=3)throw new Exception("room voice source");
                                heard[i]++;
                            }
                            continue;
                        }
                        int seat=i==0?data[0]:i;
                        int seq=BitConverter.ToInt32(data,i==0?1:0);
                        if(seq!=(i==0?++rx[seat]:++tx[seat]))throw new Exception("sequence "+seat+" "+seq);
                    }
                }
                if(count<4 && host.Roster!=null && host.Roster[3]==count)
                    rooms[count++]=new RoomRelay(host.Invite,null,MatchEndpoint,true,true);
                if(count<4 || !Array.TrueForAll(rooms,r=>r.Ready)){yield return null;continue;}
                if(!sorted){
                    Array.Sort(rooms,(a,b)=>a.Seat.CompareTo(b.Seat));
                    Debug.Log("STAR_HOST creatorSeat="+host.Seat);
                    host=rooms[0];sorted=true;
                }
                bool all=true;
                for(int i=1;i<4;i++)all&=host.DirectTo(i) && rooms[i].DirectTo(0);
                if(phase!=2 && phase!=4 && now>=next){
                    next=now+.017f;
                    var input=new byte[51];var snapshot=new byte[900];
                    var bytes=BitConverter.GetBytes(++sent);
                    Buffer.BlockCopy(bytes,0,input,0,4);Buffer.BlockCopy(bytes,0,snapshot,0,4);
                    for(int i=1;i<4;i++){host.SendTo(i,snapshot);rooms[i].Send(input);}
                    if(all && sent%4==0)rooms[1].Send(voiceOut.Encode(speech,false));
                    if(phase==1 && sent%3==0)rooms[3].Send(groupOut.Encode(speech,true));
                }
                if(phase==0 && all && voice>=4 && sent>60){
                    Debug.Log($"STAR_DIRECT rtt={host.RoundTrip(1)},{host.RoundTrip(2)},{host.RoundTrip(3)} frames={sent} voice={voice}");
                    host.TestLeg(2).Blocked=rooms[2].TestLeg(0).Blocked=true;
                    host.InterruptLeg(2);phase=1;switched=now;
                }
                if(phase==1 && now-switched>2 && !rooms[2].DirectTo(0) && host.RoundTrip(2)>0){
                    if(!host.DirectTo(1) || !host.DirectTo(3) || rx[2]<sent-40 || tx[2]<sent-40)
                        throw new Exception("independent fallback");
                    phase=2;
                }
                if(phase==2 && tx[1]==sent && tx[2]==sent && tx[3]==sent && rx[1]==sent && rx[2]==sent && rx[3]==sent){
                    if(heard[0]==0 || heard[1]==0 || heard[2]==0)throw new Exception("room fanout");
                    Debug.Log($"STAR_VOICE host={heard[0]} direct={heard[1]} relay={heard[2]}");
                    Debug.Log($"STAR_PASS delta={host.Traffic(2)} rtt={host.RoundTrip(1)},{host.RoundTrip(2)},{host.RoundTrip(3)} received={rx[2]}/{tx[2]} sent={sent}");
                    phase=3;
                }
                if(phase==3){
                    if(!host.DirectTo(1) || !host.DirectTo(3))throw new Exception("unrelated leg interrupted");
                    if(host.TestLeg(2).Attempts>=5 && rooms[2].TestLeg(0).Attempts>=5)
                        host.TestLeg(2).Blocked=rooms[2].TestLeg(0).Blocked=false;
                    if(all){
                        if(host.TestLeg(2).Attempts<6)throw new Exception("blocked ICE succeeded");
                        phase=4;
                    }
                }
                if(phase==4 && tx[2]==sent && rx[2]==sent){
                    Debug.Log($"STAR_RESTORED attempts={host.TestLeg(2).Attempts} rtt={host.RoundTrip(2)} sent={sent}");
                    yield break;
                }
                yield return null;
            }
            throw new Exception("STAR_TIMEOUT phase="+phase+" sent="+sent+" voice="+voice);
        }
    }
}

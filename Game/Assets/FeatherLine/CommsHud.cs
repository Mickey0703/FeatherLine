using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        readonly int[] lastPing=new int[4],swingMs=new int[4];
        float warnUntil;
        void Wave(float x,float y,float level,Color color){
            for(int j=0;j<5;j++){
                float amp=quiet?.72f:.58f+.42f*Mathf.Sin(NowUI*19+j*1.7f);
                float h=3+Mathf.Min(1,level*2.1f)*(18-Mathf.Abs(2-j)*5)*amp;
                Fill(x+4*j,y-h*.5f,2,h,color);
            }
        }
        string TalkName(int id){
            if(Squad==null)return FriendTag;
            if(page==Page.Room){
                var r=Squad.Roster;
                for(int i=0;i<r[3];i++)if(r[4+11*i]==id)return PlayerAt(i)?.tag??"";
                return "";
            }
            return players[id==Squad.Seat?0:id==(Squad.Seat^1)?1:2+(id&1)].tag;
        }
        void NetworkRow(float right,float y,int id,string name,int ms,string mode){
            bool detail=media[12]!=0;
            if(ms!=lastPing[id]){
                swingMs[id]=ms>0 && lastPing[id]>0?Mathf.Abs(ms-lastPing[id]):0;
                if(lastPing[id]>0 && (ms<=0 || swingMs[id]>=45))warnUntil=NowUI+1.6f;
                lastPing[id]=ms;
            }
            Color tint=ms<0?Frost:ms>100?Coral:Ice;
            float left=right-(name==""?0:114)-(detail?206:148);
            Fill(left,y,right-left,27,Alpha(Night,.77f));
            if(name!="")Type(left+9,y,108,27,name,16,compactNameFont,Ivory);
            float v=right-(detail?206:148);
            int bars=ms<=0?0:ms<=60?3:ms<=110?2:1;
            for(int i=0;i<3;i++)Fill(v+10+i*5,y+19-4*(i+1),3,4*(i+1),i<bars?tint:Hairline);
            Type(v+31,y,44,27,mode,15,mode=="P2P"?latinFont:menuFont,Frost);
            Type(v+68,y,69,27,ms<0?"-- ms":ms+" ms",15,numberFont,tint,TextAnchor.MiddleRight);
            if(detail)Type(v+138,y,58,27,ms<0?"--":"Δ"+swingMs[id],13,numberFont,Frost,TextAnchor.MiddleCenter);
        }
        void VoiceHud(float w){
            float right=w-28,y=31;
            if(page!=Page.Room && media[11]!=0){
                if(Squad!=null){
                    for(int i=link.Host?1:0;i<(link.Host?4:1);i++){
                        NetworkRow(right,y,i,link.Host?players[i].tag:"比赛主机",Squad.RoundTrip(i),Squad.DirectTo(i)?"P2P":"中继");
                        y+=28;
                    }
                }else{
                    NetworkRow(right,y,0,"",Transport.Rtt,ViaRelay?"中继":link is RoomRelay r && r.P2P?"P2P":"直连");y+=28;
                }
            }
            bool issue=NowUI<micWarning,speaking=mic && micLevel>.022f;
            float x=right-178;
            Fill(x,y,178,36,Alpha(Night,.84f));
            Color tint=issue?Coral:speaking?Wire:mic?Ivory:Frost;
            Art(marks[issue?28:mic?23:24],x+8,y+6,24,24,tint);
            if(speaking)Wave(x+34,y+18,micLevel,Wire);
            Fill(x+59,y+10,1,16,Hairline);
            Art(marks[roomVoice && Squad!=null?25:26],x+68,y+8,20,20,Ice);
            Type(x+93,y,44,36,Squad==null?"双人":roomVoice?"全房":"队内",15,menuFont,Ivory);
            Art(marks[voiceMuted?27:9],right-33,y+7,22,22,voiceMuted?Frost:Ivory);
            y+=40;
            string notice=issue?"请检查麦克风权限或设备":NowUI<feedbackUntil?voiceNotice:
                media[11]==1 && NowUI<warnUntil?"网络波动":"";
            if(notice!=""){
                bool warning=issue || notice=="网络波动";
                CourtCue(right,y,notice,warning?Coral:Ice,warning,true);
                y+=warning?50:40;
            }
            if(voiceMuted)return;
            for(int i=0;i<4;i++)if(talkUntil[i]>NowUI){
                var name=TalkName(i);if(name=="")continue;
                Fill(right-153,y,153,27,Alpha(Night,.7f));
                Wave(right-143,y+13,talkLevel[i],Ice);
                Type(right-116,y,105,27,name,17,compactNameFont,Ice,TextAnchor.MiddleRight);
                y+=29;
            }
        }
    }
}

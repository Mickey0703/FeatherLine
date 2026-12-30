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
        void RoomVoiceHelp(float x,float y){
            bool four=Squad!=null || link==null && fourRoom && !localRoom;
            bool live=Squad?.Roster!=null;
            string heading=live?"房间语音":four?"入房后语音":"对战中语音";
            Fill(x,y+524,704,45,Alpha(Night,.9f));
            Type(x+24,y+524,123,45,heading,16,menuFont,Ice);
            string controls=!live?"T  开关麦克风":micEnabled?"T  关闭麦克风":"T  开启麦克风";
            if(four)controls+="     Y  切换频道";
            controls+=live && voiceMuted?"     N  恢复收听":"     N  关闭收听";
            Keys(x+138,y+524,540,45,controls,16,ui,Ivory,TextAnchor.MiddleRight);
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
            bool four=Squad!=null;
            float width=four?252:224,x=right-width;
            Fill(x,y,width,36,Alpha(Night,.88f));
            Color tint=issue?Coral:speaking?Wire:mic?Ivory:Frost;
            void Cap(float left,string key){
                Art(KeyShape(8,0),left,y+8,20,20,Frost);
                Type(left,y+7,20,21,key,13,latinFont,Ivory,TextAnchor.MiddleCenter);
            }
            Cap(x+8,"T");
            Art(marks[issue?28:mic?23:24],x+32,y+6,24,24,tint);
            if(speaking)Wave(x+58,y+18,micLevel,Wire);
            Fill(x+83,y+10,1,16,Hairline);
            float channel=x+92;
            if(four){Cap(channel,"Y");channel+=26;}
            Art(marks[roomVoice && four?25:26],channel,y+8,20,20,Ice);
            Type(channel+24,y,42,36,!four?"双人":roomVoice?"全房":"队内",15,menuFont,Ivory);
            Fill(right-64,y+10,1,16,Hairline);
            Cap(right-56,"N");
            Art(marks[voiceMuted?27:9],right-31,y+7,22,22,voiceMuted?Frost:Ivory);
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

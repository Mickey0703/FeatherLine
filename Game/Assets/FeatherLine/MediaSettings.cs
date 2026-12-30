using System;
using System.Collections;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        float crowdGain=.61f;
        readonly int[] media={10,10,10,10,10,0,10,0,0,0,0,1,0,1,0,
            1,1,1,1,1,1,1,1,1,1,1,1,1};
        readonly string[] mediaHints={
            "调整菜单和比赛中的音乐音量。","调整场馆内观众的掌声和欢呼声。","调整击球、落地和球场脚步声。",
            "调整裁判提醒和判罚播报的音量。","调整其他玩家的声音，不影响你的麦克风。",
            "选择语音聊天使用的输入设备。切换音频页会刷新设备列表。","调节发送给其他玩家的音量。建议先测试，避免声音失真。",
            "按确认键开始或停止测试。测试声音只用于显示本机输入电平。","减弱低频噪声和说话间隙的背景声。环境安静时可关闭。",
            "双打进入房间时使用的频道。按 Y 可随时切换。","默认关闭。开启后，进入好友比赛或双打等待室时会自动打开麦克风。",
            "在比赛右上角显示到对端的实际往返时间。","显示连接方式、延迟变化和网络波动提示。",
            "优先尝试直连，失败时使用中继并持续重试。关闭后使用中继。仅对新建或新加入的房间生效。",
            "检测本机到中继的往返时间。比赛延迟还包括对方的网络耗时。"
        };
        string[] microphones=Array.Empty<string>();
        string inputDevice;
        bool testMic,checkingRoute;
        string routeResult="开始检测";
        int MediaCount(int id)=>id<=40?11:id==41?microphones.Length+1:id==42?21:id==43 || id==50?1:2;
        void ReadMedia(){
            for(int i=0;i<media.Length;i++)if(i!=5 && i!=7 && i!=14)
                media[i]=Mathf.Clamp(PlayerPrefs.GetInt(pref+"media."+i,media[i]),0,MediaCount(i+36)-1);
            inputDevice=PlayerPrefs.GetString(pref+"micName","");
            if(inputDevice=="")inputDevice=null;
        }
        void ListMics(){
            microphones=Microphone.devices;
            media[5]=Array.IndexOf(microphones,inputDevice)+1;
            if(media[5]==0)inputDevice=null;
        }
        string MediaLabel(int id){
            int value=media[id-36];
            if(id<=40 || id==42)return value*10+"%";
            if(id==41)return inputDevice==null?"系统默认":inputDevice.Length>22?inputDevice.Substring(0,21)+"…":inputDevice;
            if(id==43)return testMic?"停止测试":"开始测试";
            if(id==45)return value==0?"队内":"全房";
            if(id==50)return checkingRoute?"检测中…":routeResult;
            return value==1?"开启":"关闭";
        }
        static bool MicRow(int id)=>id>=41 && id<=43;
        void ChangeMedia(int id,int delta){
            if(id==43){
                if(testMic)StopMicTest();else{testMic=true;EnableMic();}
                return;
            }
            if(id!=42)StopMicTest();
            if(id==50){if(!checkingRoute)StartCoroutine(CheckRoute());return;}
            int count=MediaCount(id),i=id-36;
            media[i]=(media[i]+delta+count)%count;changedAt=NowUI;
            if(id==41){
                inputDevice=media[i]==0?null:microphones[media[i]-1];
                PlayerPrefs.SetString(pref+"micName",inputDevice??"");
            }else PlayerPrefs.SetInt(pref+"media."+i,media[i]);
            PlayerPrefs.Save();
        }
        void StopMicTest(){
            if(!testMic)return;
            testMic=false;ReleaseMic();
        }
        IEnumerator CheckRoute(){
            checkingRoute=true;
            float until=NowUI+10,next=0;int sum=0,n=0;long last=0;
            using(var room=new RoomRelay(null,null,MatchEndpoint,four:true)){
                while(!room.Closed && NowUI<until && n<4){
                    if(room.Registered && NowUI>=next){
                        if(room.LastEcho!=last && room.Rtt>0){last=room.LastEcho;sum+=room.Rtt;n++;}
                        room.Probe();next=NowUI+.65f;
                    }
                    yield return null;
                }
            }
            routeResult=n==0?"未连接，按 Enter 重试":Mathf.RoundToInt(sum/(float)n)+" ms";
            checkingRoute=false;
        }
    }
}

using System;
using System.Collections;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class RoomRelay {
        // Local UI fixture, never opens a socket or requests microphone access.
        internal RoomRelay(bool pairs){
            Host=true;Invite="059461";Four=pairs;Registered=true;
            if(!pairs)return;
            Roster=new byte[48];Roster[0]=11;Roster[2]=3;Roster[3]=2;
            for(int i=0;i<2;i++){
                Roster[4+11*i]=(byte)i;
                Buffer.BlockCopy(KitPacket.Encode(i==0?"WU":"WANG",0,0,i,0,0,0,0,true),0,Roster,6+11*i,9);
            }
        }
    }
    public sealed partial class CourtView {
        IEnumerator RoomUIProbe(){
            quiet=true;newsOpen=false;
            while(!menuRendered)yield return null;
            yield return new WaitForSecondsRealtime(.5f);
            Open(Page.Room);
            bool valid=true;
            foreach(string scene in new[]{"Create","Digits","Singles","Doubles","Court","PairCourt"}){
                if(scene=="Digits"){typingCode=true;digits="059461";}
                if(scene=="Singles"){typingCode=false;link=new RoomRelay(false);}
                if(scene=="Doubles"){CloseLink();link=new RoomRelay(true);selected=3;roomVoice=true;}
                if(scene=="Court"){
                    CloseLink();Begin(true);link=new RoomRelay(false){Ready=true};
                    remoteCard=new PlayerCard{tag="LIN"};duel.Show=Segment.Live;
                }
                if(scene=="PairCourt"){
                    CloseLink();remoteCard=null;link=new RoomRelay(true){Ready=true};
                    Squad.Roster[0]=12;Squad.Roster[3]=4;
                    for(int i=2;i<4;i++){
                        Squad.Roster[4+11*i]=(byte)i;
                        Buffer.BlockCopy(KitPacket.Encode(i==2?"LI":"SONG",0,0,i,0,0,0,0,true),0,Squad.Roster,6+11*i,9);
                    }
                    LoadTeam();Begin(true);duel.FriendMatch(1);DressTeam();duel.Show=Segment.Live;
                }
                yield return null;
                yield return new WaitForEndOfFrame();
                bool code=scene=="Create" || scene=="Court" || scene=="PairCourt";
                bool t=false,y=false,n=false;
                for(int i=0;i<itemCount;i++){
                    if(!(items[i] is UnityEngine.UI.Text text))continue;
                    if(text.text=="059 461")code=text.font==latinFont;
                    if(text.text=="T")t=true;
                    if(text.text=="Y")y=true;
                    if(text.text=="N")n=true;
                }
                if(scene=="PairCourt")valid&=HasCaption(PlayerTag+" / WANG") && HasCaption("LI / SONG");
                valid&=code && t && n && y==(scene=="Doubles" || scene=="PairCourt");
                Debug.Log($"ROOM_UI {scene} font={code} T={t} Y={y} N={n}");
                SaveOptionsScreen("Room"+scene);
            }
            Application.Quit(valid?0:9);
        }
    }
}

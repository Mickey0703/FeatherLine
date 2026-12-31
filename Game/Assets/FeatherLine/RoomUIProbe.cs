using System;
using System.Collections;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class RoomRelay {
        // Local UI fixture, never opens a socket or requests microphone access.
        internal RoomRelay(bool pairs,bool host=true){
            Host=host;Invite="059461";Four=pairs;Registered=true;
            if(!pairs)return;
            Roster=new byte[48];Roster[0]=11;Roster[2]=3;Roster[3]=2;
            for(int i=0;i<2;i++){
                Roster[4+11*i]=(byte)i;
                Buffer.BlockCopy(KitPacket.Encode(i==0?"WU":"WANG",0,0,i,0,0,0,0,true),0,Roster,6+11*i,9);
            }
        }
    }
    public sealed partial class CourtView {
        void VerifyShirts(){
            var cards=new[]{new PlayerCard(),new PlayerCard(),new PlayerCard(),new PlayerCard()};
            for(int code=0;code<256;code++){
                for(int i=0;i<4;i++)cards[i].kit=(code>>(2*i))&3;
                bool clash=false;
                for(int i=0;i<2;i++)for(int j=2;j<4;j++)clash|=Clash(cards[i].kit,cards[j].kit);
                PairColours(cards);
                for(int i=0;i<2;i++)for(int j=2;j<4;j++)
                    if(Clash(cards[i].kit,cards[j].kit))throw new Exception("kit collision");
                for(int i=0;i<4;i++){
                    int expected=clash?cards[i^1].kit:(code>>(2*i))&3;
                    if(cards[i].kit!=expected)throw new Exception("team colours");
                }
            }
            Debug.Log("PAIR_KITS_PASS 256");
        }
        IEnumerator RoomUIProbe(){
            VerifyShirts();
            quiet=true;newsOpen=false;
            while(!menuRendered)yield return null;
            yield return new WaitForSecondsRealtime(.5f);
            Open(Page.Room);
            bool valid=true;
            foreach(string scene in new[]{"Create","Digits","Singles","Doubles","Court","PairCourt"}){
                if(scene=="Digits"){typingCode=true;digits="059461";}
                if(scene=="Singles"){typingCode=false;link=new RoomRelay(false);}
                if(scene=="Doubles"){CloseLink();link=new RoomRelay(true);selected=2;roomVoice=true;}
                if(scene=="Court"){
                    CloseLink();Begin(true);link=new RoomRelay(false){Ready=true};
                    int original=Look.kit;
                    var hostLink=link;var guestLink=new RoomRelay(false,false);
                    for(int i=0;i<4;i++)for(int j=0;j<4;j++){
                        link=hostLink;requestedKit=i;
                        var guest=new PlayerCard{kit=j};SinglesColours(guest);
                        int hostColour=Look.kit;
                        link=guestLink;requestedKit=j;
                        var host=new PlayerCard{kit=i};SinglesColours(host);
                        if(Clash(Look.kit,host.kit) || hostColour!=host.kit || guest.kit!=Look.kit ||
                           (!Clash(i,j) && Look.kit!=j))throw new Exception("singles colours");
                    }
                    link=hostLink;requestedKit=original;
                    Debug.Log("SINGLES_KITS_PASS 16");
                    remoteCard=new PlayerCard{tag="LIN",kit=requestedKit};
                    SinglesColours(remoteCard);opponent.Dress(remoteCard);
                    if(Clash(Look.kit,remoteCard.kit) || !human.Wears(Look) || !opponent.Wears(remoteCard))throw new Exception("singles clash");
                    duel.Show=Segment.Live;
                }
                if(scene=="PairCourt"){
                    CloseLink();remoteCard=null;link=new RoomRelay(true){Ready=true};
                    Squad.Roster[0]=12;Squad.Roster[3]=4;
                    for(int i=2;i<4;i++){
                        Squad.Roster[4+11*i]=(byte)i;
                        Buffer.BlockCopy(KitPacket.Encode(i==2?"LI":"SONG",0,0,i,0,0,0,0,true),0,Squad.Roster,6+11*i,9);
                    }
                    for(byte seat=0;seat<4;seat++){
                        Squad.Roster[1]=seat;LoadTeam();
                        // Blue/red against green/violet retains blue and green.
                        if(players[0].kit!=(seat<2?0:2) || players[2].kit!=(seat<2?2:0))throw new Exception("seat colours");
                    }
                    Squad.Roster[1]=0;
                    LoadTeam();Begin(true);duel.FriendMatch(1);DressTeam();duel.Show=Segment.Live;
                    if(!human.Wears(players[0]) || !partnerFigure.Wears(players[1]) ||
                       !opponent.Wears(players[2]) || !rivalFigure.Wears(players[3]))throw new Exception("kit rendering");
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

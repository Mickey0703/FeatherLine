using System;
using System.Collections;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        bool visualCheck;
        IEnumerator InspectInterface(){
            var clients=new RoomRelay[4];
            var steps=Array.IndexOf(Environment.GetCommandLineArgs(),"--score-ui-check")>=0?InspectScores():
                Array.IndexOf(Environment.GetCommandLineArgs(),"--cue-check")>=0?InspectCues():InspectPages(clients);
            int exit=0;
            for(;;){
                try{if(!steps.MoveNext())break;}
                catch(Exception e){Debug.LogException(e);exit=8;break;}
                yield return steps.Current;
            }
            link=null;
            foreach(var client in clients){client?.ReleasePeer();client?.Dispose();}
            Application.Quit(exit);
        }
        IEnumerator InspectScores(){
            quiet=true;instantKeys=true;speedReadout=true;
            if(!scoreFont || !scoreFont.HasCharacter('8'))throw new Exception("D-DIN unavailable");
            for(int i=0;i<8;i++)yield return null;
            foreach(bool four in new[]{false,true}){
                Open(Page.Home);SelectItem(0);SelectItem(four?2:0);
                duel.Show=Segment.Live;
                if(duel.Toss==TossPhase.Done)duel.BeginToss(true);
                duel.Choose(duel.HomeChooses,duel.HomeChooses?TossChoice.Serve:TossChoice.Receive);
                duel.Choose(duel.HomeChooses,TossChoice.EndA);
                if(four){
                    duel.Games.Add(new Singles.GameScore(15,12));duel.Games.Add(new Singles.GameScore(13,15));
                    duel.CallA=DelayCall.Yellow;
                }
                duel.Score.Restore(12,10,four?1:0,four?1:0,!four,false,false);
                Present(true);
                yield return new WaitForSecondsRealtime(.65f);
                yield return new WaitForEndOfFrame();
                SaveOptionsScreen(four?"ScoreDoubles":"ScoreSingles");
                if(!four){
                    Hit(Shot.Clear);Present(true);
                    lastSpeed=388;speedHome=true;speedName=PlayerTag;speedAt=NowUI;
                    yield return new WaitForEndOfFrame();SaveOptionsScreen("ScoreSpeed");
                }
            }
            Debug.Log("SCORE_UI_PASS "+scoreFont.name);
        }
        IEnumerator InspectCues(){
            quiet=true;instantKeys=true;assists=true;
            for(int i=0;i<8;i++)yield return null;
            Open(Page.Settings);SwitchTab(5);selected=4;Lobby();
            yield return new WaitForSecondsRealtime(.7f);
            yield return new WaitForEndOfFrame();SaveOptionsScreen("CueBody");
            foreach(bool four in new[]{false,true}){
                Open(Page.Home);SelectItem(0);SelectItem(four?2:0);
                duel.Show=Segment.Live;
                if(duel.Toss==TossPhase.Done)duel.BeginToss(true);
                duel.Choose(duel.HomeChooses,duel.HomeChooses?TossChoice.Serve:TossChoice.Receive);
                duel.Choose(duel.HomeChooses,TossChoice.EndA);
                aimMode=2;exact=new Vector2(1.6f,4.5f);
                hints[2]=true;Present(true);
                yield return new WaitForSecondsRealtime(.55f);
                yield return new WaitForEndOfFrame();
                if(!HasCaption("发球区外"))throw new Exception("missing serve warning");
                SaveOptionsScreen(four?"CueDoubles":"CueServe");
                hints[2]=false;PaintUI();
                if(HasCaption("发球区外"))throw new Exception("disabled hint");
                hints[2]=true;exact.x=-1.6f;PaintUI();
                if(HasCaption("发球区外"))throw new Exception("valid target");
                Hit(Shot.Clear);Present(true);PaintUI();
                if(HasCaption("发球区外") || HasCaption("偷后场"))throw new Exception("stale serve hint");
                if(!four){
                    var shot=Flight.Guided(Flight.Origin,Shot.Clear,2.76,5.4);
                    shot.Result=Verdict.Out;
                    duel.StartFlight(false,shot);
                    hints[5]=hints[6]=true;practice.Swing=.45;
                    Present(true);yield return new WaitForEndOfFrame();
                    if(!HasCaption("预计出界"))throw new Exception("out hint");
                    SaveOptionsScreen("CueOut");
                }
            }
            Debug.Log("CUE_CHECK_PASS singles doubles toggle valid served out");
        }
        IEnumerator InspectPages(RoomRelay[] clients){
            quiet=true;instantKeys=true;
            for(int i=0;i<8;i++)yield return null;
            Open(Page.Home);Lobby();yield return new WaitForSecondsRealtime(1f);
            yield return new WaitForEndOfFrame();SaveOptionsScreen("UIHome");
            Open(Page.Quick);selected=2;Lobby();yield return new WaitForEndOfFrame();SaveOptionsScreen("UIQuick");
            Open(Page.Settings);instantKeys=true;
            foreach(int t in new[]{0,1,2,3,4,5,6}){
                SwitchTab(t);Lobby();
                for(int i=0;i<CurrentRows.Length;i++){
                    int id=CurrentRows[i];
                    if(string.IsNullOrEmpty(SettingHint(id)) || string.IsNullOrEmpty(OptionValue(id)) ||
                        Choice(id)>=CountFor(id))throw new Exception("invalid setting "+id);
                }
                selected=t==0?3:t==1?3:t==2?2:t==3?9:t==4?8:t==5?5:3;
                if(t==5){
                    yield return CheckRoute();
                    Debug.Log("UI_ROUTE "+routeResult);
                }
                yield return null;yield return new WaitForEndOfFrame();SaveOptionsScreen("UISettings"+t);
            }
            Debug.Log("UI_SETTINGS_PASS");
            Open(Page.Home);ShowRoom();fourRoom=true;
            var host=clients[0]=new RoomRelay(null,null,MatchEndpoint,true,true);
            link=host;
            int count=1;
            float deadline=NowUI+35;var joined=new bool[4];
            bool sent=false;int team=0,all=0;
            while(NowUI<deadline){
                for(int i=0;i<count;i++){
                    var room=clients[i];room.TickPeer();
                    if(room.Closed)throw new Exception("lobby "+i+" "+room.Failure);
                    if(room.Registered && !joined[i]){
                        room.Send(KitPacket.Encode(new[]{"MICKY","CHEN","LI","SONG"}[i],0,0,i,0,0,0,0,true));joined[i]=true;
                    }
                    byte[] data;
                    while((data=room.Receive())!=null){
                        if(!VoiceFrame.IsVoice(data))continue;
                        if(data[2]==0){
                            if(i!=0 || data[3]!=1)throw new Exception("team privacy");team++;
                        }else{if(data[3]!=2 || i==2)throw new Exception("room privacy");all++;}
                        if(i==0)ReceiveVoice(data);
                    }
                }
                if(count<4 && host.Roster!=null && host.Roster[3]==count)
                    clients[count++]=new RoomRelay(host.Invite,null,MatchEndpoint,true,true);
                if(!sent && host.Roster!=null && host.Roster[3]==4 && PlayerAt(3)!=null){
                    var pcm=new float[SpeechCodec.Samples];var speech=new SpeechCodec();
                    for(int j=0;j<pcm.Length;j++)pcm[j]=.16f*Mathf.Sin(.2f*j);
                    clients[1].Send(speech.Encode(pcm,false));clients[2].Send(speech.Encode(pcm,true));sent=true;
                }
                if(team==1 && all==3)break;
                yield return null;
            }
            if(team!=1 || all!=3)throw new Exception("lobby voice "+team+"/"+all);
            Debug.Log("UI_LOBBY_VOICE_PASS");
            talkLevel[1]=.48f;talkUntil[1]=NowUI+2;
            yield return new WaitForEndOfFrame();SaveOptionsScreen("UILobby");
            for(int i=0;i<4;i++)clients[i].Send(new byte[]{6});
            while(!host.Ready && NowUI<deadline){
                foreach(var r in clients)r.TickPeer();
                yield return null;
            }
            if(!host.Ready)throw new Exception("teams");
            LoadTeam();Begin(true);duel.FriendMatch(1);DressTeam();
            duel.Show=Segment.Live;
            if(duel.Toss!=TossPhase.Done){duel.Choose(duel.HomeChooses,TossChoice.Serve);duel.Choose(duel.HomeChooses,TossChoice.EndA);}
            float settle=NowUI+3;
            while(NowUI<settle){
                foreach(var r in clients)r.TickPeer();
                Present(true);yield return null;
            }
            talkUntil[1]=talkUntil[2]=NowUI+2;talkLevel[1]=.32f;talkLevel[2]=.44f;
            yield return new WaitForEndOfFrame();SaveOptionsScreen("UIMatch");
            Debug.Log("UI_MATCH_PASS");
        }
    }
}

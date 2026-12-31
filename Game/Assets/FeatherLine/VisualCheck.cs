using System;
using System.Collections;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        bool visualCheck,inspectStats;
        IEnumerator InspectInterface(){
            var clients=new RoomRelay[4];
            bool fonts=Array.IndexOf(Environment.GetCommandLineArgs(),"--font-check")>=0;
            if(fonts){
                quiet=true;newsOpen=false;
                yield return new WaitForSecondsRealtime(.8f);
                toastUntil=NowUI+4;
                yield return new WaitForEndOfFrame();SaveOptionsScreen("MixedHome");
                Open(Page.Settings);SwitchTab(4);selected=6;
                yield return new WaitForSecondsRealtime(.4f);
                yield return new WaitForEndOfFrame();SaveOptionsScreen("MixedSettings");
                Open(Page.Home);Begin(true);duel.Show=Segment.Live;
            }
            var steps=fonts?InspectStatFonts():Array.IndexOf(Environment.GetCommandLineArgs(),"--studio130-check")>=0?InspectStudio130():
                Array.IndexOf(Environment.GetCommandLineArgs(),"--score-ui-check")>=0?InspectScores():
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
        IEnumerator InspectStatFonts(){
            duel.Score.Restore(15,11,2,0,true,false,false);
            duel.Games.Add(new Singles.GameScore(15,12));duel.Games.Add(new Singles.GameScore(15,11));
            inspectStats=true;
            yield return new WaitForSecondsRealtime(.55f);
            yield return new WaitForEndOfFrame();
            SaveOptionsScreen("StatFaces");
            bool title=false,score=false,won=false,athlete=false;
            for(int i=0;i<itemCount;i++){
                var t=items[i] as UnityEngine.UI.Text;
                if(t && t.text=="第 1 局")title=t.font==ui;
                if(t && t.text=="15")score=t.font==boardDigits;
                if(t && t.text.Trim()=="获胜")won=t.font==menuFont;
                if(t && t.text==HomeTeam)athlete=t.font==playerNameFont;
                if(t && !string.IsNullOrEmpty(t.text) && char.IsDigit(t.text[0]) && t.font!=(t.fontSize==Mathf.RoundToInt(28*unit)?boardDigits:latinFont))
                    throw new Exception("stat face "+t.text);
            }
            if(!title || !score || !won || !athlete || !latinFont || scoreFont!=latinFont || InterfaceFace("01",ui)!=latinFont || InterfaceFace("WU",playerNameFont)!=playerNameFont)
                throw new Exception($"font roles title={title} score={score} won={won} athlete={athlete}");
            Debug.Log("FONT_PASS title="+ui.name+" score="+boardDigits.name+" stats="+scoreFont.name+" label="+latinFont.name);
            inspectStats=false;
        }
        IEnumerator InspectStudio130(){
            quiet=true;instantKeys=true;newsOpen=false;
            for(int i=0;i<8;i++)yield return null;
            if(!theme.isPlaying || song!=Logo)throw new Exception("startup cue");
            for(int i=0;i<Tracks.Length;i++){
                if(i!=12 && Sound(Tracks[i].Replace(" ","")).length<150)throw new Exception(Tracks[i]);
                if(Choice(51+i)!=1 || string.IsNullOrEmpty(SettingHint(51+i)))throw new Exception("playlist");
            }
            for(int j=0;j<CueParent.Length;j++)if(Sound("Cut"+j).length<4)throw new Exception("cut");
            theme.time=6;yield return null;yield return null;
            int first=song;
            yield return new WaitForSecondsRealtime(.65f);
            if(first<0 || first>=Tracks.Length || !theme.isPlaying)throw new Exception("menu transition");
            yield return new WaitForEndOfFrame();SaveOptionsScreen("MusicHome");
            musicPaused=true;yield return null;yield return null;
            if(!theme.isPlaying || transport>=1 || transport<=0)throw new Exception("pause ramp");
            yield return new WaitForSecondsRealtime(.65f);
            if(theme.isPlaying || theme.volume!=0)throw new Exception("silent pause");
            musicPaused=false;yield return null;yield return null;
            if(!theme.isPlaying || transport>=1 || transport<=0)throw new Exception("resume ramp");
            yield return new WaitForSecondsRealtime(.8f);
            media[0]=0;yield return null;yield return null;
            if(musicGain<=0 || musicGain>=1)throw new Exception("volume ramp");
            media[0]=10;
            Open(Page.Quick);yield return null;yield return null;
            if(first!=song)throw new Exception("submenu restart");
            NextMenu(1,true);SwitchMusic(menuSong);
            yield return new WaitForSecondsRealtime(.35f);
            if(tails.Count==0 || theme.volume<=0 || tails[0].source.volume<=0)throw new Exception("overlap");
            Open(Page.Settings);SwitchTab(4);selected=6;Lobby();
            string device=inputDevice;
            foreach(int id in new[]{41,42,43}){
                ConfirmOption(id);
                if(!testMic || device!=inputDevice)throw new Exception("mic confirmation");
                ConfirmOption(id);
                if(testMic || device!=inputDevice)throw new Exception("mic stop");
            }
            yield return new WaitForSecondsRealtime(.45f);
            yield return new WaitForEndOfFrame();SaveOptionsScreen("AudioInput");
            if(song!=4)throw new Exception("settings music");
            selected=CurrentRows.Length-1;RevealOption();
            yield return new WaitForSecondsRealtime(.45f);
            yield return new WaitForEndOfFrame();SaveOptionsScreen("Playlist");
            Open(Page.Home);Begin(false);
            yield return new WaitForSecondsRealtime(.45f);
            if(song!=5 || !theme.isPlaying)throw new Exception("practice");
            Begin(true);duel.Show=Segment.Live;
            yield return new WaitForSecondsRealtime(.4f);
            if(theme.isPlaying || tails.Count!=0)throw new Exception("court should be silent");
            yield return InspectStatFonts();
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            overlay.enabled=false;
            eye.transform.position=new Vector3(-2.12f,2.43f,-1.28f);
            eye.transform.LookAt(new Vector3(-3.75f,2,0));eye.fieldOfView=41;
            yield return new WaitForEndOfFrame();SaveOptionsScreen("Official");
            Debug.Log("STUDIO130_PASS logo menu continuity mic playlist practice silence stats official");
        }
        IEnumerator InspectScores(){
            quiet=true;instantKeys=true;speedReadout=true;
            if(!scoreFont || !scoreFont.HasCharacter('8'))throw new Exception("Montserrat unavailable");
            for(int i=0;i<8;i++)yield return null;
            foreach(bool four in new[]{false,true}){
                Open(Page.Home);SelectItem(0);SelectItem(four?1:0);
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
                int scores=0;
                for(int j=0;j<itemCount;j++)
                    if(items[j] is UnityEngine.UI.Text t && t.font==boardDigits && (t.text=="10" || t.text=="12"))scores++;
                if(!boardDigits || boardDigits==latinFont || scores<2)throw new Exception("Main scoreboard font");
                if(!four){
                    Hit(Shot.Clear);Present(true);
                    lastSpeed=388;speedHome=true;speedName=PlayerTag;speedAt=NowUI;
                    yield return new WaitForEndOfFrame();SaveOptionsScreen("ScoreSpeed");
                }
            }
            Debug.Log("SCORE_UI_PASS board="+boardDigits.name+" data="+scoreFont.name);
        }
        IEnumerator InspectCues(){
            quiet=true;instantKeys=true;assists=true;
            for(int i=0;i<8;i++)yield return null;
            Open(Page.Settings);SwitchTab(5);selected=4;Lobby();
            yield return new WaitForSecondsRealtime(.7f);
            yield return new WaitForEndOfFrame();SaveOptionsScreen("CueBody");
            foreach(bool four in new[]{false,true}){
                Open(Page.Home);SelectItem(0);SelectItem(four?1:0);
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
            Open(Page.Quick);selected=1;Lobby();yield return new WaitForEndOfFrame();SaveOptionsScreen("UIQuick");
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

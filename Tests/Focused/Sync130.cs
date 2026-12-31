using System;
namespace FeatherLine {
    public sealed partial class Singles {
        static void Require(bool ok,string why){if(!ok)throw new Exception(why);}
        static int Global(int seat,int role){
            return role<2?seat^role:(seat<2?2:0)+role-2;
        }
        static void Main(){
            var match=new Singles();
            var hit=new V3(0,2.45,-3);
            Require(!match.CloseOut(match.Away,Scouting.Tour(1),hit,4,1,0),"ordinary point");
            match.Score.Restore(13,13,0,0,true,false,false);
            for(int i=0;i<16;i++){
                var card=Scouting.Tour(i);
                Require(match.CloseOut(match.Away,card,hit,4,1,0),"closing tactic");
            }
            Require(Placement.Smart(Shot.Clear,1,1).Z>6 &&
                Placement.Smart(Shot.Drop,-1,2,true).X< -2.5 &&
                Placement.Smart(Shot.Smash,1,3).X<1.3,"plan placement");
            Console.WriteLine("Pressure and placement PASS");
            foreach(var mode in new[]{Discipline.MensDoubles}){
                var release=new Singles(true,27,mode);release.FriendMatch(1);
                release.StartFlight(true,Flight.Guided(Flight.Origin,Shot.Clear,-1,5.7),release.Server);
                release.AcceptControls(release.Controls(1,0,true,false,false,null,0,0),1);
                var lateStop=release.Controls(0,0,false,true,true,Shot.Clear,1,5,null,1);
                release.StartFlight(false,Flight.Guided(Flight.Origin,Shot.Clear,1,5.3),release.Defender);
                release.AcceptControls(lateStop,1);
                Require(release.moveX[1]==0 && !release.running[1] && !release.Called &&
                    !release.Partner.Armed.HasValue && release.Partner.Jump>1,"late movement only");
                var peers=new Singles[4];
                var send=new SnapshotDelta[4];var recv=new SnapshotDelta[4];
                for(int i=1;i<4;i++){
                    peers[i]=new Singles(true,27,mode);peers[i].FriendMatch(1);
                    send[i]=new SnapshotDelta();recv[i]=new SnapshotDelta();
                }
                byte[] late=null;
                for(int round=1;round<=2;round++){
                    var host=new Singles(true,27,mode);host.FriendMatch(round);
                    Action mirror=delegate{
                        for(int i=1;i<4;i++){
                            var g=peers[i];var packet=host.Snapshot(i);
                            var frame=send[i].Encode(packet);
                            g.Mirror(recv[i].Decode(frame,frame!=packet));
                            if(round==1 && i==1)late=packet;
                            if(round==2 && i==1)g.Mirror(late);
                            Require(g.Round==round && g.State==host.State,"round");
                            Require(g.Score.A==(i<2?host.Score.A:host.Score.B) &&
                                    g.Score.B==(i<2?host.Score.B:host.Score.A),"score");
                            Require(Global(i,g.Seat(g.Server))==host.Seat(host.Server) &&
                                    Global(i,g.Seat(g.Receiver))==host.Seat(host.Receiver),"boxes");
                            if(host.State==RallyState.Play){
                                Require(Global(i,g.Seat(g.Hitter))==host.Seat(host.Hitter),"contact");
                                Require(Global(i,g.Seat(g.Defender))==host.Seat(host.Defender),"receiver");
                            }
                        }
                    };
                    while(!host.Score.Finished){
                        mirror();
                        bool a=host.Score.AServes;
                        host.StartFlight(a,Flight.Guided(Flight.Origin,Shot.Clear,-1,5.7),host.Server);
                        mirror();
                        for(int tick=0;tick<8;tick++)host.Step(0,0,false);
                        host.StartFlight(!a,Flight.Guided(Flight.Origin,Shot.Clear,1,5.4),host.Defender);
                        mirror();
                        host.StartFlight(a,Flight.Guided(Flight.Origin,Shot.Clear,0,5.3),host.Other(host.Server));
                        mirror();
                        // Switch service, reach deuce, play a deciding game and change ends.
                        int points=host.Score.A+host.Score.B;
                        bool win=points<28?points%2==0:host.Games.Count!=1;
                        if(a!=win){
                            host.StartFlight(!a,Flight.Guided(Flight.Origin,Shot.Clear,0,5.3),host.Other(host.Receiver));
                            mirror();
                        }
                        host.FinishPoint(host.Hitter.Path);mirror();
                        Require(host.WonA==win,"winner");
                        if(!host.Score.Finished)host.Continue();
                        Require(host.Points<=126,"no progress");
                    }
                    Require(host.Games.Count==3,"decider");
                    double home=0,partner=0;
                    for(int j=0;j<20;j++){home+=host.Film.PairTime[0,j];partner+=host.Film.PairTime[1,j];}
                    Require(home>0 && Math.Abs(home-partner)<.001,"paired time");
                    for(int i=1;i<4;i++){
                        peers[i].ReadyHome=true;
                        host.AcceptControls(peers[i].Controls(0,0,false,false,false,null,0,0),i);
                        Require(host.ReadyAway==(i==3),"rematch votes");
                    }
                }
                Console.WriteLine(mode+" sync and rematch PASS");
            }
        }
    }
}

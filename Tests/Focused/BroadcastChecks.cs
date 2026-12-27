using System;
using FeatherLine;
class BroadcastChecks {
    static void Check(bool ok,string what){if(!ok){Console.WriteLine("FAIL "+what);Environment.Exit(1);}}
    static void Main(){
        foreach(bool sync in new[]{false,true}){
            var defender=new Singles{SyncChances=sync,Rally=2};
            var viewer=new Singles();
            defender.FriendMatch(2);viewer.FriendMatch(2);
            defender.Away.Style=Variant.Block;defender.Away.Backhand=true;
            defender.Away.Stroke=Shot.Drop;defender.Away.Contact=new V3(-.45,1.35,-2.6);
            defender.Away.AimX=1;defender.Away.AimZ=1.6;
            defender.StartFlight(false,defender.Away.ReturnFlight());
            viewer.Mirror(defender.Snapshot());
            while(defender.State==RallyState.Play)defender.Step(0,0,false);
            viewer.Mirror(defender.Snapshot());
            var end=viewer.Film.At(viewer.Film.Duration);
            Check(end.A.Style==Variant.Block && end.A.Backhand,"last frame shot details");
            // A dropped play packet followed by a full resync must not lose or duplicate a point.
            var offline=new Singles();offline.FriendMatch(2);
            defender.RefreshFlight();
            offline.Mirror(defender.Snapshot());offline.Mirror(defender.Snapshot());
            Check(offline.Film.Total==1 && offline.Film.Current.a==0 && offline.Film.Current.b==0,"resync at end");
            var host=new Singles{SyncChances=sync};host.FriendMatch(1);
            var peer=new Singles();peer.FriendMatch(1);
            host.Show=Segment.Entrance;host.ShowTime=1.5f;peer.Mirror(host.Snapshot());
            Check(peer.Show==Segment.Entrance && peer.ShowTime==1.5f,"entrance");
            host.Show=Segment.Live;
            for(int game=0;game<2;game++){
                for(int point=0;point<15;point++){
                    host.Home.Stroke=Shot.Smash;host.Home.Contact=new V3(.3,2.63,-3);
                    host.Home.AttackRun=2;host.Away.X=2.3;
                    host.Rally=4;
                    var f=Flight.Guided(host.Home.Contact,Shot.Smash,2.3,4.2);
                    host.StartFlight(true,f);peer.Mirror(host.Snapshot());
                    Check(Singles.SmashSpeed(host.Home,f,false)==(int)Math.Round(f.Path[0].V.Norm*3.6),"radar");
                    Check(Singles.SmashSpeed(host.Home,f,true)==0,"serve");
                    while(host.State==RallyState.Play){
                        host.Step(1,0,false);
                        if(host.State==RallyState.Play)peer.Mirror(host.Snapshot());
                    }
                    host.RemoteX=1;host.RemoteSprint=true;
                    host.BeginHighlight();host.ShowTime=2;
                    peer.Mirror(host.Snapshot());peer.Mirror(host.Snapshot());
                    Check(host.ReplaySpan>0 && host.ReplaySpan<3.52 && peer.ReplaySpan==host.ReplaySpan,"short replay timing");
                    Check(peer.Film.Total==host.Points && peer.Film.Current.highlight && peer.Show==Segment.Replay,"highlight");
                    Check(peer.Film.Current.peak==host.Film.Current.peak && !peer.Film.Current.won,"remote point");
                    if(host.BreakSeconds>0 || host.State==RallyState.Final){
                        var a=host.AllStats.A;var b=peer.AllStats.B;
                        Check(a.Peak==b.Peak && b.Smashes==host.Points && b.Middle==host.Points && b.Metres>0 && b.Average==a.Average,"mirrored stats");
                        Check(peer.GameStats.Rallies==point+1 && peer.GameStats.Longest==5,"game totals");
                    }
                    host.Show=Segment.Live;
                    if(host.State!=RallyState.Final){host.Continue();Check(host.RemoteX==0 && !host.RemoteSprint,"clear previous rally movement");peer.Mirror(host.Snapshot());}
                }
            }
            host.Show=Segment.Award;peer.Mirror(host.Snapshot());
            for(int i=0;i<40;i++)Check(Math.Abs(peer.Film.PositionTime[i/20,i%20]-host.Film.PositionTime[1-i/20,i%20])<.001,"heat map");
            Check(peer.Show==Segment.Award && peer.AllStats.Rallies==30 && peer.Film.Highlight(-1,1)==0,"award");
            var next=new Singles();next.FriendMatch(2);peer.Mirror(next.Snapshot());
            Check(peer.Film.Total==0 && peer.AllStats.Rallies==0,"rematch");
        }
        foreach(bool net in new[]{true,false}){
            var s=new Singles{Rally=12};s.FriendMatch(1);
            s.Home.Contact=new V3(.5,1.4,-3);s.Home.Stroke=Shot.Smash;
            var f=net?Flight.Launch(s.Home.Contact,new V3(0,-2,18)):Flight.Guided(s.Home.Contact,Shot.Drop,2.85,1.3);
            s.StartFlight(true,f);
            while(s.State==RallyState.Play)s.Step(0,0,false);
            Check(!s.Film.Current.highlight && s.AllStats.A.Unforced==1 && s.AllStats.A.Smashes==0,"exclude errors and drives");
        }
        Console.WriteLine("BROADCAST_CORE_PASS");
    }
}

using System;
using FeatherLine;
class ServiceClockChecks {
    static void Check(bool ok,string label){if(!ok){Console.WriteLine("FAIL "+label);Environment.Exit(1);}}
    static Singles Open(bool host=true){
        var g=new Singles();g.FriendMatch(1);g.BeginToss(true);
        g.AdvanceClock(30);Check(g.CallA==DelayCall.None,"toss");
        g.Choose(true,host?TossChoice.Serve:TossChoice.Receive);g.Choose(false,TossChoice.EndA);
        return g;
    }
    static void Main(){
        var g=Open();var remote=new Singles();remote.FriendMatch(1);
        g.Show=Segment.Entrance;g.AdvanceClock(10);g.Show=Segment.Live;
        Check(g.ClockNumber==25,"entrance");
        g.AdvanceClock(24.9);Check(g.ClockNumber==1,"last second");
        g.AdvanceClock(.1);Check(g.CallA==DelayCall.Reminder && g.Points==0,"reminder");
        g.AdvanceClock(5);Check(g.CallA==DelayCall.Yellow && g.Points==0,"yellow");
        remote.Mirror(g.Snapshot());Check(remote.CallB==DelayCall.Yellow && remote.ClockNumber==5,"mirror yellow");
        Check(g.AdvanceClock(5) && g.Score.B==1 && !g.Score.AServes && g.Film.Total==0,"red");
        remote.Mirror(g.Snapshot());remote.Mirror(g.Snapshot());
        Check(remote.Score.A==1 && remote.CallB==DelayCall.Red && remote.Film.Total==0,"mirror red");
        g.Continue();g.AdvanceClock(25);Check(g.CallB==DelayCall.Reminder,"other side");
        remote.Mirror(g.Snapshot());g.AcceptControls(remote.Controls(0,0,false,true,false,null,0,0));
        g.AdvanceClock(60);Check(g.BothReady && g.Score.B==1,"space");
        g=Open(false);g.Step(1,0,false);
        g.RemoteHit(Shot.Clear,0,6);Check(g.ServerSet && g.State==RallyState.Serve,"moving");
        for(int i=0;i<21;i++)g.Step(0,0,false);
        Check(g.State==RallyState.Play,"stand still");
        g=Open(false);g.ConfirmServer(false);g.Step(1,0,false);g.AdvanceClock(25);
        Check(g.CallA==DelayCall.Reminder && g.CallB==DelayCall.None,"receiver");
        g=Open();g.AdvanceClock(25);g.Serve(ServeKind.High,new V3(-1,0,6));
        while(g.State==RallyState.Play)g.Step(0,0,false);
        g.AdvanceClock(1);g.Continue();g.AdvanceClock(24);
        Check(g.CallA==DelayCall.Yellow && g.Points==1,"repeat");
        var d=new Singles(true,7,Discipline.MensDoubles);
        for(int i=0;i<14;i++)d.Score.Point(true);
        d.CallB=DelayCall.Yellow;
        for(int i=0;i<15;i++){
            if(d.Score.AServes){d.ConfirmServer(true);d.ReceiverSet=false;}
            Check(d.AdvanceClock(25),"penalty "+i);
            if(d.Score.GameOver)break;
            d.Continue();
        }
        Check(d.Score.GamesA==1 && d.State==RallyState.BetweenGames,"game");
        d.Continue();Check(d.CallB==DelayCall.Red && d.Score.Swapped,"carry");
        Console.WriteLine("SERVICE_CLOCK_PASS");
    }
}

using System;
using FeatherLine;

// Script the winner to reach every deuce and cap, while using the real serve,
// scoring, state transitions and host/guest serialization.
static class DeciderChecks {
    static void Check(bool ok,string label){
        if(!ok){Console.WriteLine("FAIL "+label);Environment.Exit(1);}
    }
    static void Main(){
        foreach(bool pro in new[]{false,true}){
            var host=new Singles(true,31){SyncChances=true};
            var guest=new Singles(false,31);
            host.Home.Professional=pro;host.FriendMatch(1);guest.FriendMatch(1);
            for(int game=0;game<3;game++){
                for(int i=0;i<=40;i++){
                    var s=host.Score;
                    bool home=i==40?game!=1:i%2==0;
                    guest.Mirror(host.Snapshot());
                    Check(host.State==RallyState.Serve && guest.Score.AServes!=s.AServes,"serve");
                    Check(guest.Home.Professional==pro && guest.Away.Professional==pro,"mode");
                    Check(guest.Score.Swapped==s.Swapped && s.Swapped==(game==1 || game==2 && i>=15),"end change");
                    Check(s.Banner==guest.Score.Banner && (i!=40 || s.Banner=="DECIDING POINT"),"banner");
                    if(s.AServes)host.Input(Shot.Clear,0,6);
                    else host.AcceptControls(guest.Controls(0,0,false,false,false,Shot.Clear,0,6));
                    Check(host.State==RallyState.Play,"serve accepted");
                    guest.Mirror(host.Snapshot());
                    if(home!=s.AServes){
                        host.StartFlight(home,Flight.Guided(Flight.Origin,Shot.Clear,0,5.6));
                        guest.Mirror(host.Snapshot());
                    }
                    while(host.State==RallyState.Play)host.Step(0,0,false);
                    guest.Mirror(host.Snapshot());guest.Mirror(host.Snapshot());
                    Check(host.WonA==home && s.A==guest.Score.B && s.B==guest.Score.A,"score");
                    Check(guest.Film.Total==host.Points && guest.Film.Current.game==game+1,"replay index");
                    Check(guest.Score.ChancesA==s.ChancesB && guest.Score.ChancesB==s.ChancesA,"chances");
                    if(i==40)Check(s.ChancesA==8 && s.ChancesB==1,"both at cap");
                    if(!s.Finished)host.Continue();
                }
            }
            Check(host.State==RallyState.Final && guest.State==RallyState.Final && guest.AllStats.Rallies==123,"final");
            Check(host.Score.Conversion(true,true)=="2 / 24" && guest.Score.Conversion(true,true)=="1 / 3","match totals");
            Console.WriteLine("DECIDER_PASS professional="+pro+" points="+host.Points);
        }
    }
}

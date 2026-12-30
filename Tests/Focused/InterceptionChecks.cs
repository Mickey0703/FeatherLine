using System;
using FeatherLine;

static class InterceptionChecks {
    static void Assert(bool ok,string test){if(!ok)throw new Exception(test);}
    static Singles Incoming(Discipline mode,bool friends){
        var h=new Singles(true,17,mode);
        if(friends)h.FriendMatch(1);
        h.StartFlight(true,Flight.Guided(Flight.Origin,Shot.Clear,-1,5.7),h.Server);
        var wrong=h.Defender==h.Away?h.RivalPartner:h.Away;
        wrong.Request(Shot.Smash,0,4);
        Assert(!wrong.Armed.HasValue && !h.CallBall(h.Seat(wrong),true),"service order");
        h.StartFlight(false,Flight.Guided(Flight.Origin,Shot.Clear,0,5.4),h.Defender);
        var path=h.Home.Path;
        double t=path.Last.Time;
        while(t>0 && path.At(t).P.Y<1.45)t-=Practice.Tick;
        var b=path.At(t).P;
        h.Timer=t;
        for(int i=0;i<4;i++)h.Member(i).Time=t;
        h.Home.X=h.Partner.X=b.X;
        h.Home.Z=h.Partner.Z=b.Z-.29;
        return h;
    }
    static void Main(){
        foreach(var mode in new[]{Discipline.MensDoubles,Discipline.WomensDoubles,Discipline.Mixed}){
            for(int scenario=0;scenario<6;scenario++){
                var h=Incoming(mode,scenario!=4 && scenario!=5);
                var winner=scenario==0?(h.Defender==h.Home?h.Partner:h.Home):scenario==2 || scenario==5?h.Partner:h.Home;
                var other=winner==h.Home?h.Partner:h.Home;
                other.X+=scenario==3?.81:2.4;
                h.Input(Shot.Drop,.3,2);
                if(h.Friends){
                    var client=new Singles(true,17,mode);client.FriendMatch(1);client.Mirror(h.Snapshot(1));
                    h.AcceptControls(client.Controls(0,0,false,false,false,Shot.Clear,0,5),1);
                }
                if(scenario>0)Assert(h.CallBall(0,other==h.Home),"call");
                Assert(h.Defender==other,"assignment");
                int rally=h.Rally;h.Step(0,0,false);
                Assert(h.Hitter==winner && h.Rally==rally+1 && winner.Hits==1 && other.Hits==0,"contact "+scenario);
                Assert(!other.Armed.HasValue,"stale command");
            }
            Console.WriteLine(mode+" PASS");
        }
    }
}

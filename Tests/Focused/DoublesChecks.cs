using System;
using FeatherLine;

static class DoublesChecks {
    static void Expect(bool ok,string name){if(!ok){Console.WriteLine("FAIL "+name);Environment.Exit(1);}}
    static void Serves(){
        foreach(bool pairs in new[]{true,false})foreach(bool right in new[]{true,false}){
            var game=new Singles(true,1,pairs?Discipline.MensDoubles:Discipline.Standard);
            if(!right)game.Score.Point(true);
            double[] time=new double[4];
            foreach(ServeKind k in Enum.GetValues(typeof(ServeKind))){
                foreach(double lane in new[]{-1.0,0,1}){
                    var t=game.ServeTarget(k,lane,0,false);
                    var f=Flight.Serve(right,k,t,game.Width);
                    Expect(game.InServiceBox(f.Last.P) && f.Result==Verdict.In && f.Clearance>.018 &&
                        (f.Last.P+t*(-1)).Norm<.002,"serve "+k+" "+t.X+" "+t.Z+" clearance="+f.Clearance);
                    time[(int)k]=f.Last.Time;
                }
            }
            Expect(time[2]<time[3] && time[3]<time[1],"serve pace");
            double x=right?-game.Width:game.Width;
            Expect(game.InServiceBox(new V3(x,0,1.98)) && game.InServiceBox(new V3(x,0,game.ServiceEnd)) &&
                !game.InServiceBox(new V3(-x,0,4)) && !game.InServiceBox(new V3(x,0,game.ServiceEnd+.001)) &&
                !game.InServiceBox(new V3(x,0,1.979)),"box");
            Expect(game.InServiceBox(new V3(right?.02:-.02,0,4)),"centre line");
            var p=game.Home;p.Phase=Stage.Incoming;p.Contact=Flight.Origin;
            foreach(double target in new[]{2.8,3.05,3.051}){
                p.Request(Shot.Clear,target,6.65);p.Stroke=Shot.Clear;
                var f=p.ReturnFlight();
                Expect((f.Result==Verdict.In)==(target<=game.Width),"line "+target);
            }
        }
    }
    static void Friend(){
        foreach(bool first in new[]{true,false})foreach(TossChoice pick in Enum.GetValues(typeof(TossChoice))){
            var h=new Singles();var g=new Singles();h.FriendMatch(1);g.FriendMatch(1);h.BeginToss(first);
            for(int i=0;i<2;i++){
                g.Mirror(h.Snapshot());
                Expect(h.Toss==g.Toss && h.HomeChooses!=g.HomeChooses && h.Score.Swapped!=g.Score.Swapped,"mirror toss");
                TossChoice c=i==0?pick:h.Toss==TossPhase.End?TossChoice.EndA:TossChoice.Serve;
                Expect(!h.Choose(!h.HomeChooses,c),"out of turn");
                if(h.HomeChooses)h.Choose(true,c);
                else {
                    var msg=g.Controls(0,0,false,false,false,null,0,0,c);
                    h.AcceptControls(msg);h.AcceptControls(msg);
                }
            }
            g.Mirror(h.Snapshot());
            Expect(g.Toss==TossPhase.Done && h.Score.AServes!=g.Score.AServes && h.Score.Swapped!=g.Score.Swapped,"opening");
            h.AcceptControls(g.Controls(-1,1,false,false,false,null,0,0));
            for(int j=0;j<400;j++)h.Step(-1,1,false);
            Expect(h.Receiver.X>=.39 && h.Receiver.Z<=-2.29 && h.State==RallyState.Serve,"position");
            var t=h.ServeTarget(ServeKind.Flick,1,0,false);
            if(h.Serving)h.Serve(ServeKind.Flick,t);
            else h.AcceptControls(g.Controls(0,0,true,false,false,Shot.Smash,t.X,t.Z));
            g.Mirror(h.Snapshot());
            Expect(g.Service && g.LastA!=h.LastA && (g.Home.Path.Last.P+h.Home.Path.Last.P).Norm<.001,"guest serve");
            Expect(Math.Abs(h.Hitter.Path.Peak-Flight.Serve(true,ServeKind.Flick,t,h.Width).Peak)<.001,"flick");
        }
    }
    static void Pairs(){
        var d=new Singles(true,47,Discipline.MensDoubles);
        var servers=new[]{d.Home,d.Home,d.RivalPartner,d.Partner,d.Away,d.Home};
        var receivers=new[]{d.Away,d.RivalPartner,d.Home,d.Away,d.Partner,d.RivalPartner};
        bool[] winners={true,false,true,false,true,true};
        for(int i=0;i<servers.Length;i++){
            Expect(d.Server==servers[i] && d.Receiver==receivers[i],"order "+i);
            if(d.Serving)d.Serve(ServeKind.Low,d.ServeTarget(ServeKind.Low,0,0,false));
            while(d.State==RallyState.Serve)d.Step(0,0,false);
            Expect(d.Hitter==servers[i] && d.Defender==receivers[i],"assigned "+i);
            if(d.Receiver!=d.Home){d.Input(Shot.Clear,0,6);Expect(!d.Home.Armed.HasValue,"wrong receiver");}
            bool win=winners[i];
            d.Rally=1;
            d.StartFlight(win,Flight.Guided(Flight.Origin,Shot.Clear,2.88,6.6));
            d.Timer=d.Hitter.Path.Last.Time;
            d.Step(0,0,false);
            Expect(d.WonA==win && d.Points==i+1,"rally line");
            d.Continue();
        }
        for(int n=0;n<5;n++){
            var live=new Singles(n!=1,110+n,Discipline.MensDoubles){Difficulty=n};
            for(int tick=0;tick<300000 && !live.Score.Finished;tick++){
                if(live.BreakSeconds>0)live.SkipBreak();
                live.SpectateStep(n,0);
            }
            Expect(live.Score.Finished && live.Film.Total==live.Points && live.Longest>=3,"full doubles tier="+n+" points="+live.Points+" longest="+live.Longest);
            Expect(live.Home.Hits>0 && live.Partner.Hits>0 && live.Away.Hits>0 && live.RivalPartner.Hits>0,"four hitters");
            var frame=live.Film.PoseAt(0);
            Expect(frame.Partner!=null && frame.RivalPartner!=null && frame.Striker!=null,"film");
            Console.WriteLine("PAIRS tier="+n+" games="+string.Join(", ",live.Games.ToArray())+" longest="+live.Longest);
        }
    }
    static void Decider(){
        var d=new Singles(true,88,Discipline.MensDoubles);
        d.BeginToss(true);d.Choose(true,TossChoice.EndB);d.Choose(false,TossChoice.Receive);
        for(int game=0;game<3;game++){
            for(int i=0;i<=40;i++){
                var score=d.Score;
                Expect(score.Swapped==(game==0 || game==2 && i<15),"end change");
                Expect(score.ServeRight==((score.AServes?score.A:score.B)%2==0),"parity");
                if(i==0)Expect(d.Server==(game==2?d.Away:d.Home),"first server");
                if(i==40)Expect(score.Banner=="DECIDING POINT","cap");
                var server=d.Server;
                if(d.Serving)d.Serve(ServeKind.High,d.ServeTarget(ServeKind.High,0,0,false));
                while(d.State==RallyState.Serve)d.Step(0,0,false);
                bool home=i==40?game!=1:i%2==0;
                bool held=home==score.AServes;
                if(!held)d.StartFlight(home,Flight.Guided(Flight.Origin,Shot.Clear,2.9,6.5),d.Receiver);
                d.Timer=d.Hitter.Path.Last.Time;d.Step(0,0,false);
                Expect(d.WonA==home && d.Points==game*41+i+1,"decider point");
                if(held)Expect(d.Server==server,"keep serve");
                if(!score.Finished)d.Continue();
            }
        }
        Expect(d.State==RallyState.Final && d.AllStats.Rallies==123,"final");
        Console.WriteLine("PAIR_DECIDER_PASS 123 points");
    }
    static void Faults(){
        foreach(bool pairs in new[]{true,false}){
            foreach(var x in new[]{.02,.23,-1.0}){
                var g=new Singles(true,42,pairs?Discipline.MensDoubles:Discipline.Standard);
                g.BeginToss(true);g.Choose(true,TossChoice.Serve);g.Choose(false,TossChoice.EndA);
                g.Serve(ServeKind.High,new V3(x,0,x<0?6.12:5.3));
                g.Timer=g.Hitter.Path.Last.Time;g.Step(0,0,false);
                Expect(g.WonA==(x==.02 || x<0 && !pairs),"fault result");
                Expect(g.WonA || g.Reason==Finish.ServiceFault,"service fault");
            }
            var r=new Singles(true,71,pairs?Discipline.MensDoubles:Discipline.Standard);
            r.BeginToss(false);r.Choose(false,TossChoice.Serve);r.Choose(true,TossChoice.EndA);
            for(int i=0;i<210;i++)r.Step(1,-1,true);
            Expect(r.State==RallyState.Serve && r.Home.Z>=-r.ServiceEnd+.31 && r.Home.X<=r.Width-.39,"receive box");
            for(int i=0;i<60;i++)r.Step(0,0,false);
            Expect(r.Service && r.Defender==r.Home,"ai serve");
        }
    }
    static void Main(){Serves();Friend();Faults();Decider();Pairs();Console.WriteLine("DOUBLES_PASS");}
}

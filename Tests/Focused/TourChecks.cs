using System;
using FeatherLine;

static class TourChecks {
    static void Check(bool ok,string label){if(!ok){Console.WriteLine("FAIL "+label);Environment.Exit(1);}}
    static void Main(){
        // Shanghai locks its eight entrants before its first match. A season ends
        // after five 15-match draws and one 7-match draw.
        var season=WorldTour.Start("M","card",33,null);
        Check(season.Prepare(1) && !season.Prepare(1) && season.cash==150 && season.skill==1 && season.fatigue==20,"training once");
        season.streak[1]=int.MinValue;
        Check(!season.Valid(),"unsafe streak");
        season.streak[1]=0;
        season.skill=41;
        Check(!season.Valid(),"invalid skill");
        season.skill=1;
        int rival=season.Far;
        var match=new Singles();
        for(int j=0;j<8;j++)match.Brain.Observe(new V3(-1.4,0,-1),Shot.Drop);
        Check(season.Settle(0,2,1,match) && season.meetCount[rival]==1 && season.streak[rival]==1,"memory");
        season.prepared=2;Check(!season.Valid(),"prep during spectator fixture");season.prepared=0;
        var mind=new Opponent();mind.Recall(season.lateral[rival],season.shortBias[rival]);
        Check(mind.SideBias<0 && mind.ReadDepth(null,2)>-3.65,"remember");
        for(int j=0;j<16;j++)mind.Observe(new V3(1,0,-5),Shot.Clear);
        Check(mind.SideBias>0 && mind.FamiliarDepth==0 && mind.ReadDepth(null,2)<-3.65,"adapt");
        while(!season.PlayerMatch)season.Simulate(season.serial);
        Check(season.Prepare(3) && season.fatigue==0 && season.cash==150,"treatment");
        while(season.serial<75){
            if(season.PlayerMatch && season.fatigue>0)Check(season.Prepare(2),"rest");
            season.Settle(season.serial,2,0);
        }
        Check(season.goalMoney==1500 && season.seasonTitles==5 && season.Size==8 && season.meetings.Length==20,"goals");
        int[] locked=season.Order(true);
        int excluded=locked[8],qualified=locked[7];
        int slot=Array.IndexOf(season.draw,qualified,0,8);
        season.draw[slot]=excluded;season.finalOrder[7]=excluded;season.finalOrder[8]=qualified;
        Check(!season.Valid(),"ineligible finalist");
        season.draw[slot]=qualified;season.finalOrder=locked;
        Check(season.Valid(),"correct field");
        for(int j=0;j<8;j++)Check(Array.IndexOf(season.draw,locked[j],0,8)>=0,"top 8");
        for(int j=0;j<6;j++){
            season.Settle(season.serial,0,2);
            int winner=season.draw[season.Size+j];
            season.draw[season.Size+j]=-1;
            Check(!season.Valid(),"reject missing winner without indexing a bad slot");
            season.draw[season.Size+j]=winner;
            Check(season.Valid(),"ranking after each Shanghai win");
        }
        for(int j=0;j<8;j++)Check(season.Order(true)[j]==locked[j],"frozen race");
        season.Simulate(81);
        Check(season.Year==2029 && season.race[0]==0 && season.fatigue==0 && season.skill==1 && season.meetCount[rival]==1 &&
            season.goalMoney==0 && season.seasons.Length==1 && season.Valid(),"carry");
        var outTour=WorldTour.Start("Z","card",3,null);
        while(outTour.serial<75)outTour.Settle(outTour.serial,0,2);
        Check(Array.IndexOf(outTour.draw,0)<0 && !outTour.PlayerMatch && !outTour.Prepare(1),"miss finals");
        for(int oldStop=0;oldStop<12;oldStop++){
            var old=new Tour094{version=1,seed=2,serial=oldStop*7+1,athlete="id",card="card",cash=90,skill=3,
                names=new[]{"WU","ITO","BO","TAN","LEO","RAJ","KIM","ADI"},form=new int[8],points=new int[8],wins=new int[8],losses=new int[8],titles=new int[8],
                strength=new int[8],draw=new[]{0,1,2,3,4,5,6,7,0,-1,-1,-1,-1,-1,-1},scores=new[]{20,0,0,0,0,0,0},
                champions=new string[oldStop],leaders=new string[oldStop/6],news=new string[8]};
            for(int i=0;i<old.news.Length;i++)old.news[i]="";
            var migrated=WorldTour.Upgrade(old);
            Check(migrated!=null && migrated.Size==8 && migrated.serial==old.serial && migrated.cash==90,"migration");
            for(int k=0;k<160;k++)Check(migrated.Simulate(migrated.serial) && migrated.Valid(),"legacy seasons");
        }
        Console.WriteLine("CAREER_PASS preparation, awards, qualification, memory, 12 legacy starts");
        for(int seed=0;seed<30;seed++){
            var a=WorldTour.Start("WU","card",seed,null);
            var b=WorldTour.Start("WU","card",seed,null);
            Check(a.PlayerMatch && a.Near==0 && a.Order()[15]==0,"opening seed");
            Check(!a.Settle(0,2,2) && !a.Settle(0,1,0),"illegal result");
            int money=0;
            for(int m=0;m<820;m++){
                int award=a.Award;int won=a.yearWins,clubs=a.seasonTitles;bool final=a.Final;
                bool player=a.PlayerMatch;
                int oldWins=0;foreach(int k in a.wins)oldWins+=k;
                Check(a.Valid() && a.Simulate(m) && b.Simulate(m),"advance");
                int newWins=0;foreach(int k in a.wins)newWins+=k;
                if(player && newWins>oldWins)money+=award*5+(won==2?500:0)+(final && clubs==0?1000:0);
                Check(!a.Settle(m,2,0) && a.cash==money+300 && a.serial==m+1,"duplicate");
                Check(a.news[0]==b.news[0] && a.A==b.A && a.B==b.B,"replay");
            }
            Check(a.Valid() && a.champions.Length==60 && a.leaders.Length==10 && a.Year==2038,"history");
        }
        for(int seed=0;seed<4;seed++){
            var g=new Singles(true,seed){Difficulty=seed};
            for(int k=0;k<240000 && g.State!=RallyState.Final;k++){
                if(g.BreakSeconds>0)g.SkipBreak();
                g.SpectateStep(seed+1,seed%3);
            }
            var f=g.Film;
            Check(g.State==RallyState.Final && f.Total==g.Points && g.TotalA>0 && g.TotalB>0,"spectator");
            for(int i=0;i<f.Total;i++){
                f.Select(i);
                Check(f.Count>0 && f.At(0).Rally==1 && f.At(f.Duration+.001).Rally==f.Current.shots,"whole point");
            }
            f.Select(f.Suggest());
            Check(g.TotalB==0 || (!f.Current.won && f.Samples(f.Current.drill)>0),"advice");
            var drill=f.Current.drill;
            f.Select(f.NextExample(1));Check(f.Current.drill==drill,"seek");
            Console.WriteLine("AI "+g.TotalA+"-"+g.TotalB+" points="+f.Total+" coach="+drill);
        }
        Console.WriteLine("TOUR_PASS 300 seasons, 24600 fixtures, 4 spectator matches");
    }
}

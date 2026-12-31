using System;
using FeatherLine;

static class DisciplineChecks {
    static void Check(bool ok,string label){
        if(!ok){Console.WriteLine("FAIL "+label);Environment.Exit(1);}
    }
    static void Main(){
        int[] attacks=new int[6],blocks=new int[6];
        double[] speed=new double[6],energy=new double[6],jump=new double[6];
        foreach(int i in new[]{1,3}){
            Discipline mode=(Discipline)i;
            var match=new Singles(true,135,mode){Difficulty=2};
            var runner=match.Home;
            for(int tick=0;tick<30;tick++)runner.Move(1,0,true);
            energy[i]=runner.Energy;
            runner.Leap();
            for(int tick=0;tick<35;tick++)runner.Move(0,0,false);
            jump[i]=runner.Height;
            runner.Contact=Flight.Origin;runner.Stroke=Shot.Smash;runner.AimX=1.8;runner.AimZ=4.8;
            speed[i]=runner.ReturnFlight().Path[0].V.Norm;
            int replies=0;
            for(int seed=1;seed<=120;seed++){
                var g=new Singles(true,seed,mode){Difficulty=2,ErrorTier=4,Rally=1};
                g.Home.Z=seed%2==0?-4.55:-2.3;
                g.StartFlight(true,Flight.Guided(Flight.Origin,seed%3==0?Shot.Drop:Shot.Clear,
                    seed%2==0?-1.37:1.37,seed%3==0?1.9:4.55));
                for(int t=0;t<480 && g.State==RallyState.Play && g.LastA;t++)g.Step(0,0,false);
                if(g.LastA)continue;
                replies++;
                if(g.Hitter.Stroke==Shot.Smash)attacks[i]++;
                if(g.Hitter.Stroke==Shot.Drop)blocks[i]++;
            }
            Console.WriteLine("{0} replies={1} attack={2} drop={3} speed={4:F1} jump={5:F2} energy={6:F2}",
                mode,replies,attacks[i],blocks[i],speed[i],jump[i],energy[i]);
            Check(replies>=80,"reach "+mode);
            {
                var g=new Singles(true,19,mode){Difficulty=2};
                g.BeginToss();g.ComputerChoice();g.ComputerChoice();
                for(int t=0;t<380000 && !g.Score.Finished;t++){
                    if(g.BreakSeconds!=0)g.SkipBreak();
                    g.SpectateStep(2,0);
                }
                Console.WriteLine("{0} games={1} longest={2}",mode,string.Join(", ",g.Games.ToArray()),g.Longest);
                Check(g.Score.Finished && g.Points==g.Film.Total,"complete "+mode);
                if(g.Doubles)Check(g.Partner.Hits>0 && g.Home.Hits>0 && g.Away.Hits>0 && g.RivalPartner.Hits>0,"involvement");
            }
        }
        foreach(int code in new[]{0,2,4,5}){
            var player=new Singles(true,19,(Discipline)code).Home;
            for(int tick=0;tick<30;tick++)player.Move(1,0,true);
            player.Leap();
            for(int tick=0;tick<35;tick++)player.Move(0,0,false);
            Check(player.Height==jump[code<3?1:3],"jump profile");
        }
        Check(Singles.Format(2)==Discipline.MensSingles && Singles.Format(4)==Discipline.MensDoubles &&
              Singles.Format(5)==Discipline.MensDoubles,"legacy formats");
        Check(speed[1]>0 && speed[3]>0 && jump[1]>0 && jump[3]>0,"physical profiles");
        Console.WriteLine("DISCIPLINE_PASS");
    }
}

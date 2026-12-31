using System;
namespace FeatherLine {
    public sealed partial class Singles {
        static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        static void Main(){
            foreach(Discipline d in Enum.GetValues(typeof(Discipline))){
                var original=new Singles(false,19,d);
                original.Score.Restore(13,14,1,1,false,true,false);
                original.Games.Add(new GameScore(15,11));original.Games.Add(new GameScore(12,15));
                original.Prepare();
                original.StartFlight(false,Flight.Guided(Flight.Origin,Shot.Clear,-1,5),original.Server);
                for(int i=0;i<15;i++)original.Step(0,0,false);
                original.StartFlight(true,Flight.Guided(Flight.Origin,Shot.Drop,1,2),original.Home);
                for(int i=0;i<15;i++)original.Step(0,0,false);
                var actor=original.Doubles?original.RivalPartner:original.Away;
                original.StartFlight(false,Flight.Guided(Flight.Origin,Shot.Clear,1,6),actor);
                for(int i=0;i<10;i++)original.Step(0,0,false);
                original.FinishPoint(actor.Path);
                var point=original.Film.Current;
                var retry=original.RetryPoint(original.Film.Duration,false);
                var f=original.Film.RestartFrame(original.Film.Duration,false);
                Check(retry.Rally==3 && retry.Score.A==13 && retry.Score.B==14 && retry.Score.Swapped,"score");
                Check(retry.Home!=f.A && retry.Home.X==f.A.X && retry.Home.Energy==f.A.Energy && retry.Home.Path==f.A.Path,"state");
                Check(retry.Seat(retry.Hitter)==original.Seat(actor),"hitter");
                if(retry.Doubles)Check(retry.Partner!=f.Partner && retry.Partner.Z==f.Partner.Z,"partner");
                Check(original.RetryPoint(0,true).Rally==1,"whole");
                for(int i=0;i<2000 && retry.State==RallyState.Play;i++)retry.Step(1,0,false);
                Check(original.Film.Total==1 && original.Film.Current==point && original.Score.B==15 && original.Score.Finished,"isolation");
                var server=new Singles(true,22,d);
                server.StartFlight(true,Flight.Guided(Flight.Origin,Shot.Clear,1,4),server.Home);
                server.FinishPoint(server.Home.Path);
                Check(server.RetryPoint(0,true).Serving,"restore serve");
                if(d==Discipline.Standard)continue;
                for(int id=original.Doubles?3:1;id<=(original.Doubles?4:2);id++)for(int k=0;k<2;k++){
                    var game=new Singles(true,90,d);game.Scenario(id,k);
                    Check(game.Hitter.Path.Result==Verdict.In && game.State==RallyState.Play,"feed");
                    for(int i=0;i<3000 && game.State==RallyState.Play;i++)game.Step(0,0,false);
                    Check(game.Film.Total==1,"challenge did not settle");
                    game.Film.MetObjective(id);
                }
                Console.WriteLine(d+" practice PASS");
            }
        }
    }
}

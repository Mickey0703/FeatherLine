using System;

namespace FeatherLine {
    public sealed partial class Singles {
        internal byte ServiceOrder {get{return (byte)((Score.AServes?1:0)|(homeRight?2:0)|(awayRight?4:0));}}
        public Singles RetryPoint(double seconds,bool whole){
            if(Friends || Film.Count==0)throw new InvalidOperationException("Offline recording required");
            return new Singles(this,Film.Current,Film.RestartFrame(seconds,whole));
        }
        // Only the immutable trajectory samples are shared with the original recording.
        // Match, ledgers, bots, film and all four mutable players belong to this attempt.
        Singles(Singles original,RallyFilm.Point point,RallyFilm.Frame frame)
            :this((frame.serviceOrder&1)!=0,47+point.shots,original.Event){
            Difficulty=point.level;ErrorTier=original.ErrorTier;AwayStyle=original.AwayStyle;
            FarReport=original.FarReport;Tactical=original.Tactical;
            Home=frame.A.Snapshot();Away=frame.B.Snapshot();
            if(original.Doubles){Partner=frame.Partner.Snapshot();RivalPartner=frame.RivalPartner.Snapshot();}
            homeRight=(frame.serviceOrder&2)!=0;awayRight=(frame.serviceOrder&4)!=0;
            Score.Restore(point.a,point.b,point.gamesA,point.gamesB,(frame.serviceOrder&1)!=0,point.swapped,false);
            for(int i=0;i<point.gamesA+point.gamesB && i<original.Games.Count;i++)Games.Add(original.Games[i]);
            if(frame.Rally==1 && Server==Home){
                Home.Path=Away.Path=null;
                if(Doubles)Partner.Path=RivalPartner.Path=null;
                Home.Swing=2;Home.Phase=Away.Phase=Stage.Ready;
                if(Doubles)Partner.Phase=RivalPartner.Phase=Stage.Ready;
                Home.Armed=Away.Armed=null;
                ResetReadiness();return;
            }
            State=RallyState.Play;Rally=Longest=frame.Rally;Service=Rally==1;LastA=frame.hitter<2;
            hitter=Member(frame.hitter);receiver=Member(frame.receiver);
            Timer=hitter.Time;delay=Reaction(receiver,receiver==Partner?PartnerLevel:Level);
            Home.Armed=null;
            if(Doubles)PlanShape(hitter,receiver,hitter.Path);
            nearX=Home.X;nearZ=Home.Z;wantX=Away.X;wantZ=Away.Z;
            Film.Begin();Film.Record(this,true);
        }

        // One scripted feed followed by normal, unscripted opponents and scoring.
        public void Scenario(int lesson,int attempt){
            Toss=TossPhase.Done;Tactical=true;
            bool left=(attempt&1)==0;
            if(lesson==1){
                Games.Add(new GameScore(15,11));Games.Add(new GameScore(11,15));
                Score.Restore(13,14,1,1,false,false,false);
            }
            else Score.Restore(0,0,0,0,false,false,false);
            Prepare();
            Home.X=0;Home.Z=-3.55;Away.X=.38;Away.Z=-5.35;
            double lane=left?-1:1;
            if(Doubles){
                Partner.X=1.32;Partner.Z=-3.7;Home.X=-1.32;
                RivalPartner.X=-.3;RivalPartner.Z=-1.8;
                if(lesson==4){Home.X=0;Home.Z=-4.25;Partner.X=.35;Partner.Z=-1.7;}
            }
            var shot=lesson==3?Shot.Smash:Shot.Clear;
            double x=lesson==3?(left?1.45:-1.45):lane*(Doubles?1.68:1.16);
            double z=lesson==3?4.2:5.52;
            Away.Contact=new V3(Away.X,2.67,Away.Z);Away.Stroke=shot;Away.Swing=0;
            Away.AimX=x;Away.AimZ=z;
            Rally=1;
            StartFlight(false,Flight.Guided(Away.Contact,shot,x,z),Away);
        }
    }
}

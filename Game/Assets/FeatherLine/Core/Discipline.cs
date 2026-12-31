using System;

namespace FeatherLine {
    public enum Discipline { Standard=0, MensSingles=1, MensDoubles=3 }

    public sealed partial class Singles {
        public readonly Discipline Event;
        // Preserve the published activity and room codes. Old entries 2, 4 and 5
        // resolve to the corresponding team size, without reviving retired rules.
        public static Discipline Format(int code){
            return code==1 || code==2?Discipline.MensSingles:
                code>=3 && code<=5?Discipline.MensDoubles:Discipline.Standard;
        }
        void Tune(Practice p){
            if(Event==Discipline.MensDoubles)p.Tune(1.09,1.02,1.18,1.10,1.04);
        }
        double ReadyDepth {
            get{
                switch(Event){
                    case Discipline.MensSingles:return -3.65;
                    case Discipline.MensDoubles:return -2.57;
                    default:return -3.42;
                }
            }
        }
        double Reaction(Practice p,int level){
            double baseline=.27+rand.NextDouble()*.12+(1-level)*.073;
            var card=Report(p);
            if(card!=null)baseline=Math.Max(.055,baseline-(card.Read-78)*.002);
            switch(Event){
                case Discipline.MensDoubles:return Math.Max(.065,baseline-.058);
                default:return baseline;
            }
        }
        // Return true when the lineup has a specific tactical reply. The
        // normal opponent model handles the rest, including player-selected styles.
        bool EventReply(Practice p,Practice opponent,double roll,int level){
            if(Event==Discipline.Standard)return false;
            var hit=p.Ball.P;
            bool overhead=hit.Y>=2.12;
            double open=opponent.X>=0?1:-1;
            double line=open*(Width-.54+.075*level);
            bool fresh=p.Energy>23;
            switch(Event){
                case Discipline.MensSingles:
                    if(overhead && fresh && roll<.29+.063*level){
                        p.Request(Shot.Smash,line,4.25-.25*hit.Z);return true;
                    }
                    if(hit.Y>=1.95 && hit.Z<=-1.8 && roll>.76){
                        p.Request(Shot.Clear,line,6.24);return true;
                    }
                    break;
                case Discipline.MensDoubles:
                    if(fresh && hit.Y>=1.24 && roll<.36+.068*level){
                        // Jam the middle or punch straight at the previous striker.
                        double x=roll<.17?open*.23:roll<.32?-opponent.X*.85:line;
                        p.Request(Shot.Smash,x,overhead?4.12:5.18);return true;
                    }
                    break;
            }
            return false;
        }
    }
}

using System;

namespace FeatherLine {
    public enum Discipline { Standard, MensSingles, WomensSingles, MensDoubles, WomensDoubles, Mixed }

    public sealed partial class Singles {
        public readonly Discipline Event;
        public readonly bool PlayFront;
        public bool FrontPlayer(Practice p){
            return Event==Discipline.Mixed && (p==RivalPartner || p==(PlayFront?Home:Partner));
        }
        // Balance the quick-match lineups separately from equipment and difficulty.
        void Tune(Practice p){
            switch(Event){
                case Discipline.MensSingles: p.Tune(1.12,1.06,.97,1.12,1.09);break;
                case Discipline.WomensSingles: p.Tune(.92,.98,1.14,.79,.95);break;
                case Discipline.MensDoubles: p.Tune(1.09,1.02,1.18,1.10,1.04);break;
                case Discipline.WomensDoubles: p.Tune(.91,1.00,1.08,.72,.94);break;
                case Discipline.Mixed:
                    if(FrontPlayer(p))p.Tune(.93,1.01,1.24,.82,.96);
                    else p.Tune(1.15,1.04,.95,1.14,1.12);
                    break;
            }
        }
        double ReadyDepth {
            get{
                switch(Event){
                    case Discipline.MensSingles:return -3.65;
                    case Discipline.WomensSingles:return -3.16;
                    case Discipline.MensDoubles:return -2.57;
                    case Discipline.WomensDoubles:return -3.02;
                    case Discipline.Mixed:return FrontPlayer(Receiver)?-2.53:-3.13;
                    default:return -3.42;
                }
            }
        }
        double BaseDepth(Practice p){
            switch(Event){
                case Discipline.MensDoubles:return -3.07;
                case Discipline.WomensDoubles:return -3.96;
                case Discipline.Mixed:return FrontPlayer(p)?-1.91:-4.92;
                default:return -3.64;
            }
        }
        double Reaction(Practice p,int level){
            double baseline=.27+rand.NextDouble()*.12+(1-level)*.073;
            switch(Event){
                case Discipline.MensDoubles:return Math.Max(.065,baseline-.058);
                case Discipline.WomensDoubles:return Math.Max(.075,baseline-.034);
                case Discipline.Mixed:return Math.Max(.06,baseline+(FrontPlayer(p)?-.072:.015));
                case Discipline.WomensSingles:return baseline*.94;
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
                case Discipline.WomensSingles:
                    if(overhead && fresh && opponent.Z> -3.3 && roll<.18+.034*level){
                        p.Request(Shot.Smash,line,4.3);return true;
                    }
                    if(roll<.54){
                        if(opponent.Z< -3.65 && hit.Y>.98)p.Request(Shot.Drop,line,.95+roll);
                        else p.Request(Shot.Clear,line,6.4);
                        return true;
                    }
                    break;
                case Discipline.MensDoubles:
                    if(fresh && hit.Y>=1.24 && roll<.36+.068*level){
                        // Jam the middle or punch straight at the previous striker.
                        double x=roll<.17?open*.23:roll<.32?-opponent.X*.85:line;
                        p.Request(Shot.Smash,x,overhead?4.12:5.18);return true;
                    }
                    break;
                case Discipline.WomensDoubles:
                    if(roll<.49 && (!overhead || !fresh || opponent.Z< -4)){
                        if(opponent.AttackRun>0 && hit.Y<1.75)p.Request(Shot.Drop,line,1.46);
                        else if(opponent.Z< -3.8)p.Request(Shot.Drop,line,.98);
                        else p.Request(Shot.Clear,line,6.36);
                        return true;
                    }
                    break;
                case Discipline.Mixed:
                    if(FrontPlayer(p) && hit.Z> -3.9 && roll<.58){
                        if(hit.Y>1.58)p.Request(Shot.Smash,line,3.2);
                        else p.Request(Shot.Drop,line,.78);
                        return true;
                    }
                    if(!FrontPlayer(p) && overhead && fresh && roll<.48){
                        p.Request(Shot.Smash,line,4.68);return true;
                    }
                    if(roll>.82){
                        p.Request(Shot.Clear,line,6.32);return true;
                    }
                    break;
            }
            return false;
        }
    }
}

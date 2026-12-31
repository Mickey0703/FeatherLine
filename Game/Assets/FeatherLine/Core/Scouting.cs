using System;

namespace FeatherLine {
    // Stable roster slots, independent of current ranking, season and custom names.
    public sealed class Scouting {
        public readonly int Attack,Net,Read;
        public readonly string ClosePlan;
        Scouting(int attack,int net,int read,string plan){
            Attack=attack;Net=net;Read=read;ClosePlan=plan;
        }
        static readonly Scouting[] tour={
            new Scouting(78,78,80,"控深"),new Scouting(94,68,73,"抢攻"),
            new Scouting(69,86,87,"控深"),new Scouting(72,74,94,"控深"),
            new Scouting(66,96,80,"封网"),new Scouting(90,75,85,"抢攻"),
            new Scouting(76,89,83,"封网"),new Scouting(82,80,76,"抢攻"),
            new Scouting(91,79,72,"封网"),new Scouting(74,82,92,"控深"),
            new Scouting(81,68,93,"抢攻"),new Scouting(72,92,77,"封网"),
            new Scouting(86,83,79,"控深"),new Scouting(71,87,90,"封网"),
            new Scouting(79,76,88,"控深"),new Scouting(96,65,74,"抢攻")
        };
        static readonly Scouting[] campus={null,new Scouting(87,63,71,"抢攻"),
            new Scouting(61,84,76,"封网"),new Scouting(68,69,88,"控深"),new Scouting(72,91,79,"封网")};
        public static Scouting Tour(int id){return tour[id];}
        public static Scouting School(int id){return campus[id];}
    }

    public sealed partial class Singles {
        public Scouting NearReport,FarReport;
        Scouting Report(Practice p){
            return Friends || Doubles?null:p==Away?FarReport:nearLevel>=0?NearReport:null;
        }
        public bool Crucial {get{return Score.CanClose(true) || Score.CanClose(false) ||
            (!Score.GameOver && Math.Min(Score.A,Score.B)>=13);}}
        // Only take the preferred close-out route on a suitable contact.
        bool CloseOut(Practice p,Scouting card,V3 hit,double depth,double direction,double roll){
            if(!Crucial || roll>.54 || hit.Y<1.1)return false;
            if(card.ClosePlan=="抢攻" && hit.Y>=2.17 && hit.Z> -5.3)
                p.Request(Shot.Smash,direction*1.64,4.1);
            else if(card.ClosePlan=="封网" && depth>3.7 && hit.Y>1.55)
                p.Request(Shot.Drop,direction*1.98,1.86);
            else if(card.ClosePlan=="控深" && depth<4.4)
                p.Request(Shot.Clear,direction*1.83,6.12);
            else return false;
            return true;
        }
    }
}

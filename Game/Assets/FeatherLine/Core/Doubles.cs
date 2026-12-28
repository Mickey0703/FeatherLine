using System;

namespace FeatherLine {
    // Each pair retains its service courts between rallies. All four athletes
    // use their own side's local coordinates, even when the display flips.
    public sealed partial class Singles {
        public readonly Practice Partner,RivalPartner;
        public bool Doubles {get{return Partner!=null;}}
        bool homeRight=true,awayRight=true;
        Practice hitter,receiver;
        public Practice Hitter {get{return Doubles?hitter:LastA?Home:Away;}}
        public Practice Defender {get{return Doubles?receiver:LastA?Away:Home;}}
        Practice InBox(bool home){
            if(home)return !Doubles || homeRight==Score.ServeRight?Home:Partner;
            return !Doubles || awayRight==Score.ServeRight?Away:RivalPartner;
        }
        Practice Other(Practice p){
            return p==Home?Partner:p==Partner?Home:p==Away?RivalPartner:Away;
        }
        void PreparePairs(double pause,double rest,int sign){
            Partner.Rest(pause,rest);RivalPartner.Rest(pause,rest);
            Place(Server,true,sign);Place(Receiver,false,sign);
            Place(Other(Server),false,-sign);Place(Other(Receiver),false,-sign);
            Other(Server).Z=-4.63;Other(Receiver).Z=-4.32;
            if(Event==Discipline.Mixed){
                PlaceSupport(Other(Server),sign);
                PlaceSupport(Other(Receiver),sign);
            }
            hitter=receiver=null;
        }
        void PlaceSupport(Practice p,int sign){
            p.X=-sign*(FrontPlayer(p)?1.92:1.18);
            p.Z=FrontPlayer(p)?-2.28:BaseDepth(p);
        }
        void RotatePair(){
            if(Score.AServes!=WonA)return;
            if(WonA)homeRight=!homeRight;else awayRight=!awayRight;
        }
        double LaneOf(Practice p){
            bool right=p==Home?homeRight:p==Partner?!homeRight:p==Away?awayRight:!awayRight;
            double lane=Event==Discipline.Mixed?.59:Event==Discipline.MensDoubles?1.26:1.54;
            return right?lane:-lane;
        }
        double Cost(Practice p,V3 spot){
            double dx=spot.X-p.X,dz=spot.Z-.29-p.Z;
            double distance=Math.Sqrt(dx*dx+dz*dz);
            if(Event==Discipline.Mixed)
                return distance+Math.Abs(spot.Z-BaseDepth(p))*.82;
            return distance+(spot.X*LaneOf(p)<0?.48:0);
        }
        Practice PickReceiver(Flight incoming){
            if(Service)return Receiver;
            var first=LastA?Away:Home;
            var second=Other(first);
            var spot=incoming.Last.P;
            if(Event==Discipline.Mixed){
                // A low drive can be intercepted before reaching the rear player.
                var front=FrontPlayer(first)?first:second;
                for(double t=.14;t<incoming.Last.Time;t+=.04){
                    var p=incoming.At(t).P;
                    if(p.Z< -3.1)break;
                    if(p.Z>-.25 || p.Y<.78 || p.Y>2.26)continue;
                    double dx=p.X-front.X,dz=p.Z-.29-front.Z,range=.68+Math.Max(0,t-.24)*3.4;
                    if(dx*dx+dz*dz<range*range)return front;
                }
            }
            return Cost(first,spot)<=Cost(second,spot)?first:second;
        }
        static void Cover(Practice p,Flight path){
            p.Path=path;p.Time=0;p.Armed=p.Visible=null;p.Phase=Stage.Cover;
        }
        void MovePairMember(Practice p,double x,double z,bool sprint){
            double oldX=p.X,oldZ=p.Z;
            bool home=p==Home || p==Partner;
            if(p==Home && nearLevel<0)p.Move(x,z,sprint);
            else if(p==receiver){
                if(home)Track(p,hitter,nearBrain,PartnerLevel,ref nearX,ref nearZ);
                else Track(p,hitter,Brain,Level,ref wantX,ref wantZ);
            }else{
                double dx=LaneOf(p)-p.X,dz=BaseDepth(p)-p.Z;
                double gain=Math.Max(.85,Math.Sqrt(dx*dx+dz*dz));
                double pace=p.Swing<.24?.2:.79;
                p.Move(dx*pace/gain,dz*pace/gain,false);
            }
            double d=Travel(p,oldX,oldZ);
            (home?GameStats.A:GameStats.B).Metres+=d;
            (home?AllStats.A:AllStats.B).Metres+=d;
        }
        int PartnerLevel {get{return nearLevel>=0?nearLevel:Math.Max(1,Difficulty);}}
        static void Separate(Practice a,Practice b){
            double dx=b.X-a.X,dz=b.Z-a.Z,d=Math.Sqrt(dx*dx+dz*dz);
            if(d>=.72)return;
            if(d<.001){dx=a.X>0?-1:1;dz=0;d=1;}
            b.X=Math.Max(-3.45,Math.Min(3.45,a.X+.72*dx/d));
            b.Z=Math.Max(-7.28,Math.Min(-.38,a.Z+.72*dz/d));
        }
        void PairStep(double x,double z,bool sprint){
            MovePairMember(Home,x,z,sprint);MovePairMember(Partner,x,z,sprint);
            MovePairMember(Away,x,z,sprint);MovePairMember(RivalPartner,x,z,sprint);
            Separate(Home,Partner);
            if(receiver==RivalPartner)Separate(RivalPartner,Away);else Separate(Away,RivalPartner);
        }
        bool Landed {get{return Home.Height==0 && Away.Height==0 && (!Doubles || Partner.Height==0 && RivalPartner.Height==0);}}
        void SettlePlayers(){
            Home.Move(0,0,false);Away.Move(0,0,false);
            if(Doubles){Partner.Move(0,0,false);RivalPartner.Move(0,0,false);}
        }
    }
}

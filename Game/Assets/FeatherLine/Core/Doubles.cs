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
        public bool Called;
        public int Caller;
        public V3 Recovery(Practice p){
            if(Doubles)return new V3(goalX[Seat(p)],0,goalZ[Seat(p)]);
            double x=p.Path==null?0:p.Path.Last.P.X*.27;
            return new V3(x,0,p.Stroke==Shot.Clear?-3.84:p.Stroke==Shot.Drop?-2.95:-3.31);
        }
        public int Seat(Practice p){return p==Home?0:p==Partner?1:p==Away?2:3;}
        public Practice Member(int i){return i==0?Home:i==1?Partner:i==2?Away:RivalPartner;}
        readonly double[] goalX=new double[4],goalZ=new double[4];
        readonly float[] moveX=new float[4],moveZ=new float[4];
        readonly bool[] running=new bool[4],votes=new bool[4];
        void ResetTeams(){
            Called=false;
            Array.Clear(moveX,0,4);Array.Clear(moveZ,0,4);Array.Clear(running,0,4);Array.Clear(votes,0,4);
        }
        void Goal(Practice p,double x,double z){goalX[Seat(p)]=x;goalZ[Seat(p)]=z;}
        void Split(Practice p,double bias){
            var q=Other(p);
            double side=p.X<q.X?-1:1;
            double depth=Event==Discipline.WomensDoubles?-3.95:-3.65;
            Goal(p,bias+side*1.43,depth);Goal(q,bias-side*1.43,depth);
        }
        void PlanShape(Practice p,Practice next,Flight path){
            // Freeze lanes at contact so crossing the centre line cannot flip both assignments.
            double bias=path.Last.P.X*.21;
            var mate=Other(p);
            if(path.Peak>3.45 && path.Last.P.Z>4.5)Split(p,bias);
            else{
                var front=p.Z>mate.Z?p:mate;
                if(Event==Discipline.Mixed && Math.Abs(p.Z-mate.Z)<1.8)front=FrontPlayer(p)?p:mate;
                Goal(front,bias,-1.85);Goal(Other(front),-bias*.46,-4.68);
            }
            Support(next);
        }
        void Support(Practice next){
            var other=Other(next);
            if(Service || Math.Abs(next.Z-other.Z)<1.25 && Math.Abs(next.X-other.X)>1.6)Split(next,0);
            else{
                bool front=next.Z>other.Z;
                Goal(other,-next.X*.22,front?-4.57:-1.97);
                Goal(next,0,front?-1.97:-4.57);
            }
        }
        public bool CallBall(int seat,bool mine){
            if(!Doubles || State!=RallyState.Play || Service || Called || (seat<2)==LastA)return false;
            var target=Member(mine?seat:seat^1);
            if(receiver.Path.Last.Time-Timer<.1)return false;
            Called=true;Caller=seat;
            if(target==receiver)return true;
            // Change the chase assignment only. Neither player's buffered stroke is cancelled.
            receiver=target;
            judged=leave=false;delay=Math.Min(delay,Timer+.045);Support(receiver);
            return true;
        }
        double Cost(Practice p,V3 spot){
            double dx=spot.X-p.X,dz=spot.Z-.29-p.Z;
            double distance=Math.Sqrt(dx*dx+dz*dz);
            double closing=(dx*p.VX+dz*p.VZ)/Math.Max(.3,distance);
            double role=Event==Discipline.Mixed?.24*Math.Abs(spot.Z-BaseDepth(p)):0;
            return distance-.12*closing+role+(p.AcrossBody(spot.X)?.19:0)+Math.Max(0,.3-p.Swing);
        }
        Practice PickReceiver(Flight incoming){
            if(Service)return Receiver;
            var first=LastA?Away:Home;
            var second=Other(first);
            var spot=incoming.Last.P;
            if(Math.Abs(first.Z-second.Z)>.9 || Event==Discipline.Mixed){
                // A low drive can be intercepted before reaching the rear player.
                var front=first.Z>second.Z?first:second;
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
        static void Incoming(Practice p,Flight path){
            p.NewBall();p.Phase=Stage.Incoming;p.Path=path;p.Time=0;p.Landing=path.Last.P;
        }
        static void Cover(Practice p,Flight path){
            p.Path=path;p.Time=0;p.Armed=p.Visible=null;p.Phase=Stage.Cover;
        }
        void MovePairMember(Practice p,double x,double z,bool sprint){
            double oldX=p.X,oldZ=p.Z;
            bool home=p==Home || p==Partner;
            if(p==Home && nearLevel<0)p.Move(x,z,sprint);
            else if(Friends){int i=Seat(p);p.Move(moveX[i],moveZ[i],running[i]);}
            else if(p==receiver){
                if(home)Track(p,hitter,nearBrain,PartnerLevel,ref nearX,ref nearZ);
                else Track(p,hitter,Brain,Level,ref wantX,ref wantZ);
            }else{
                double dx=goalX[Seat(p)]-p.X-p.VX*.055,dz=goalZ[Seat(p)]-p.Z-p.VZ*.055;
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
            if(receiver==Partner)Separate(Partner,Home);else Separate(Home,Partner);
            if(receiver==RivalPartner)Separate(RivalPartner,Away);else Separate(Away,RivalPartner);
        }
        bool Landed {get{return Home.Height==0 && Away.Height==0 && (!Doubles || Partner.Height==0 && RivalPartner.Height==0);}}
        void SettlePlayers(){
            Home.Move(0,0,false);Away.Move(0,0,false);
            if(Doubles){Partner.Move(0,0,false);RivalPartner.Move(0,0,false);}
        }
    }
}

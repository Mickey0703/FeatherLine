using System;

namespace FeatherLine
{
    public enum Stage { Ready, Incoming, Returning, Rest, Cover }
    public enum Drill { Centre, Corners, Shuffle, Deep, Short, Alternate, Sideline }
    public enum Variant { Basic, Snap, Power, Jump, Slice, Cross, Spin, Drive, Block }
    public sealed class Practice
    {
        public const double Tick=1.0/120;
        public static readonly V3 Machine=new V3(0,1.78,4.85);
        public double X,Z=-4.35,VX,VZ,Height,Time,Clock,Stride;
        public double Swing=2,Jump=2;
        public V3 Contact,Landing;
        public Shot? Armed;
        public Shot Stroke;
        public Stage Phase;
        public Drill Mode;
        public int Hits,In,Attempts,Streak,Best;
        public Flight Path;
        public Sample Ball {get {return Path==null?new Sample(Machine,new V3(0,0,-1),0):Path.At(Time);}}
        public bool Reached {get {return CanReach(Ball.P);}}
        public bool Returned {get;private set;}
        public double AimX,AimZ;
        public bool Guided=true,Professional;
        public double Sweetness=1;
        public bool Rescue;
        bool Stretch(V3 p){
            if(Height>0 || Swing<.72 || p.Y<.31 || p.Y>1.13 || p.Z<Z)return false;
            double x=p.X-X,z=p.Z-Z-.29;
            double toward=x*VX+z*VZ,r2=x*x+z*z;
            return toward>1.65 && toward*toward>.64*r2*(VX*VX+VZ*VZ)
                && r2+(p.Y-.85)*(p.Y-.85)<1.59;
        }
        public double Width=Flight.HalfWidth;
        public double ReadyTime=1.4;
        double buffer,prepare,changeAt;
        public double PowerFactor=1,CostFactor=1,MovementFactor=1;
        // The feeder, career and friend singles share the quick singles base.
        double power=1.12,pace=1.06,acceleration=.97,cost=1.12,lift=1.09;
        internal void Tune(double power,double pace,double acceleration,double cost,double lift){
            this.power=power;this.pace=pace;this.acceleration=acceleration;this.cost=cost;this.lift=lift;
        }
        public bool Challenge {get{return (int)Mode>=3;}}
        public bool Complete {get{return Challenge && Attempts>=10 && Phase==Stage.Rest;}}
        public int Targets,Chain,BestChain;
        public bool OnTarget;
        public double GoalHalfWidth {get{return Mode==Drill.Sideline?.38:.90;}}
        public V3 Goal {
            get{
                int n=Math.Max(0,Attempts-1);
                if(Mode==Drill.Sideline)return new V3(n%2==0?-2.10:2.10,0,4.35);
                bool deep=Mode==Drill.Deep || Mode==Drill.Alternate && n%2==0;
                return new V3((Mode==Drill.Alternate?n/2:n)%2==0?-1.65:1.65,0,deep?5.7:1.6);
            }
        }
        void Judge(){
            OnTarget=Returned && Path.Result==Verdict.In && Math.Abs(Path.Last.P.X-Goal.X)<=GoalHalfWidth && Math.Abs(Path.Last.P.Z-Goal.Z)<=.88;
            if(OnTarget){Targets++;Chain++;BestChain=Math.Max(BestChain,Chain);}else Chain=0;
        }
        // Keep the two snapshot fields for compatibility while stamina is suspended.
        const bool UseStamina=false;
        double energy=100,reserve=100;
        public double Energy {get{return UseStamina?energy:100;} set{energy=value;}}
        public double Reserve {get{return UseStamina?reserve:100;} set{reserve=value;}}
        public Shot? Visible;
        public Variant Style;
        public bool LeftHanded,Backhand;
        public int AttackRun;
        public bool AcrossBody(double x){return (x-X)*(LeftHanded?-1:1)<-.17;}
        public bool Deceived,Expired,HadWindow,Commanded;
        public double Shortfall=99;
        public double Explosive {get{return .70+.30*Math.Min(1,Energy/48);}}
        public Practice Snapshot(){return (Practice)MemberwiseClone();}
        public void NewBall(){
            Visible=Armed=null;prepare=changeAt=0;Deceived=Expired=HadWindow=Commanded=false;
            Shortfall=99;Style=Variant.Basic;Backhand=false;
        }
        public void Rest(double amount,double reserve){
            Reserve=Math.Min(100,Reserve+reserve);
            Energy=Math.Min(Reserve,Energy+amount);
        }
        void Spend(double amount){
            amount*=.64*CostFactor*cost;
            Reserve=Math.Max(60,Reserve-amount*.042);
            Energy=Math.Max(0,Energy-amount);
        }
        readonly Random random=new Random(612);
        static readonly double[,] corners={{-1.92,5.85},{1.92,5.85},{-1.70,2.25},{1.70,2.25}};
        static double Clamp(double x,double lo,double hi){return Math.Max(lo,Math.Min(hi,x));}

        public void Request(Shot choice,double x,double z)
        {
            if(Phase!=Stage.Incoming)return;
            Commanded=true;
            if(!Armed.HasValue || Armed.Value!=choice){
                if(Visible.HasValue && Visible.Value!=choice)changeAt=Clock;
                prepare=0;
            }
            Armed=choice;
            buffer=Guided?.72:.44;
            double limit=Guided || Width>Flight.HalfWidth?Width+Placement.Margin:3.1;
            AimX=Clamp(x,-limit,limit);
            AimZ=Guided?Clamp(z,.01,Placement.MaxZ):Clamp(z,.45,7.15);
        }
        double takeoff=1;
        public void Leap(){
            if(Jump<=.72)return;
            takeoff=Explosive*lift;Jump=0;Spend(13);
        }
        public void Hold(){
            if(Armed.HasValue && Phase==Stage.Incoming)buffer=Math.Max(buffer,.15);
        }

        void Feed()
        {
            NewBall();Sweetness=1;Rescue=false;AttackRun=0;Rest(10,1);
            int i=Attempts%4;
            double x=0,z=4.78;
            if(Mode==Drill.Corners){x=corners[i,0];z=corners[i,1];}
            if(Mode==Drill.Shuffle){x=random.NextDouble()*4.4-2.2;z=2.25+random.NextDouble()*3.85;}
            V3 start=new V3(0,Machine.Y,-Machine.Z);
            Flight solve=Flight.AimFrom(start,Shot.Clear,x,z,1);
            V3 v=solve.Path[0].V;
            Path=Flight.Launch(Machine,new V3(v.X,v.Y,-v.Z));
            OnTarget=false;Landing=Path.Last.P;Attempts++;Time=0;Returned=false;Phase=Stage.Incoming;
        }
        bool CanReach(V3 p)
        {
            double dx=p.X-X,dz=p.Z-Z-.29;
            double dy=p.Y-Height-1.48;
            return Phase==Stage.Incoming && p.Z<-.03 && (Stretch(p) || p.Y>.42+Height &&
                dx*dx+dz*dz+dy*dy<1.55 && p.Z>Z-.55 && p.Y<=2.58+Height);
        }
        public bool Settled {get{return Height==0 && Jump>=.72 && Swing>=.56 && VX*VX+VZ*VZ<.000001;}}
        public void Move(double horizontal,double forward,bool sprint)
        {
            // Only finish the last short step after the player lets go of movement.
            if(Guided && !Professional && Armed.HasValue && Phase==Stage.Incoming && horizontal==0 && forward==0 && !Reached && Height==0){
                double dx=Landing.X-X,dz=Landing.Z-Z;
                double distance=Math.Sqrt(dx*dx+dz*dz);
                if(distance>.15 && distance<1.6 && Time>Path.Last.Time-.84){
                    horizontal=dx*.55;forward=dz*.55;
                }
            }
            if(Phase==Stage.Incoming){
                if(Armed.HasValue){
                    prepare+=Tick;
                    if(prepare>=.1 && (changeAt==0 || Clock-changeAt>.21))Visible=Armed;
                }
                var b=Ball.P;
                if(b.Z<0){
                    var d=b+new V3(-X,-Height-1.48,-Z-.29);
                    Shortfall=Math.Min(Shortfall,Math.Max(0,d.Norm-Math.Sqrt(1.55)));
                    HadWindow|=CanReach(b);
                }
            }
            double effort=Math.Min(1,Math.Sqrt(horizontal*horizontal+forward*forward));
            if(effort>.24)Spend(Tick*effort*(sprint?10:2.3));
            else if(Height==0 && Swing>.32)Rest(6.5*Tick,0);
            double speed=MovementFactor*pace*Explosive*(sprint?5.9:4.35)/Math.Max(1,Math.Sqrt(horizontal*horizontal+forward*forward));
            double ax=horizontal*speed-VX,az=forward*speed-VZ;
            bool braking=effort<.01 || VX*horizontal+VZ*forward<0;
            double impulse=braking?39:VX*VX+VZ*VZ<1.6?33:27;
            // Plant after a lunge, then push back off the loaded foot.
            if(Swing<.23)impulse*=Rescue?.42:.81;
            impulse*=acceleration*(.78+.22*Explosive);
            double correction=Math.Min(1,Tick*(Height>0?5:impulse)/Math.Max(.001,Math.Sqrt(ax*ax+az*az)));
            VX+=ax*correction;VZ+=az*correction;
            X=Clamp(X+VX*Tick,-3.45,3.45);Z=Clamp(Z+VZ*Tick,-7.28,-.38);
            if(Math.Abs(X)>=3.45)VX=0;
            if(Z<=-7.28||Z>=-.38)VZ=0;
            Stride+=Math.Sqrt(VX*VX+VZ*VZ)*Tick*4.3;
            Jump+=Tick;Height=Math.Max(0,5.5*takeoff*Jump*(.59-Jump));
            Swing+=Tick;Time+=Tick;Clock+=Tick;
        }
        public bool TryContact()
        {
            if(Phase!=Stage.Incoming || !Armed.HasValue)return false;
            buffer-=Tick;
            if(Reached){
                Stroke=Armed.Value;Contact=Ball.P;Hits++;Returned=true;
                Deceived=Visible.HasValue && Visible.Value!=Stroke;
                bool overhead=Stroke==Shot.Smash && Contact.Y>=2.12;
                Style=Variant.Basic;
                if(overhead)Style=Height>.12?Variant.Jump:prepare>=.23?Variant.Power:Variant.Snap;
                if(Stroke==Shot.Drop && Contact.Z<=-2.2 && (Deceived||prepare>.23))Style=Variant.Slice;
                if(Stroke==Shot.Drop && Contact.Z> -2.2 && Contact.X*AimX<0 && Math.Abs(AimX-Contact.X)>1.75)Style=Variant.Cross;
                Backhand=AcrossBody(Contact.X);
                bool fast=Path.Path[0].V.Norm>=15 && Ball.V.Norm>=5;
                if(Stroke==Shot.Smash && !overhead)Style=Variant.Drive;
                if(Stroke==Shot.Drop && Style!=Variant.Cross && AimZ<=2.2){
                    if(fast && Contact.Y<2.12)Style=Variant.Block;
                    else if(Contact.Z> -1.98 && Contact.Y>=1.05 && Contact.Y<=1.95 && AimZ<=1.8)
                        Style=Variant.Spin;
                }
                double side=Math.Abs(Contact.X-X),ahead=Contact.Z-Z;
                double reach=Math.Max(0,side-.42)+Math.Abs(ahead-.36)*.65;
                double high=Stroke==Shot.Smash && overhead?Clamp(Contact.Y-Height,2.18,2.53):Clamp(Contact.Y-Height,1.05,2.18);
                double off=Math.Abs(Contact.Y-Height-high);
                Sweetness=Clamp(1-.46*reach-.35*off-.12*Clamp((.12-prepare)/.12,0,1)
                    -.045*Math.Max(0,Math.Sqrt(VX*VX+VZ*VZ)-2.5),0,1);
                Rescue=Stretch(Contact) && (Contact.Y<.54 || reach>.85 || side>1.15);
                Swing=0;if(Rescue){
                    Stroke=Shot.Clear;Style=Variant.Basic;Sweetness=.1;Spend(12);
                }
                AttackRun=Stroke==Shot.Smash?AttackRun+1:0;
                Spend((AttackRun>1?1.5:0)+(overhead?(Style==Variant.Snap?5:11):2)+(Deceived?4:0));
                Armed=Visible=null;return true;
            }
            if(buffer<=0){Armed=Visible=null;Expired=true;changeAt=0;}
            return false;
        }
        public void Step(double horizontal,double forward,bool sprint)
        {
            if(Complete){Move(0,0,false);return;}
            Move(horizontal,forward,sprint);
            if(Phase==Stage.Ready || Phase==Stage.Rest){
                if(Time>=(Phase==Stage.Ready?ReadyTime:1.04))Feed();
                return;
            }
            if(TryContact()){
                Path=ReturnFlight();
                Phase=Stage.Returning;Time=0;
                return;
            }
            if(Time>=Path.Last.Time){
                Armed=null;
                if(Returned && Path.Result==Verdict.In){In++;Streak++;Best=Math.Max(Best,Streak);}
                else Streak=0;
                if(Challenge)Judge();
                Phase=Stage.Rest;Time=0;
            }
        }
        public bool PunchClear {get{return Stroke==Shot.Clear && Flight.CanPunch(Contact,AimX,AimZ);}}
        public Flight ReturnFlight(){
            double smash=Style==Variant.Jump?62:Style==Variant.Power?45:36;
            double? angle=Style==Variant.Slice?.085:Style==Variant.Cross?.36:(double?)null;
            if(PunchClear)angle=Flight.PunchAngle(Contact,AimX,AimZ)+.32*(1-Explosive);
            if(Backhand){
                smash*=.86;
                if(Stroke==Shot.Clear)angle=(angle??(Contact.Y<1.95?.84:.72))+.065;
            }
            if(AttackRun>1)smash*=.96+.04*Explosive;
            double x=AimX,z=AimZ;
            if(Rescue)return Flight.StrokePath(Contact,Shot.Clear,x*.58,4.15+.13*z,true,0,null,Width);
            double miss=Math.Max(0,.8-Sweetness);
            smash*=1-.27*miss;
            x+=miss*(.21*(Contact.X-X)+.032*VX);
            z+=miss*(Stroke==Shot.Drop?.42:-.53);
            if(Professional && Guided){
                // Apply once at contact, leaving the locked reticle and replay input intact.
                double rush=Clamp((.20-prepare)/.20,0,1);
                double low=Clamp(((Stroke==Shot.Smash?2.1:1.45)+Height-Contact.Y)/1.1,0,1);
                double speed=Clamp((Math.Sqrt(VX*VX+VZ*VZ)-1.5)/4.4,0,1);
                double strain=.40*rush+.35*low+.25*speed;
                double reach=Clamp((Contact.X-X)/1.1,-1,1);
                x+=strain*(.21*VX/5.9+.14*reach+.09*x/Width);
                z+=strain*(.22*VZ/5.9+.18*low+(Stroke==Shot.Drop?.18:-.16)*rush);
            }
            if(Style==Variant.Spin || Style==Variant.Block || Style==Variant.Drive)
                return Flight.FlatReturn(Contact,Stroke,x,z,Style,Backhand,Width);
            return Flight.StrokePath(Contact,Stroke,x,z,Guided,smash*Explosive*PowerFactor*power,angle,Width);
        }
    }
}

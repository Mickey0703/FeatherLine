using System;

namespace FeatherLine {
    public enum ServeKind { Low, High, Drive, Flick }
    public enum TossPhase { Done, Free, Service, End }
    public enum TossChoice { Serve, Receive, EndA, EndB }

    public sealed partial class Singles {
        public bool Tactical {get;private set;}
        public TossPhase Toss {get;private set;}
        public bool HomeChooses {get;private set;}
        public bool HomeWonToss {get{return Toss==TossPhase.Free?HomeChooses:!HomeChooses;}}
        public double Width {get{return Doubles?Flight.DoublesWidth:Flight.HalfWidth;}}
        public double ServiceEnd {get{return Doubles?Flight.LongService:Flight.End;}}
        public Practice Server {get{return InBox(Score.AServes);}}
        public Practice Receiver {get{return InBox(!Score.AServes);}}
        public bool Serving {get{return State==RallyState.Serve && Toss==TossPhase.Done && Server==Home;}}
        public void BeginToss(bool? homeFirst=null){
            if(State!=RallyState.Serve || Points!=0)throw new InvalidOperationException();
            Tactical=true;Toss=TossPhase.Free;HomeChooses=homeFirst??(rand.Next(2)==0);
        }
        public bool Choose(bool home,TossChoice pick){
            bool service=pick==TossChoice.Serve || pick==TossChoice.Receive;
            if(Toss==TossPhase.Done || HomeChooses!=home || (uint)pick>3 ||
               (Toss==TossPhase.End && service) || (Toss==TossPhase.Service && !service))return false;
            Score.Opening(service?home==(pick==TossChoice.Serve):Score.AServes,
                service?Score.Swapped:home==(pick==TossChoice.EndB));
            if(Toss==TossPhase.Free){
                Toss=service?TossPhase.End:TossPhase.Service;
                HomeChooses=!home;
            }else{
                Toss=TossPhase.Done;
                Prepare();
            }
            return true;
        }
        public void ComputerChoice(){
            if(Toss==TossPhase.Done || Friends)return;
            bool end=Toss==TossPhase.End || (Toss==TossPhase.Free && rand.Next(3)==0);
            Choose(HomeChooses,(TossChoice)((end?2:0)+rand.Next(2)));
        }

        // Automatic aim uses the left, middle and right of the diagonal box.
        // Manual aim keeps lateral placement and maps depth into the selected serve's band.
        public V3 ServeTarget(ServeKind kind,double lane,double depth,bool manual){
            double side=Score.ServeRight?-1:1;
            double u=manual?Math.Min(1,Math.Max(0,(depth-1.22)/4.94)):.5;
            double x=manual?lane:side*(Width*.50+side*lane*(Width*.50-.23));
            double z=kind==ServeKind.Low?2.04+.82*u:kind==ServeKind.Drive?3.35+1.85*u:
                ServiceEnd-.85+.78*u;
            return new V3(x,0,z);
        }
        public bool InServiceBox(V3 p){
            return Flight.Inside(p,Width) && p.Z>=Flight.ShortService && p.Z<=ServiceEnd &&
                (Score.ServeRight?p.X<=.02:p.X>=-.02);
        }
        public static ServeKind ServeType(Shot shot,bool shift){
            return shot==Shot.Clear?ServeKind.High:shot==Shot.Drop?ServeKind.Drive:shift?ServeKind.Flick:ServeKind.Low;
        }
        public void Serve(ServeKind kind,V3 target){
            if(!Serving || !(target.Z>=.01 && target.Z<=Placement.MaxZ && Math.Abs(target.X)<=Width+Placement.Margin))return;
            RequestService(kind,target);
        }
        void LaunchServe(ServeKind kind,V3 target){
            var p=Server;
            var f=Flight.Serve(Score.ServeRight,kind,target,Width);
            p.Contact=f.Path[0].P;p.Swing=0;p.AimX=target.X;p.AimZ=target.Z;
            p.Stroke=kind==ServeKind.Low?Shot.Drop:kind==ServeKind.Drive?Shot.Smash:Shot.Clear;
            StartFlight(Score.AServes,f,p);
        }
        void ComputerServe(){
            double roll=rand.NextDouble();
            bool forward=Receiver.Z> -2.85;
            ServeKind kind=roll<(forward?.38:.12)?ServeKind.Flick:
                roll<.48?ServeKind.Drive:roll<(Doubles?.59:.82)?ServeKind.High:ServeKind.Low;
            if(Event==Discipline.WomensSingles && !forward && roll<.56)kind=ServeKind.High;
            if(Event==Discipline.MensDoubles && roll>.65)kind=ServeKind.Low;
            if(Event==Discipline.WomensDoubles && roll>.46)kind=ServeKind.Low;
            if(Event==Discipline.Mixed && FrontPlayer(Server) && roll>.3)kind=ServeKind.Low;
            if(Receiver.Z< -4.4 && roll<.76)kind=ServeKind.Low;
            double lane=rand.Next(3)-1;
            if(Level>=2 && rand.Next(2)==0)
                lane=(Score.ServeRight?1:-1)*(Math.Abs(Receiver.X)>Width*.5?1:-1);
            LaunchServe(kind,ServeTarget(kind,lane,0,false));
        }
        void SetReceiver(double x,double z){
            var p=Receiver;
            int side=Score.ServeRight?1:-1;
            double pace=2.45*Practice.Tick/Math.Max(1,Math.Sqrt(x*x+z*z));
            double beforeX=p.X,beforeZ=p.Z;
            // Leave room for both shoes in the ready stance, including the centre line.
            const double halfStance=.39,footDepth=.31;
            p.X=side*Math.Max(halfStance,Math.Min(Width-halfStance,side*(p.X+pace*x)));
            p.Z=Math.Max(footDepth-ServiceEnd,Math.Min(-Flight.ShortService-footDepth,p.Z+pace*z));
            double distance=Travel(p,beforeX,beforeZ);
            ReceiverMovement(distance);p.Stride+=distance*4.3;
        }
        void ServiceStep(double x,double z){
            if(Receiver==Home && nearLevel<0)SetReceiver(x,z);
            else if(Friends && Doubles)SetReceiver(moveX[Seat(Receiver)],moveZ[Seat(Receiver)]);
            else if(Friends)SetReceiver(RemoteX,RemoteZ);
            if(queuedServe.HasValue && ReceiverSet){
                var kind=queuedServe.Value;queuedServe=null;LaunchServe(kind,queuedTarget);
            }else if(!Friends && (Server!=Home || nearLevel>=0) && Timer>=2.05){
                ServerSet=true;
                if(ReceiverSet)ComputerServe();
            }
        }
    }
}

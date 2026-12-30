using System;
using FeatherLine;

static class PairSyncChecks {
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static void Mirror(Singles h,Singles[] clients){
        for(int i=1;i<4;i++){
            var g=clients[i];
            g.Mirror(h.Snapshot(i));
            Check(g.Score.A==(i==1?h.Score.A:h.Score.B) && g.Points==h.Points,"score");
            Check(g.Home.X==h.Member(i).X && g.Home.Z==h.Member(i).Z,"seat");
            Check(g.Serving==(h.Server==h.Member(i) && h.State==RallyState.Serve && h.Toss==TossPhase.Done),"server");
            if(g.State==RallyState.Play){
                Check((g.Recovery(g.Home)+h.Recovery(h.Member(i))*(-1)).Norm<.001,"recovery");
                Check(g.Home.Path!=null && g.Partner.Path==g.Home.Path,"flight");
                Check((g.Defender==g.Home)==(h.Defender==h.Member(i)) && g.Called==h.Called,"ownership");
                if(h.Called){
                    Check((g.Caller==1)==(h.Caller==(i^1)),"team call indicator");
                    Check((g.Caller==0)==(h.Caller==i),"local call indicator");
                }
                Check((g.Hitter==g.Home)==(h.Hitter==h.Member(i)),"hitter");
                Check(Math.Abs(g.Home.Ball.P.Z-h.Member(i).Ball.P.Z)<.002,"shuttle");
            }
        }
    }
    static void Four(Discipline mode){
        var clients=new Singles[4];
        for(int i=0;i<4;i++){
            clients[i]=new Singles(true,1,mode,(i&1)!=0);clients[i].FriendMatch(1);
        }
        var h=clients[0];h.BeginToss(true);Mirror(h,clients);
        h.Choose(true,TossChoice.Receive);Mirror(h,clients);
        h.AcceptControls(clients[3].Controls(0,0,false,false,false,null,0,0,TossChoice.EndA),3);
        Check(h.Toss==TossPhase.Done,"toss");
        int served=0;
        while(h.State!=RallyState.Final && h.Points<120){
            Mirror(h,clients);
            int s=h.Seat(h.Server);served|=1<<s;
            var t=h.ServeTarget(ServeKind.High,0,0,false);
            if(s==0)h.Serve(ServeKind.High,t);
            else {
                var input=clients[s].Controls(0,0,false,false,false,Shot.Clear,t.X,t.Z);
                Check(input.Length==51,"transport size");h.AcceptControls(input,s);
            }
            Check(h.State==RallyState.Play && !h.CallBall(h.Seat(h.Receiver),false),"legal serve");
            Mirror(h,clients);
            if(h.Points%3==0){
                var p=h.Defender;
                h.StartFlight(!h.LastA,Flight.Guided(Flight.Origin,Shot.Clear,1.9,5.7),p);
                Mirror(h,clients);
                int caller=h.LastA?3:1;
                h.AcceptControls(clients[caller].Controls(1,0,false,false,false,null,0,0,null,1),caller);
                Check(h.Defender==h.Member(caller) && h.Called && !h.CallBall(caller,false),"first call wins");
                h.Step(0,0,false);Mirror(h,clients);
                Check(h.Member(caller).VX>0,"remote movement");
            }
            h.Timer=h.Hitter.Path.Last.Time;h.Step(0,0,false);Mirror(h,clients);
            if(h.State!=RallyState.Final)h.Continue();
        }
        Check(served==15 && h.State==RallyState.Final,"rotation and final");
        for(int i=1;i<4;i++){
            clients[i].ReadyHome=true;h.AcceptControls(clients[i].Controls(0,0,false,false,false,null,0,0),i);
            Check(h.ReadyAway==(i==3),"votes");
        }
        int points=h.Points;
        h=new Singles(true,2,mode);h.FriendMatch(2);h.BeginToss(false);
        Mirror(h,clients);
        Check(clients[3].Round==2 && clients[3].HomeChooses && !clients[1].ReadyHome,"rematch");
        Console.WriteLine(mode+" PASS "+points+" points and rematch");
    }
    static Practice Touch(double x,double y,double vx){
        var p=new Practice{X=0,Z=-3,VX=vx,Phase=Stage.Incoming};
        p.Path=Flight.Launch(new V3(x,y,-2.7),new V3(0,-2,-1));
        p.Request(Shot.Smash,1,4);Check(p.TryContact(),"reachable");return p;
    }
    static void Deltas(){
        var match=new Singles(true,2,Discipline.MensDoubles);
        match.FriendMatch(1);
        match.Serve(ServeKind.High,match.ServeTarget(ServeKind.High,0,0,false));
        var enc=new SnapshotDelta();var dec=new SnapshotDelta();
        int raw=0,wire=0;
        for(int i=0;i<150;i++){
            match.Step(i%40<20?1:-1,0,false);match.Step(0,-1,false);
            byte[] state=match.Snapshot(2),packet=enc.Encode(state);
            var restored=dec.Decode(packet,state!=packet);
            Check(state.Length==restored.Length,"delta length");
            for(int k=0;k<state.Length;k++)Check(state[k]==restored[k],"delta content");
            raw+=state.Length;wire+=packet.Length;
        }
        Check(wire<raw,"delta compression");
        Console.WriteLine("STATE_BYTES "+wire+"/"+raw);
    }
    static void Main(){
        Deltas();
        var a=Touch(.34,2.23,0);var b=Touch(.87,2.23,0);var c=Touch(1.2,.51,4);
        Check(a.Sweetness>b.Sweetness && a.ReturnFlight().Path[0].V.Norm>b.ReturnFlight().Path[0].V.Norm,"contact");
        Check(c.Rescue && c.Stroke==Shot.Clear && c.Energy==100,"stretch");
        foreach(double vx in new[]{.9,-4,4}){
            var late=new Practice{Z=-3,VX=vx,Phase=Stage.Incoming};
            late.Path=Flight.Launch(new V3(vx==4?1.32:1.2,.51,-2.7),new V3(0,-2,-1));
            Check(!late.Reached,"late, wrong-way or distant lunge");
        }
        var pcm=new float[VoiceFrame.Samples];var result=new float[VoiceFrame.Samples];
        for(int i=0;i<VoiceFrame.Samples;i++)pcm[i]=(float)Math.Sin(.31*i);
        Check(VoiceFrame.Decode(VoiceFrame.Encode(pcm,false),result),"voice");
        for(int i=0;i<VoiceFrame.Samples;i++)Check(Math.Abs(pcm[i]-result[i])<.023,"audio error");
        Four(Discipline.MensDoubles);Four(Discipline.WomensDoubles);Four(Discipline.Mixed);
    }
}

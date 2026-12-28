using System;
using FeatherLine;
class NetChoiceChecks {
    static void Check(bool ok,string msg){if(!ok){Console.WriteLine("FAIL "+msg);Environment.Exit(1);}}
    static void Main(){
        int low=0,push=0,deep=0;
        foreach(Discipline mode in Enum.GetValues(typeof(Discipline)))
        foreach(double depth in new[]{2.2,3.65,5.1,5.6})
        foreach(double height in new[]{.72,1.56,2.41})
        foreach(double length in new[]{1.1,3.6,5.7}){
            var g=new Singles(true,47,mode);
            g.Home.Z=-depth;
            if(g.Doubles)g.Partner.Z=-3;
            var a=g.Away;
            a.Phase=Stage.Incoming;a.X=1;a.Z=-length-.24;
            a.Path=Flight.Launch(new V3(1,height,-length),new V3(0,1,10));
            a.Request(Shot.Drop,-1.8,.62);
            bool flat=g.ProtectNet(a,g.Home);
            Check(a.TryContact(),"contact");
            var f=g.BotReturn(a,4,flat);
            if(depth>5.35 && !g.Doubles){Check(a.AimZ<1,"deep option");deep++;continue;}
            Check(f.Result==Verdict.In && f.Last.P.Z>1.7,"short");
            if(depth<2.85){Check(f.Last.P.Z>4.7,"net guard");push++;}
            else if(f.Last.P.Z<3){Check(f.Clearance<=.28 && f.Last.Time<1.15,"slow");low++;}
        }
        Console.WriteLine("NET_CHOICE_PASS low="+low+" pushed="+push+" deep="+deep);
    }
}

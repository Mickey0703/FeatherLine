using System;
using FeatherLine;

// Compile with WindowsSocket.cs and optionally pass the dedicated test WSS origin.
static class PairRelayChecks {
    static string origin="ws://127.0.0.1:8787";
    static WindowsSocket[] sockets=new WindowsSocket[4];
    static void Assert(bool pass,string name){if(!pass)throw new Exception(name);}
    static byte[] Read(int i){
        var data=new byte[60000];bool text;
        int n=sockets[i].Receive(data,out text);
        Array.Resize(ref data,n);return data;
    }
    static void Lobby(int count,byte kind=11){
        for(int i=0;i<count;i++){
            var p=Read(i);
            Assert(p.Length==48 && p[0]==kind && p[3]==count,"roster");
            if(kind==12)Assert(p[1]==new[]{0,2,1,3}[i] && p[2]==4,"seat");
        }
    }
    static void Single(){
        var code=new Random().Next(100000,1000000);
        using(var a=new WindowsSocket())using(var b=new WindowsSocket()){
            sockets[0]=a;sockets[1]=b;
            a.Connect(new Uri(origin+"/v1/host/"+code));
            Read(0);b.Connect(new Uri(origin+"/v1/join/"+code));
            Assert(System.Text.Encoding.ASCII.GetString(Read(0))=="OFFER","offer");
            a.Send(System.Text.Encoding.ASCII.GetBytes("RELAY"),true);Read(0);Read(1);
            var frame=VoiceFrame.Encode(new float[VoiceFrame.Samples],true);
            b.Send(frame);Assert(VoiceFrame.Decode(Read(0),new float[VoiceFrame.Samples]),"singles voice");
            var h=new Singles();h.FriendMatch(1);var g=new Singles();g.FriendMatch(1);
            h.BeginToss(true);a.Send(h.Snapshot());g.Mirror(Read(1));
            Assert(!g.HomeChooses && g.Toss==TossPhase.Free,"post voice snapshot");
            Console.WriteLine("SINGLE_RELAY_PASS voice and toss");
        }
    }
    static void Main(string[] args){
        if(args.Length>0){
            var test=new Uri(args[0]);
            Assert(test.Scheme=="wss" && test.Host.StartsWith("featherline-test120."),"test endpoint");
            origin=test.GetLeftPart(UriPartial.Authority);
        }
        Single();
        var code=new Random().Next(100000,1000000);
        try{
            for(int i=0;i<4;i++){
                var s=sockets[i]=new WindowsSocket();
                s.Connect(new Uri(origin+"/v2/"+(i==0?"host/":"join/")+code));
                Assert(System.Text.Encoding.ASCII.GetString(Read(i))=="PAIR","join");
                s.Send(KitPacket.Encode("ABCD".Substring(i,1),0,0,0,0,0,0,0,true));Lobby(i+1);
            }
            for(int i=1;i<3;i++){sockets[i].Send(new byte[]{5});Lobby(4);}
            sockets[0].Send(new byte[]{7});Lobby(4);
            for(int i=0;i<4;i++){sockets[i].Send(new byte[]{6});Lobby(4,(byte)(i==3?12:11));}
            var h=new Singles(true,1,Discipline.WomensDoubles);h.FriendMatch(1);
            h.Serve(ServeKind.High,h.ServeTarget(ServeKind.High,0,0,false));
            for(int i=1;i<4;i++){
                int seat=new[]{0,2,1,3}[i];
                var g=new Singles(true,1,Discipline.WomensDoubles);g.FriendMatch(1);
                var body=h.Snapshot(seat);var msg=new byte[body.Length+1];msg[0]=(byte)seat;
                Buffer.BlockCopy(body,0,msg,1,body.Length);sockets[0].Send(msg);
                g.Mirror(Read(i));Assert(g.State==RallyState.Play,"flight");
                sockets[i].Send(g.Controls(1,0,false,false,false,null,0,0));
                var input=Read(0);Assert(input.Length==52 && input[0]==seat,"input");
            }
            var samples=new float[VoiceFrame.Samples];
            sockets[2].Send(VoiceFrame.Encode(samples,false));
            sockets[2].Send(VoiceFrame.Encode(samples,true));
            var team=Read(0);Assert(team[2]==0 && team[3]==1,"team voice");
            foreach(int id in new[]{0,1,3}){
                var voice=Read(id);Assert(voice[2]==1 && voice[3]==1 && VoiceFrame.Decode(voice,samples),"room voice isolation");
            }
            Console.WriteLine("PAIR_RELAY_PASS four clients, swap, mode, votes, snapshots, controls, team and room voice");
        }finally{foreach(var s in sockets)if(s!=null)s.Dispose();}
    }
}

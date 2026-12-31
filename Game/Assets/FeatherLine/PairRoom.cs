using UnityEngine;
using System;

namespace FeatherLine {
    public sealed partial class CourtView {
        bool fourRoom,registeredCard;
        RoomRelay Squad=>link is RoomRelay r && r.Four?r:null;
        readonly PlayerCard[] players=new PlayerCard[4];
        PlayerCard PlayerAt(int row){
            var packet=new byte[9];
            Buffer.BlockCopy(Squad.Roster,6+row*11,packet,0,9);
            if(!KitPacket.Decode(packet,out string tag,out int bits))return null;
            var p=new PlayerCard{tag=tag,hand=bits&1,build=(bits>>1)&3,kit=(bits>>3)&3,
                bat=(bits>>5)&3,line=(bits>>7)&3,tension=(bits>>9)&7,style=bits>>12};
            return p.Valid()?p:null;
        }
        void SquadPanel(float x,float y){
            var r=Squad.Roster;
            Runs(x+42,y+77,620,32,19,Cyan,TextAnchor.MiddleLeft,("房间  ",ui),(RoomCode(link.Invite),roomCodeFont),("      /      "+(r==null?"等待连接":"双打     "+r[3]+" / 4"),ui));
            if(Squad.Surveying){
                Type(x+42,y+185,620,62,"正在测速并选择比赛主机",25,menuFont,Mint,TextAnchor.MiddleCenter);
                Type(x+42,y+258,620,36,"Esc  退出房间",17,ui,Frost,TextAnchor.MiddleCenter);
                return;
            }
            bool ready=false;
            int[] rows={0,0};
            for(int i=0;i<2;i++){
                float left=x+42+318*i;
                Fill(left,y+120,302,139,Alpha(InkBlack,.54f));
                Type(left+16,y+126,266,30,i==0?"A 队":"B 队",17,ui,i==0?Ice:Ivory);
            }
            if(r!=null)for(int i=0;i<r[3];i++){
                int k=4+11*i,t=r[k+1]&1;
                bool me=r[k]==r[1],ok=r[k+1]>=2;
                if(me)ready=ok;
                string name=PlayerAt(i)?.tag;
                float rowY=y+158+rows[t]++*24;
                if(me)Type(x+49+318*t,rowY,13,24,"›",16,latinFont,Mint);
                Runs(x+65+318*t,rowY,267,24,16,me?Mint:Ivory,TextAnchor.MiddleLeft,((r[k]+1)+"   ",latinFont),(name??"连接中",name==null?ui:compactNameFont),(ok?"     已准备":"",ui));
            }
            string[] items={ "切换队伍",ready?"取消准备":"准备","复制房间码","离开房间"};
            for(int i=0;i<items.Length;i++){
                var box=RoomRow(i);
                Edge(box.x,box.y,box.width,box.height,selected==i);
                Type(box.x+18,box.y,570,box.height,items[i],18,ui,selected==i?Ice:Ivory);
            }
            KeyWords(x+42,y+474,620,roomNote!=""?roomNote:rows[0]>2 || rows[1]>2?"人数不平衡，请切换队伍。":"每队两人，准备后尝试 P2P 直连，仅邀请可信好友。",16,Cyan);
        }
        void SquadSelect(){
            if(Squad.Surveying)return;
            if(selected==3){LeaveRoom("");return;}
            if(!Squad.Registered)return;
            roomNote="";
            if(selected<2){
                if(selected==0){ClearTalkers();ReleaseMic();}
                link.Send(new[]{(byte)(5+selected)});
            }
            else {GUIUtility.systemCopyBuffer=link.Invite;roomNote="房间码已复制";}
        }
        // Resolve in canonical seat order, before rotating into each client's view.
        static void PairColours(PlayerCard[] team){
            int a=team[0].kit,b=team[1].kit,c=team[2].kit,d=team[3].kit;
            if(!Clash(a,c) && !Clash(a,d) && !Clash(b,c) && !Clash(b,d))return;
            int best=-1,near=0,far=1;
            for(int i=0;i<KitColors.Length;i++)for(int j=0;j<KitColors.Length;j++){
                if(Clash(i,j))continue;
                int retained=(a==i?1:0)+(b==i?1:0)+(c==j?1:0)+(d==j?1:0);
                int score=retained*10+(a==i?4:0)+(c==j?2:0)+(ContrastKit(i)==j?1:0);
                if(score>best){best=score;near=i;far=j;}
            }
            team[0].kit=team[1].kit=near;
            team[2].kit=team[3].kit=far;
        }
        void LoadTeam(){
            int seat=Squad.Seat,far=seat<2?2:0;
            int[] order={seat,seat^1,far,far+1};
            var roster=new PlayerCard[4];
            for(int i=0;i<4;i++)roster[i]=PlayerAt(i)??throw new FormatException();
            PairColours(roster);
            for(int i=0;i<4;i++)players[i]=roster[order[i]];
            // Distinguish duplicate shirt names in a consistent order on all four screens.
            var names=Array.ConvertAll(players,p=>p.tag);
            for(int i=0;i<4;i++){
                string tag=names[i];
                if(Array.IndexOf(names,tag)==Array.LastIndexOf(names,tag))continue;
                players[i].tag=tag.Substring(0,Math.Min(9,tag.Length))+(char)('A'+order[i]);
            }
            discipline=Discipline.MensDoubles;
        }
        void DressTeam(){
            displayCard=players[0];human.Dress(displayCard);
            opponent.Dress(players[2]);partnerFigure.Dress(players[1]);rivalFigure.Dress(players[3]);
            for(int i=0;i<4;i++)duel.Member(i).LeftHanded=players[i].hand==1;
        }
        int SendState(bool immediate=true){
            if(!Pairs){
                var packet=duel.Snapshot();link.Send(packet);return packet.Length;
            }
            for(byte i=1;i<4;i++){
                // Skip only redundant positional frames, before advancing the delta baseline.
                if(!immediate && NowUI<nextSeatState[i])continue;
                Squad.SendTo(i,duel.Snapshot(i));
                nextSeatState[i]=NowUI+Squad.StateSpacing(i);
            }
            return 0;
        }
    }
}

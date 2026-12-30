using UnityEngine;
namespace FeatherLine {
 public sealed partial class CourtView {
    Flight timedShot;
    float speedAt;
    int lastSpeed;
    bool speedHome;
    string speedName;
    void SpeedHud(){
        if(duel.State==RallyState.Serve){lastSpeed=0;timedShot=null;return;}
        var hitter=duel.Hitter;
        if(hitter.Path!=timedShot && duel.State==RallyState.Play){
            timedShot=hitter.Path;
            int kmh=Singles.SmashSpeed(hitter,timedShot,duel.Service);
            if(kmh>0){lastSpeed=kmh;speedAt=NowUI;speedHome=duel.LastA;speedName=NameOf(hitter);}
        }
        float t=NowUI-speedAt;
        if(!speedReadout || lastSpeed==0 || t>1.6f)return;
        paintAlpha=quiet?1:Mathf.Clamp01(Mathf.Min(t/.1f,(1.6f-t)/.22f));
        float x=26-(quiet?0:18*(1-paintAlpha)),y=54+2*RowHeight+BoardShift;
        Fill(x,y,188,82,Night);Fill(x,y,5,82,TeamColor(speedHome?0:1));
        Type(x+16,y+2,159,29,speedName,18,codeFont,Ice);
        Type(x+15,y+22,90,55,lastSpeed.ToString(),44,scoreFont,Ivory);
        Type(x+104,y+37,75,34,"km/h",16,latinFont,Frost);
        paintAlpha=1;
    }
    // Keep Chinese labels, athlete names, Latin units and numerical runs on one baseline.
    void StatLine(float x,float y,float w,float h,int size,Color color,TextAnchor align,params (string text,Font face)[] parts){
        float length=0;
        foreach(var part in parts)length+=NameWidth(part.text,size,part.face)+2;
        if(align==TextAnchor.MiddleRight)x+=w-length;
        if(align==TextAnchor.MiddleCenter)x+=(w-length)*.5f;
        foreach(var part in parts){
            float width=NameWidth(part.text,size,part.face)+2;
            Type(x,y,width,h,part.text,size,part.face,color);
            x+=width;
        }
    }
    void StatsBoard(bool final,float alpha){
        if(alpha<=0)return;
        paintAlpha=alpha;
        var s=duel.Score;
        var data=final?duel.AllStats:duel.GameStats;
        var a=data.A;var b=data.B;
        float w=836,h=final?730:670,x=(canvasW-w)/2,y=(canvasH-h)/2+24*(1-alpha);
        Fill(0,0,canvasW,canvasH,new Color(0,.02f,.055f,.48f));
        Fill(x,y,w,h,Solid);Fill(x,y,w,3,Ice);
        string title=final?(s.GamesA==2?HomeTeam:AwayTeam)+" 获胜":duel.State==RallyState.Interval?(duel.DeciderBreak?"决胜局间歇 · 交换场地":"局中间歇"):"本局结束 · 交换场地";
        Type(x+25,y+9,520,48,title,26,ui,Ivory);
        if(final)Type(x+535,y+9,275,48,"全场技术统计",22,ui,Ice,TextAnchor.MiddleRight);
        else StatLine(x+535,y+9,275,48,22,Ice,TextAnchor.MiddleRight,("第 "+duel.Number+" 局    ",menuFont),("00:"+duel.Remaining.ToString("00"),scoreFont));
        Fill(x+22,y+65,w-44,78,CompletedCell);
        for(int i=0;i<2;i++){
            float left=x+(i==0?22:w-27);
            Fill(left,y+65,5,78,TeamColor(i));
            DisciplineCard(x+(i==0?23:w-39),y+92,i==0?duel.CallA:duel.CallB);
            Type(x+(i==0?42:w-294),y+65,252,78,i==0?HomeTeam:AwayTeam,Pairs?24:32,brand,Ivory,i==0?TextAnchor.MiddleLeft:TextAnchor.MiddleRight);
        }
        int games=duel.Number;
        for(int j=0;j<games;j++){
            bool done=j<duel.Games.Count;
            int home=done?duel.Games[j].A:s.A,away=done?duel.Games[j].B:s.B;
            float cx=x+w/2+(j-(games-1)*.5f)*95;
            Type(cx-47,y+67,94,30,"第 "+(j+1)+" 局",14,ui,Frost,TextAnchor.MiddleCenter);
            Type(cx-46,y+91,38,43,home.ToString(),28,scoreFont,ScoreColor(home,away,done),TextAnchor.MiddleRight);
            Type(cx-8,y+91,16,43,"–",20,scoreFont,Frost,TextAnchor.MiddleCenter);
            Type(cx+8,y+91,38,43,away.ToString(),28,scoreFont,ScoreColor(away,home,done));
        }
        float top=y+161;
        if(final && chart!=0)CourtCharts(x,top);
        else {
        void Row(string label,string l,string r,float fraction=-1){
            var face=scoreFont;
            const int size=21;
            Type(x+28,top,152,36,l,size,face,Ivory,TextAnchor.MiddleCenter);
            int split=label.IndexOf("   ",System.StringComparison.Ordinal);
            if(split>0 && (label.EndsWith("km/h") || label.EndsWith(" m")))
                StatLine(x+284,top,268,36,17,Frost,TextAnchor.MiddleCenter,(label.Substring(0,split)+" ",ui),(label.Substring(split+3),latinFont));
            else Type(x+284,top,268,36,label,17,ui,Frost,TextAnchor.MiddleCenter);
            Type(x+w-180,top,152,36,r,size,face,Ivory,TextAnchor.MiddleCenter);
            if(fraction>=0){
                Fill(x+182,top+16,97,4,LiveCell);Fill(x+w-279,top+16,97,4,LiveCell);
                float progress=quiet?1:Mathf.SmoothStep(0,1,alpha);
                float left=97*fraction*progress,right=97*(1-fraction)*progress;
                Fill(x+279-left,top+16,left,4,Ice);
                Fill(x+w-279,top+16,right,4,Ice);
            }
            top+=37;
        }
        void Pair(string label,int l,int r){
            Row(label,l.ToString(),r.ToString(),l+r==0?-1:(float)l/(l+r));
        }
        Pair(final?"总得分":"本局得分",final?duel.TotalA:s.A,final?duel.TotalB:s.B);
        Pair("制胜分",a.Winners,b.Winners);
        Row("制胜分   前场 / 中场 / 后场",a.Front+" / "+a.Middle+" / "+a.Rear,b.Front+" / "+b.Middle+" / "+b.Rear);
        Pair("受迫失误",a.Forced,b.Forced);
        Pair("非受迫失误",a.Unforced,b.Unforced);
        Pair("杀球次数",a.Smashes,b.Smashes);
        Row("最高杀速   km/h",a.Smashes==0?"–":a.Peak.ToString(),b.Smashes==0?"–":b.Peak.ToString());
        Row("平均杀速   km/h",a.Smashes==0?"–":a.Average.ToString(),b.Smashes==0?"–":b.Average.ToString());
        Row("跑动距离   m",a.Metres.ToString("F1"),b.Metres.ToString("F1"));
        Row("本局局点兑现",s.Conversion(true,false),s.Conversion(false,false));
        if(final)Row("全场局点兑现",s.Conversion(true,true),s.Conversion(false,true));
        Fill(x+26,top+5,w-52,1,Hairline);
        string mean=((double)data.Shots/System.Math.Max(1,data.Rallies)).ToString("F1");
        if(final && !duel.Friends && !watching && !Pairs)
            StatLine(x,top+10,w,42,18,Ice,TextAnchor.MiddleCenter,("最长回合",ui),(data.Longest.ToString(),scoreFont),("拍      平均每分",ui),(mean,scoreFont),("拍      诱导误判",ui),(duel.Brain.WrongSteps.ToString(),scoreFont),("次",ui));
        else StatLine(x,top+10,w,42,18,Ice,TextAnchor.MiddleCenter,("最长回合",ui),(data.Longest.ToString(),scoreFont),("拍      平均每分",ui),(mean,scoreFont),("拍",ui));
        }
        if(final){
            string hints=duel.Friends?"":watching || Pairs?"V 逐分回放":"C 教练建议      V 逐分回放";
            if(!duel.ReadyHome && duel.Film.Highlight(-1,1)>=0)hints+="      G 精彩回放";
            Keys(x,y+h-105,w,38,"Tab "+(chart==0?"落点分布":chart==1?"跑位热力图":"技术统计")+"      "+hints,18,ui,Frost,TextAnchor.MiddleCenter);
        }else Fill(x,y+h-4,w*Mathf.Clamp01(1-(float)(duel.Timer-Singles.BreakIntro)/duel.BreakSeconds),4,Mint);
        string prompt=final?(touring?(saveFailed?FailedPrompt:"Enter 返回巡回赛"):campusPlay?CampusPrompt:duel.Friends?(duel.ReadyHome?"等待好友     Esc 退出":"Enter 再来一场     Esc 退出"):"Enter 再来一场     F1 训练     Esc 主菜单"):duel.Friends && duel.ReadyHome?"等待好友":"Enter 提前继续";
        Keys(x,y+h-60,w,40,prompt,19,ui,Ivory,TextAnchor.MiddleCenter);
        paintAlpha=1;
    }
 }
}

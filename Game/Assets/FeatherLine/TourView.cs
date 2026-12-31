using System;
using System.IO;
using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    WorldTour tour;
    bool touring,watching,tourBlocked;
    int tourRow,tourMatch,nearId,farId,watchSpeed=1,tourTab,historyYear;
    string nearRank,farRank;
    string tourNote="";
    string TourFile=>Path.Combine(checkFolder??Application.persistentDataPath,"tour-"+activeSlot+".json");
    WorldTour ReadTour(string path){
        try{
            if(!File.Exists(path))return null;
            string raw=File.ReadAllText(path);
            var t=JsonUtility.FromJson<WorldTour>(raw);
            if(t!=null && t.version==1){
                var old=JsonUtility.FromJson<Tour094>(raw);
                if(JsonUtility.ToJson(old)!=raw || Decode(old.card)==null)return null;
                return WorldTour.Upgrade(old);
            }
            return t!=null && t.Valid() && Decode(t.card)!=null && JsonUtility.ToJson(t)==raw?t:null;
        }catch(Exception e) when(e is ArgumentException || e is IOException || e is UnauthorizedAccessException){return null;}
    }
    void BackupLegacy(WorldTour next){
        if(next.legacyStops==0 || File.Exists(TourFile+".v094"))return;
        foreach(string path in new[]{TourFile,TourFile+".bak"}){
            if(!File.Exists(path) || ReadTour(path)==null)continue;
            var old=JsonUtility.FromJson<Tour094>(File.ReadAllText(path));
            if(old.version!=1 || old.athlete!=next.athlete)continue;
            File.Copy(path,TourFile+".v094");
            break;
        }
    }
    bool WriteTour(WorldTour next){
        string file=TourFile,temp=file+".tmp";
        try{
            BackupLegacy(next);
            string raw=JsonUtility.ToJson(next);
            File.WriteAllText(temp,raw);
            if(ReadTour(temp)==null || File.ReadAllText(temp)!=raw)throw new IOException("Invalid tour");
            if(File.Exists(file)){
                var previous=ReadTour(file);
                if(previous!=null && File.ReadAllText(file)==raw)File.Delete(temp);
                else File.Replace(temp,file,previous!=null?file+".bak":null);
            }
            else File.Move(temp,file);
            tour=next;tourNote="进度已保存";return true;
        }catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){
            tourNote="保存失败，请检查磁盘空间和写入权限。";Debug.LogWarning(e.Message);return false;
        }
    }
    void EnterTour(){
        tourNote="";tourTab=tourRow=0;tourBlocked=false;
        tour=ReadTour(TourFile);
        if(tour==null){
            tour=ReadTour(TourFile+".bak");
            if(tour!=null)tourNote="已从备份恢复巡回赛。";
            else if(File.Exists(TourFile)||File.Exists(TourFile+".bak")){
                tourBlocked=true;tourNote="存档无法读取，已保留文件。请切换工坊档案。";
            }else{
                var school=ReadSeason(SeasonPath)??ReadSeason(SeasonPath+".bak");
                bool pro=school!=null && school.Done && school.pro;
                string card=pro?school.card:JsonUtility.ToJson(activeCard);
                tour=WorldTour.Start(Decode(card).tag,card,UnityEngine.Random.Range(1,1000000),school);
                tourNote=pro?"已沿用校队球员的装备、技术和余额。":"本次以外卡球员身份参赛，沿用当前工坊配置。";
            }
        }
        if(tour!=null){ResetTourPage();if(tour.legacyStops>tour.champions.Length && tourNote=="")tourNote="旧档沿用本站签表，赛季分从本站起算。";activeCard=Decode(tour.card);human.Dress(activeCard);}
        SetVenue(tour==null?-1:tour.Stop);
        Open(Page.Tour);
    }
    void ReturnTour(){
        touring=watching=false;saveFailed=false;
        activeCard=Decode(tour.card);human.Dress(activeCard);
        if(stands!=null)stands.Stop();
        ResetTourPage();SetVenue(tour.Stop);Open(Page.Tour);
    }
    void LeaveTour(){
        SetVenue(-1);touring=watching=false;tour=null;activeCard=LoadCard(activeSlot);human.Dress(activeCard);Open(Page.Home);
    }
    void StartTourMatch(){
        if(tour==null || !WriteTour(tour))return;
        BeginTourFixture();
    }
    void BeginTourFixture(){
        SetVenue(tour.Stop);
        tourMatch=tour.serial;tourRound=tour.RoundIndex(tour.match);nearId=tour.Near;farId=tour.Far;
        var ranking=tour.Order();
        nearRank="("+(Array.IndexOf(ranking,nearId)+1)+")";
        farRank="("+(Array.IndexOf(ranking,farId)+1)+")";
        watching=!tour.PlayerMatch;touring=true;watchSpeed=1;saveFailed=false;discardUntil=-1;
        if(watching){
            activeCard=new PlayerCard{tag=tour.names[nearId],kit=nearId%4,style=nearId%3};
            human.Dress(activeCard);
        }
        Begin(true);
    }
    void SimTour(bool toPlayer){
        var next=JsonUtility.FromJson<WorldTour>(JsonUtility.ToJson(tour));
        int stop=next.champions.Length;
        do{
            if(!next.Simulate(next.serial))return;
        }while(toPlayer && !next.PlayerMatch && next.champions.Length==stop);
        if(WriteTour(next)){SetVenue(tour.Stop);ResetTourPage();}
    }
    void SaveTourResult(){
        discardUntil=-1;
        var next=JsonUtility.FromJson<WorldTour>(JsonUtility.ToJson(tour));
        saveFailed=!next.Settle(tourMatch,duel.Score.GamesA,duel.Score.GamesB,duel)||!WriteTour(next);
    }
    bool FinishTour(){
        if(duel.State!=RallyState.Final)return false;
        bool enter=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
        if(tour.serial==tourMatch && (!saveFailed||enter)){
            SaveTourResult();
            return true;
        }
        if(DiscardResult()){ReturnTour();return true;}
        if(duel.Timer<.82)UpdateRally(Math.Min(.05,Time.deltaTime),0,0,false);
        else if(!saveFailed && (enter||Input.GetKeyDown(KeyCode.Escape)))ReturnTour();
        return true;
    }
    readonly string[] tourPages={"本站签表","世界排名","赛事新闻","历届冠军","职业生涯","交手记录"};
    readonly string[] prepNames={"","专项训练","休整","理疗恢复"};
    int tourRound,drawPage,rankPage,opponentPage,recordPage;
    bool preparing;
    void ResetTourPage(){
        tourRow=0;preparing=false;drawPage=tour.match/8;rankPage=recordPage=0;
        historyYear=tour.leaders.Length;
        opponentPage=tour.PlayerMatch?tour.Far:tour.meetings.Length>0?tour.meetings[tour.meetings.Length-1].rival:1;
    }
    int TourRows=>tourBlocked?1:4;
    Rect TourButton(int i)=>new Rect(CampusX+36,CampusY+426+i*62,460,53);
    Rect TourTabBox(int i)=>new Rect(CampusX+545+i*123,CampusY+34,118,54);
    void TourAction(int row){
        if(preparing){
            if(row==3){preparing=false;tourRow=2;tourNote="";return;}
            var next=JsonUtility.FromJson<WorldTour>(JsonUtility.ToJson(tour));
            if(!next.Prepare(row+1)){
                tourNote=row==0 && tour.skill>=40?"技术已达上限。":row==0 && tour.fatigue>80?"疲劳过高，请先休息。":
                    row>0 && tour.fatigue==0?"体力充足，无需恢复。":"余额不足。";return;
            }
            if(WriteTour(next)){preparing=false;tourRow=0;tourNote="已完成"+prepNames[row+1]+"，本场备战结束。";}
            return;
        }
        if(row==TourRows-1){LeaveTour();return;}
        if(row==0)StartTourMatch();
        else if(row==2 && tour.PlayerMatch){
            tourTab=4;
            if(tour.prepared!=0){tourNote="本场已完成"+prepNames[tour.prepared]+"。";return;}
            preparing=true;tourRow=0;tourNote="每场只能安排一次，确认后立即保存。";
        }else SimTour(row==2);
    }
    void TurnTourPage(int d){
        if(tourTab==0 && tour.Size==16)drawPage=1-drawPage;
        if(tourTab==1)rankPage=(rankPage+d+4)%4;
        if(tourTab==3)historyYear=Mathf.Clamp(historyYear+d,0,tour.leaders.Length);
        if(tourTab==5){opponentPage=1+(opponentPage-1+d+15)%15;recordPage=0;}
    }
    void TourInput(){
        Lobby();Measure();
        bool Key(KeyCode k)=>Input.GetKeyDown(k);
        if(Key(KeyCode.Escape)){TourAction(TourRows-1);return;}
        if(!tourBlocked && !preparing){
            if(Key(KeyCode.LeftArrow)||Key(KeyCode.Q))tourTab=(tourTab+5)%6;
            if(Key(KeyCode.RightArrow)||Key(KeyCode.E)||Key(KeyCode.Tab))tourTab=(tourTab+1)%6;
            if(Key(KeyCode.PageUp)||Input.mouseScrollDelta.y>0)TurnTourPage(-1);
            else if(Key(KeyCode.PageDown)||Input.mouseScrollDelta.y<0)TurnTourPage(1);
            if(tourTab==5 && Key(KeyCode.R))recordPage++;
        }
        int d=MenuStep();
        tourRow=(tourRow+TourRows+d)%TourRows;
        if(Key(KeyCode.Return)||Key(KeyCode.KeypadEnter)){TourAction(tourRow);return;}
        bool click=Input.GetMouseButtonDown(0);var m=Input.mousePosition;
        if(!click && (m-lastMouse).sqrMagnitude<1)return;
        lastMouse=m;var pos=new Vector2(m.x/unit,canvasH-m.y/unit);
        if(!preparing && !tourBlocked && click){
            for(int i=0;i<6;i++)if(TourTabBox(i).Contains(pos))tourTab=i;
            if(tourTab==5 && new Rect(CampusX+1080,CampusY+610,180,63).Contains(pos))recordPage++;
        }
        for(int i=0;i<TourRows;i++)if(TourButton(i).Contains(pos)){
            tourRow=i;if(click)TourAction(i);return;
        }
    }
    string RivalLine(int id){
        int s=tour.streak[id];
        return tour.wins[id]+tour.losses[id]==0?"首次交手":tour.wins[id]+" 胜 "+tour.losses[id]+" 负"+
            (Math.Abs(s)<2?"":"    "+Math.Abs(s)+(s>0?" 连胜":" 连败"));
    }
    void TourPanel(){
        float x=CampusX,y=CampusY;
        Fill(x,y,1304,800,Solid);Glow(x,y,146,Wire,.7f);
        void Line(float dx,float dy,string value,int size,Color ink,Font face=null){
            face??=ui;
            float w=dx<520?504-dx:1274-dx;
            if(dy==747 || dy==372)Keys(x+dx,y+dy,w,39,value,size,face,ink);
            else {
                while(size>13 && NameWidth(value,size,face)>w)size--;
                Type(x+dx,y+dy,w,39,value,size,face,ink);
            }
        }
        Line(36,37,"国际巡回赛",32,Ivory,chineseTitle);
        Line(36,698,tourNote,16,Ice);
        Line(36,747,"↑ ↓ 选择     Enter 确认     Esc 返回",16,Frost);
        var t=tour;
        for(int i=0;i<TourRows;i++){
            var r=TourButton(i);
            string label=tourBlocked?"返回主菜单":preparing?
                new[]{"专项训练    技术 +1   疲劳 +20    花费 150","休整    疲劳 −25    免费","理疗恢复    疲劳 −55    花费 250","取消备战"}[i]:
                i==3?"返回主菜单":i==0?(t.PlayerMatch?"开始比赛":"观战"):i==1?"模拟本场":
                !t.PlayerMatch?"模拟至本人出场或本站结束":t.prepared==0?"赛前备战":"已备战    "+prepNames[t.prepared];
            Edge(r.x,r.y,r.width,r.height,tourRow==i);
            Type(r.x+20,r.y,420,r.height,label,19,ui,tourRow==i?Wire:Ivory);
        }
        if(tourBlocked)return;
        Fill(x+520,y+36,1,724,Hairline);
        Line(36,110,t.Year+" 赛季     第 "+(t.Stop+1)+" / 6 站     "+t.Size+" 人",19,Frost);
        Line(36,158,WorldTour.Stops[t.Stop],31,Wire,menuFont);
        Runs(x+36,y+222,468,39,19,Ivory,TextAnchor.MiddleLeft,(WorldTour.Round(t.RoundIndex(t.match))+"    ",ui),(t.names[t.Near],playerNameFont),("  vs  ",latinFont),(t.names[t.Far],playerNameFont));
        Line(36,274,"胜者积分 +"+t.Award+"      胜奖 "+(t.Award*5),18,Frost);
        Runs(x+36,y+324,468,39,18,Ice,TextAnchor.MiddleLeft,(t.names[0],playerNameFont),("    世界第 ",ui),((Array.IndexOf(t.Order(),0)+1).ToString(),rankingFont),(" 名    余额 "+t.cash,ui));
        Line(36,372,t.PlayerMatch?"对阵 "+t.names[t.Far]+"    "+RivalLine(t.Far):
            t.Stop==5 && Array.IndexOf(t.draw,0)<0?"本赛季未入围上海总决赛，可观战或模拟。":"观战时按 Tab 换机位，按 X 加速，按 V 回放。",16,Frost);
        for(int i=0;i<6;i++){
            var box=TourTabBox(i);
            Type(box.x,box.y,box.width,box.height,tourPages[i],19,ui,i==tourTab?Wire:Frost,TextAnchor.MiddleCenter);
            if(tourTab==i)Glow(box.x,box.yMax,box.width,Wire,.5f);
        }
        string tip="← → 切换页面";
        if(tourTab==0){
            int start=drawPage*8;
            for(int i=start;i<Math.Min(start+8,t.scores.Length);i++){
                int a=t.draw[2*i],b=t.draw[2*i+1];float top=135+(i-start)*59;
                if(i==t.MatchIndex)Edge(x+556,y+top-7,687,51,true);
                Line(577,top,WorldTour.Round(t.RoundIndex(i)),18,i==t.MatchIndex?Wire:Frost);
                Line(708,top,a<0?"待定":t.names[a],18,a==0?Ice:Ivory,a<0?ui:playerNameFont);
                Line(904,top,i<t.MatchIndex?t.scores[i]/10+" : "+t.scores[i]%10:"vs",19,Frost,i<t.MatchIndex?scoreFont:latinFont);
                Line(995,top,b<0?"待定":t.names[b],18,b==0?Ice:Ivory,b<0?ui:playerNameFont);
            }
            Line(572,640,t.champions.Length==0?"首站比赛尚未结束。":"上一站冠军    "+t.champions[t.champions.Length-1],18,Ice);
            if(t.Size==16)tip+="     Page Up / Page Down 翻签表    "+(drawPage+1)+" / 2";
        }else if(tourTab==1){
            bool race=rankPage>=2;
            int[] columns={560,618,787,868,960,1043,1120};
            string[] headers={"排名","球员","协会","打法",race?"赛季分":"积分","冠军","交手胜负"};
            for(int i=0;i<columns.Length;i++)Line(columns[i],114,headers[i],17,Frost);
            var order=t.Order(race);
            for(int j=0;j<8;j++){
                int k=j+rankPage%2*8,i=order[k];float top=166+j*55;var ink=i==0?Wire:Ivory;
                Line(columns[0],top,(k+1).ToString("00"),18,ink,rankingFont);Line(columns[1],top,t.names[i],16,ink,playerNameFont);
                Line(columns[2],top,WorldTour.Countries[WorldTour.Association(i)],18,ink);
                Line(columns[3],top,i==0?options[5][activeCard.style]:WorldTour.Styles[WorldTour.Style(i)],17,ink);
                Line(columns[4],top,(race?t.race[i]:t.points[i]).ToString(),18,ink,scoreFont);Line(columns[5],top,t.titles[i].ToString(),18,ink,scoreFont);
                Line(columns[6],top,i==0?"-":t.wins[i]+" / "+t.losses[i],17,ink,scoreFont);
            }
            Line(572,638,race?"上海资格    前五站赛季分前八名入围。":"世界排名    赛季结束后保留一半积分。",18,Ice);
            tip+="     Page Up / Page Down 世界榜与赛季榜    "+(rankPage+1)+" / 4";
        }else if(tourTab==2){
            if(t.serial==0)Line(576,142,"首场比赛结束后，这里会显示最新赛果。",19,Frost);
            for(int i=0;i<Math.Min(t.serial,t.news.Length);i++){
                var lines=t.news[i].Split('\n');
                Line(558,120+71*i,lines[0],17,i==0?Wire:Ivory);
                if(lines.Length>1)Line(558,149+71*i,lines[1],15,Ice);
            }
        }else if(tourTab==3){
            Line(574,132,(2028+historyYear)+" 赛季",24,Wire,menuFont);
            for(int i=0;i<WorldTour.Stops.Length;i++){
                int k=historyYear*6+i;
                Line(574,203+i*64,WorldTour.Stops[i],19,Frost);
                Line(945,203+i*64,k<t.champions.Length?t.champions[k]:"尚未决出",19,Ivory);
            }
            if(historyYear<t.leaders.Length)Line(574,635,"年终世界第一    "+t.leaders[historyYear],20,Ice);
            if(historyYear<t.seasons.Length && !string.IsNullOrEmpty(t.seasons[historyYear]))Line(574,684,t.seasons[historyYear],17,Ivory);
            tip+="     Page Up / Page Down 切换赛季";
        }else if(tourTab==4){
            Runs(x+566,y+129,708,39,25,Wire,TextAnchor.MiddleLeft,(t.names[0],playerNameFont),("    /    "+t.Year+" 赛季",menuFont));
            Line(566,201,"技术    "+t.skill+" / 40         疲劳    "+t.fatigue+" / 100         余额    "+t.cash,20,Ivory);
            Line(566,260,"比赛奖金  "+t.prizeMoney+"      目标奖金  "+t.goalMoney+"      备战支出  "+t.expenses,18,Frost);
            Fill(x+566,y+326,678,1,Hairline);
            Line(566,351,"赛季目标",22,Ice,menuFont);
            Line(566,408,"赢得三场比赛      "+Math.Min(3,t.yearWins)+" / 3      奖金 500",19,Ivory);
            Line(566,463,"夺得首个冠军      "+Math.Min(1,t.seasonTitles)+" / 1      奖金 1000",19,Ivory);
            var order=t.Order(true);
            string spot=t.Stop==5?(Array.IndexOf(t.draw,0)>=0?"已入围":"未入围"):"第八名  "+t.race[order[7]]+" 分";
            Line(566,520,"上海资格     赛季分 "+t.race[0]+"     第 "+(Array.IndexOf(order,0)+1)+" 名     "+spot,19,Wire);
            Line(566,604,"每场可备战一次。技术提高杀球速度，疲劳影响赛季模拟。",17,Frost);
            Line(566,648,"每站结束恢复 36 点疲劳，休赛期完全恢复。",17,Frost);
        }else{
            int id=opponentPage;
            Runs(x+566,y+116,708,39,25,Wire,TextAnchor.MiddleLeft,(t.names[id],playerNameFont),("    /    "+WorldTour.Styles[WorldTour.Style(id)],menuFont));
            Line(566,173,RivalLine(id),20,Ivory);
            int recent=0;
            for(int i=t.meetings.Length-1;i>=0 && recent<5;i--){
                var past=t.meetings[i];if(past.rival!=id)continue;
                float left=x+1208-42*recent++;
                bool win=past.won>past.lost;
                Fill(left,y+176,34,33,win?Ice:CompletedCell);
                Type(left,y+176,34,33,win?"胜":"负",16,ui,win?Panel:Ivory,TextAnchor.MiddleCenter);
            }
            if(recent>0)Line(912,173,"近期",16,Frost);
            string read=t.meetCount[id]==0?"还没有足够的回球记录。模拟比赛只记录赛果。":
                "对手观察到的习惯   /   "+t.meetCount[id]+" 场实战    "+(Math.Abs(t.shortBias[id])<.2?"长短均衡":t.shortBias[id]>0?"多打前场":"多打中后场")+"    "+
                (Math.Abs(t.lateral[id])<.2?"左右均衡":t.lateral[id]<0?"常压对手左路":"常压对手右路");
            Line(566,225,read,17,Ice);
            var scout=Scouting.Tour(id);
            Line(566,257,"进攻 "+scout.Attack+"     网前 "+scout.Net+"     预判 "+scout.Read+"     关键分   "+scout.ClosePlan,17,Ivory);
            Fill(x+566,y+297,678,1,Hairline);
            int count=0,finals=0,deciders=0;
            foreach(var m in t.meetings)if(m.rival==id){
                count++;if(m.round==6)finals++;if(m.won+m.lost==3)deciders++;
            }
            int pages=Math.Max(1,(count+3)/4);recordPage%=pages;
            int seen=0;
            for(int i=t.meetings.Length-1;i>=0;i--){
                var m=t.meetings[i];if(m.rival!=id)continue;
                int row=seen++-recordPage*4;if(row>=4)break;if(row<0)continue;
                float top=309+row*76;
                Line(566,top,m.year+"  "+WorldTour.Stops[m.stop]+"    "+WorldTour.Round(m.round),17,m.round==6?Wire:Ivory);
                Line(1060,top,(m.won>m.lost?"胜   ":"负   ")+m.won+" : "+m.lost,18,m.won>m.lost?Ice:Coral);
                Line(566,top+29,m.simulated?"模拟比赛":m.games,16,Frost);
            }
            if(count==0)Line(566,324,t.wins[id]+t.losses[id]>0?"旧档只保留了累计胜负。":"尚无逐场记录。",18,Frost);
            if(pages>1)Line(1090,622,"下一页   "+(recordPage+1)+" / "+pages,17,Ice);
            if(count>0)Line(566,627,"决赛交锋 "+finals+" 次     打满三局 "+deciders+" 次",17,Ice);
            tip+="     Page Up / Page Down 换对手     R 翻记录";
        }
        Line(572,747,tip,16,Frost);
    }
 }
}

using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    Discipline discipline;
    bool playFront;
    int lastEvent;
    bool Submenu=>page==Page.Quick || page==Page.Career;
    bool PreviewWoman=>selected==1 || selected==3 || selected==4 && playFront;
    static readonly string[] eventNames={"男单比赛","女单比赛","男双比赛","女双比赛","混双比赛"};
    static readonly string[] eventCodes={"MS","WS","MD","WD","XD"};
    static readonly string[] eventNotes={
        "后场起跳重杀，跟进封网","拉开四角，变速吊对角","抢接发，平抽压中路","并肩防守，挡网转反攻","前场拦截，后场下压"
    };
    static readonly string[] paths={"校队生涯","国际巡回赛"};
    static readonly string[] pathNotes={"从十周校队选拔打到职业资格赛","参加六站赛事，争夺年终总决赛席位"};
    Rect SubRow(int index){
        float y=canvasH*.5f;
        if(index==Rows-1)return new Rect(88,y+276,166,50);
        return page==Page.Quick?new Rect(88,y-194+index*89,558,82):new Rect(88,y-155+index*146,558,130);
    }
    Rect MixedSwitch(){
        var r=SubRow(4);
        return new Rect(r.xMax-193,r.y+14,169,54);
    }
    void BackFromSubmenu(){
        int parent=page==Page.Quick?0:4;
        Open(Page.Home);selected=parent;
    }
    void SelectSubmenu(int index){
        if(index==Rows-1){BackFromSubmenu();return;}
        if(page==Page.Career){
            if(index==0)EnterCampus();else EnterTour();
            return;
        }
        lastEvent=index;discipline=(Discipline)(index+1);
        Begin(true);
    }
    void SelectionPanel(){
        bool quick=page==Page.Quick;
        float y=canvasH*.5f;
        Retarget();
        Type(88,y-362,500,34,quick?"QUICK MATCH":"CAREER",20,codeFont,Wire);
        Type(86,y-325,560,93,quick?"快速比赛":"生涯模式",61,ui,Ivory,TextAnchor.MiddleLeft,true);
        Fill(88,y-219,558,1,Hairline);Glow(88,y-219,86,Wire);
        if(quick)Type(356,y-294,290,46,levels[difficulty]+"    /    "+(professional?"专业模式":"标准模式"),18,ui,Frost,TextAnchor.MiddleRight);
        for(int i=0;i<Rows-1;i++){
            Rect r=SubRow(i);
            float f=Focus(i),x=r.x+8*f,cy=r.center.y;
            bool hot=i==selected;
            if(f>0){
                Art(chassis,r.x,r.y,r.width,r.height,Alpha(Night,f));
                Art(charge,r.x,r.y,r.width,r.height,Alpha(FocusSurface,.72f*f));
                Fill(r.x,r.y,4,r.height,Alpha(Wire,f));
            }
            if(quick)Type(x+19,cy-20,56,40,eventCodes[i],25,brand,hot?Wire:Frost,TextAnchor.MiddleCenter);
            else Art(marks[i==0?14:7],x+23,cy-19,38,38,hot?Wire:Frost);
            Type(x+94,cy-(quick?36:44),398,42,quick?eventNames[i]:paths[i],quick?26:32,ui,hot?Color.white:Ivory,TextAnchor.MiddleLeft,true);
            Type(x+94,cy+(quick?5:10),395,30,quick?eventNotes[i]:pathNotes[i],17,ui,hot?Ice:Frost);
            if(quick && i==4 && hot){
                var b=MixedSwitch();Fill(b.x,b.y,b.width,b.height,Alpha(InkBlack,.63f));
                Keys(b.x,b.y,b.width,b.height,playFront?"←  女 · 前场  →":"←  男 · 后场  →",17,ui,Wire,TextAnchor.MiddleCenter);
            }else if(hot)Type(r.xMax-58,cy-23,43,46,"›",34,ui,Wire,TextAnchor.MiddleCenter);
        }
        var backRow=SubRow(Rows-1);
        bool backHot=selected==Rows-1;
        Art(marks[17],backRow.x+4,backRow.y+13,24,24,backHot?Wire:Frost);
        Type(backRow.x+42,backRow.y,120,backRow.height,"返回首页",20,ui,backHot?Wire:Frost);
        Keys(88,canvasH-84,730,38,"↑ ↓   选择      Enter   确认      "+(quick && selected==4?"← →   切换位置      ":"")+"Esc   返回",17,ui,Ivory);
    }
 }
}

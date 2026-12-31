using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    Discipline discipline;
    int lastEvent;
    bool Submenu=>page==Page.Quick || page==Page.Career || page==Page.PracticeMenu;
    static string FormatName(Discipline mode)=>mode==Discipline.MensDoubles?"双打比赛":"单打比赛";
    static readonly string[] eventCodes={"S","D"};
    static readonly string[] eventNotes={"独自掌控全场，变换落点与进攻节奏","与 AI 搭档轮转补位，争夺中前场主动权"};
    static readonly string[] paths={"校队生涯","国际巡回赛"};
    static readonly string[] pathNotes={"从十周校队选拔打到职业资格赛","参加六站赛事，争夺年终总决赛席位"};
    Rect SubRow(int index){
        float y=canvasH*.5f;
        if(index==Rows-1)return new Rect(88,y+276,166,50);
        return page==Page.PracticeMenu?new Rect(88,y-194+index*89,558,82):new Rect(88,y-155+index*146,558,130);
    }
    void BackFromSubmenu(){
        int parent=page==Page.Quick?0:page==Page.PracticeMenu?1:4;
        Open(Page.Home);selected=parent;
    }
    void SelectSubmenu(int index){
        if(index==Rows-1){BackFromSubmenu();return;}
        if(page==Page.PracticeMenu){
            if(index==0)Begin(false);else StartLesson(index);
            return;
        }
        if(page==Page.Career){
            if(index==0)EnterCampus();else EnterTour();
            return;
        }
        lastEvent=index;discipline=index==0?Discipline.MensSingles:Discipline.MensDoubles;
        Begin(true);
    }
    void SelectionPanel(){
        bool trainingPage=page==Page.PracticeMenu,quick=page==Page.Quick;
        float y=canvasH*.5f;
        Retarget();
        Type(88,y-362,500,34,trainingPage?"TRAINING":quick?"QUICK MATCH":"CAREER",17,latinFont,Wire);
        Type(86,y-325,560,93,trainingPage?"训练中心":quick?"快速比赛":"生涯模式",61,chineseTitle,Ivory,TextAnchor.MiddleLeft);
        Fill(88,y-219,558,1,Hairline);Glow(88,y-219,86,Wire);
        if(quick && !trainingPage)Type(356,y-294,290,46,levels[difficulty]+"    /    "+(professional?"专业模式":"标准模式"),18,ui,Frost,TextAnchor.MiddleRight);
        for(int i=0;i<Rows-1;i++){
            Rect r=SubRow(i);
            float f=Focus(i),x=r.x+(quiet?0:8*f),cy=r.center.y;
            bool hot=i==selected;
            if(f>0){
                Art(fade,r.x,r.y,r.width,r.height,Alpha(FocusSurface,.75f*f));
                Fill(r.x,r.y+8,3,r.height-16,Alpha(Wire,f));
                if(pressedInside && pressedRow==i)Fill(r.x+3,r.y,r.width-3,r.height,new Color32(179,214,242,29));
            }
            if(quick || trainingPage)Type(x+19,cy-20,56,40,trainingPage?"0"+(i+1):eventCodes[i],21,latinFont,hot?Wire:Frost,TextAnchor.MiddleCenter);
            else Art(marks[i==0?14:7],x+23,cy-19,38,38,hot?Wire:Frost);
            Type(x+94,cy-(trainingPage?36:44),398,42,trainingPage?lessonNames[i]:quick?FormatName(i==0?Discipline.MensSingles:Discipline.MensDoubles):paths[i],(trainingPage?24:29)+Mathf.RoundToInt(2*f),menuFont,hot?Color.white:Ivory,TextAnchor.MiddleLeft);
            Type(x+94,cy+(trainingPage?5:10),395,30,trainingPage?lessonNotes[i]:quick?eventNotes[i]:pathNotes[i],17,ui,hot?Ivory:Secondary);
            if(hot)Type(r.xMax-58,cy-23,43,46,"›",34,ui,Wire,TextAnchor.MiddleCenter);
        }
        var backRow=SubRow(Rows-1);
        bool backHot=selected==Rows-1;
        Art(marks[17],backRow.x+4,backRow.y+13,24,24,backHot?Wire:Frost);
        Type(backRow.x+42,backRow.y,120,backRow.height,"返回首页",20,ui,backHot?Wire:Frost);
        Keys(88,canvasH-84,730,38,"↑ ↓   选择      Enter   确认      Esc   返回",17,ui,Ivory);
    }
 }
}

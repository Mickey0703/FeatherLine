using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    static readonly string[] lessonNames={"自由训练","局点防守","拉吊结合","并肩防守","前后轮转"};
    static readonly string[] lessonNotes={"七种发球机练习，自由切换落点","13 比 14 落后，救回局点","先压底线，再调动对手到网前","与搭档分守两侧，接住对方下压","后场进攻后，为搭档留出封网空间"};
    static readonly string[] objectives={"赢下这一分","赢下这一分，追至 14 平","先用高远球压至后场，再放一拍网前球","两人左右分防，挡回杀球后赢下这一分","后场下压，与搭档形成前后站位并得分"};
    int lesson,attempt;
    Singles recordedMatch;
    bool fromServe,waitingForStart,finishedLesson,passedLesson;
    double savedLag;
    bool InLesson=>lesson>0 || recordedMatch!=null;
    void StartLesson(int id){
        lesson=id;attempt=0;
        discipline=id<3?Discipline.MensSingles:Discipline.MensDoubles;
        Begin(true);ResetLesson();
    }
    void StartRetry(bool whole){
        recordedMatch=duel;savedLag=lag;fromServe=whole;viewing=false;
        ResetLesson();
    }
    void ResetLesson(){
        if(recordedMatch!=null)duel=recordedMatch.RetryPoint(playhead,fromServe);
        else{
            ResetMatch(1300+attempt);
            if(duel.Doubles)duel.Partner.LeftHanded=duel.RivalPartner.LeftHanded=true;
            Equip(duel.Home);
            duel.Scenario(lesson,attempt);
        }
        duel.Show=Segment.Live;
        practice=duel.Home;lag=0;ResetAim();lastMouse=Input.mousePosition;
        finishedLesson=passedLesson=false;waitingForStart=true;
        Present(true);
    }
    void ExitLesson(){
        if(recordedMatch!=null){
            duel=recordedMatch;recordedMatch=null;practice=duel.Home;
            viewing=true;lag=savedLag;ResetAim();lastMouse=Input.mousePosition;
            ShowFrame((float)System.Math.Max(0,playhead-duel.Film.Duration));
        }else{
            int row=lesson;lesson=0;
            Open(Page.Home);Open(Page.PracticeMenu);selected=row;
        }
    }
    void LessonInput(){
        if(Input.GetKeyDown(KeyCode.Escape)){ExitLesson();return;}
        if(Input.GetKeyDown(KeyCode.R)){ResetLesson();return;}
        if(finishedLesson){
            if(Input.GetKeyDown(KeyCode.Return)){
                if(lesson!=0)attempt++;
                ResetLesson();waitingForStart=false;
            }
            return;
        }
        if(waitingForStart){
            if(Input.GetKeyDown(KeyCode.Return))waitingForStart=false;
            return;
        }
        if(Input.GetKeyDown(KeyCode.Tab)){broadcast=!broadcast;SetCamera(true);}
        ReadCall();ReadStroke();
        if(Input.GetKeyDown(KeyCode.Space)){
            if(duel.Serving)duel.ConfirmServer(true);
            else if(duel.State==RallyState.Play)practice.Leap();
        }
        float x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        float z=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
        UpdateRally(System.Math.Min(.05,Time.deltaTime)*LiveRate,x,z,ShiftHeld);
        if(duel.State!=RallyState.Play && duel.State!=RallyState.Serve){
            finishedLesson=true;
            passedLesson=duel.Film.MetObjective(lesson);
        }
    }
    void LessonHud(){
        float w=canvasW,h=canvasH;
        string name=lesson==0?(fromServe?"重打整分":"重练来球"):lessonNames[lesson];
        Fill(26,25,365,75,Panel);Fill(26,25,4,75,Ice);
        Type(44,29,324,35,name,22,menuFont,Ivory);
        var s=duel.Score;
        Type(44,64,324,27,"练习    /    "+s.A+"  –  "+s.B+"     第 "+Mathf.Max(1,duel.Rally)+" 拍",16,ui,Ice);
        if(!waitingForStart && !finishedLesson){
            if(duel.State==RallyState.Serve && duel.Tactical)ServiceHud();
            else{SpeedHud();AimMap();TacticalHud();}
            Keys(w-418,28,392,38,"R 重试      Esc 返回",17,ui,Frost,TextAnchor.MiddleRight);
            return;
        }
        float y=h-191;
        Fill(w/2-400,y,800,148,Panel);
        Fill(w/2-400,y,800,3,finishedLesson&&!passedLesson?Coral:Ice);
        string heading=finishedLesson?(passedLesson?"目标达成":"再试一次"):name;
        string note=finishedLesson&&!passedLesson?(duel.WonA?"已得分，尚未完成指定战术。":duel.Film.Explanation):objectives[lesson];
        Type(w/2-375,y+11,750,42,heading,26,menuFont,Ivory,TextAnchor.MiddleCenter);
        Type(w/2-375,y+54,750,34,note,19,ui,Ivory,TextAnchor.MiddleCenter);
        string action=waitingForStart?"开始":lesson==0?"再练一次":"下一组";
        Keys(w/2-375,y+96,750,37,"Enter "+action+"       R 重试       Esc "+(lesson==0?"返回回放":"训练中心"),17,ui,Ice,TextAnchor.MiddleCenter);
    }
 }
}

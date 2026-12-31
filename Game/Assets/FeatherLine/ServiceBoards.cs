using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    // Two alternative far ends and the rear screen use the actual sponsor quads.
    readonly System.Collections.Generic.List<Renderer> serviceScreens=new System.Collections.Generic.List<Renderer>();
    MaterialPropertyBlock clockProperties;
    Texture2D clockAtlas;
    int clockLast=-1,clockTile;
    float clockFade,clockLift;
    void UpdateBoards(){
        UpdateBoards(Time.unscaledDeltaTime);
    }
    void UpdateBoards(float elapsed){
        bool live=!InLesson && singles && duel!=null && !viewing && !feature && !lab && duel.Show==Segment.Live;
        bool active=live && (duel.WaitingForPlay && !duel.BothReady ||
            duel.State==RallyState.Point && !duel.PenaltyPoint && duel.Tactical);
        int number=active?duel.ClockNumber:-1;
        float fade=quiet?(active?1:0):Mathf.MoveTowards(clockFade,active?1:0,elapsed/.32f);
        float lift=Pairs || broadcast?0:.127f;
        if(number==clockLast && fade==clockFade && lift==clockLift)return;
        clockLift=lift;
        clockFade=fade;clockLast=number;
        // Fade out the last displayed number, never a reset or negative value.
        if(active)clockTile=number;
        if(clockFade>0){
            if(clockProperties==null){
                clockProperties=new MaterialPropertyBlock();
                clockAtlas=Resources.Load<Texture2D>("ServiceDigits");
                clockProperties.SetTexture("_Digits",clockAtlas);
            }
            clockProperties.SetFloat("_TimerBlend",Mathf.SmoothStep(0,1,clockFade));
            clockProperties.SetFloat("_Seconds",clockTile);
            clockProperties.SetFloat("_Lift",clockLift);
        }
        foreach(var screen in serviceScreens)
            screen.SetPropertyBlock(clockFade>0?clockProperties:null);
    }
    void DisciplineCard(float x,float y,DelayCall call){
        if(call<DelayCall.Yellow)return;
        Fill(x,y,16,24,InkBlack);
        Fill(x+1,y+1,14,22,call==DelayCall.Yellow?GameGold:new Color32(255,53,42,255));
    }
    void DelayHud(){
        if(duel.Notice<=0 || duel.LastCall==DelayCall.None)return;
        string who=duel.CalledHome?"我方":"对方";
        string winner=duel.CalledHome?"对方":"我方";
        string label=duel.LastCall==DelayCall.Reminder?"准备超时，请立即就位":
            duel.LastCall==DelayCall.Yellow?"延误比赛，黄牌警告":"延误比赛，红牌判罚，"+winner+"得一分";
        float x=canvasW*.5f-260;
        Fill(x,21,520,49,Panel);
        DisciplineCard(x+16,33,duel.LastCall);
        Type(x+34,21,468,49,who+label,19,ui,Ivory,TextAnchor.MiddleCenter);
    }
 }
}

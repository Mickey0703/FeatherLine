using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    bool Pairs=>singles && duel!=null && duel.Doubles;
    bool WomensEvent=>discipline==Discipline.WomensSingles || discipline==Discipline.WomensDoubles;
    bool Mixed=>discipline==Discipline.Mixed;
    string MateName=>Squad?.Ready==true?players[1].tag:WomensEvent || Mixed && !playFront?"YUE":"HAO";
    string RivalName=>Squad?.Ready==true?players[3].tag:WomensEvent || Mixed?"RUI":"CHEN";
    string FirstRival=>Squad?.Ready==true?players[2].tag:WomensEvent?"MEI":FriendTag;
    string HomeTeam=>Pairs?PlayerTag+" / "+MateName:PlayerTag;
    string AwayTeam=>Pairs?FirstRival+" / "+RivalName:FirstRival;
    string NameOf(Practice p)=>p==duel.Home?PlayerTag:p==duel.Away?FirstRival:p==duel.Partner?MateName:RivalName;
    Figure partnerFigure,rivalFigure;
    void SetLineup(bool active){
        bool four=active && Pairs;
        human.MatchLook(this,active && (WomensEvent || Mixed && playFront),false);
        opponent.MatchLook(this,active && WomensEvent,true);
        if(four && partnerFigure==null){
            partnerFigure=new Figure(this,false,2);
            rivalFigure=new Figure(this,true,3);
        }
        if(partnerFigure!=null){
            partnerFigure.root.gameObject.SetActive(four);
            rivalFigure.root.gameObject.SetActive(four);
        }
        if(!active || discipline==Discipline.Standard)return;
        int kit=opponent.KitIndex;
        opponent.Dress(new PlayerCard{tag=FirstRival,kit=kit,build=WomensEvent?0:2,bat=1});
        if(!four)return;
        bool mateWoman=WomensEvent || Mixed && !playFront;
        partnerFigure.Dress(new PlayerCard{tag=MateName,kit=Look.kit,build=mateWoman?0:2,bat=2,hand=1});
        rivalFigure.Dress(new PlayerCard{tag=RivalName,kit=kit,build=1,bat=0,hand=1});
        duel.Partner.LeftHanded=duel.RivalPartner.LeftHanded=true;
        partnerFigure.MatchLook(this,mateWoman,true);
        rivalFigure.MatchLook(this,WomensEvent || Mixed,false);
    }
    float pairTilt;
    void PairCamera(Vector3 ball,bool snap){
        Transform cam=eye.transform;
        cam.position=broadcast?new Vector3(0,6.95f,-13.6f):new Vector3(.10f,3.42f,-11.12f);
        Vector3 future=ball;
        if(practice.Path!=null && duel.State==RallyState.Play)
            future=World(practice.Path.At(practice.Time+.18).P);
        float Rise(Vector3 p)=>Mathf.Atan2(p.y-cam.position.y,p.z-cam.position.z)*Mathf.Rad2Deg;
        // Anticipate high clears by tilting up before widening the field of view.
        float lift=Mathf.Max(0,Mathf.Max(Rise(future),Rise(ball)))*.56f;
        float target=broadcast?29.6f-lift:20.1f-lift;
        pairTilt=snap?target:Mathf.MoveTowards(pairTilt,target,Time.unscaledDeltaTime*43);
        cam.rotation=Quaternion.Euler(pairTilt,0,0);
        float fit=Mathf.Max(Fit(ball-cam.position),Mathf.Max(Fit(new Vector3(-3.53f,0,-7.3f)-cam.position),
            Fit(new Vector3(3.53f,0,-7.3f)-cam.position)));
        fit=Mathf.Max(fit,Fit(future-cam.position));
        float need=Mathf.Max(broadcast?46:44,2*Mathf.Atan(fit*1.045f)*Mathf.Rad2Deg);
        eye.fieldOfView=snap?need:Mathf.Max(need,Mathf.MoveTowards(eye.fieldOfView,need,24*Time.unscaledDeltaTime));
    }
    byte pendingCall;
    Flight announcedCall;float callTime;
    void ReadCall(){
        if(!Pairs || duel.State!=RallyState.Play || duel.LastA || duel.Service || duel.Called)return;
        byte call=Input.GetKeyDown(KeyCode.F)?(byte)1:Input.GetKeyDown(KeyCode.E)?(byte)2:(byte)0;
        if(call==0)return;
        if(link!=null && !link.Host)pendingCall=call;
        else duel.CallBall(0,call==1);
    }
    void PairMarker(){
        Vector3 pixel=eye.WorldToScreenPoint(player.position);
        float x=pixel.x/unit,y=canvasH-pixel.y/unit+12;
        Fill(x-6,y-4,12,8,InkBlack,45);Fill(x-4,y-4,9,6,Mint,45);
        if(duel.State!=RallyState.Play || duel.LastA)return;
        bool mine=duel.Defender==practice;
        if(duel.Called && duel.Caller==1){
            if(announcedCall!=practice.Path){announcedCall=practice.Path;callTime=NowUI;}
            var p=eye.WorldToScreenPoint(partnerFigure.root.position+Vector3.up*(2.1f+(float)duel.Partner.Height));
            float life=NowUI-callTime;
            if(p.z>0 && life<.9f){
                float u=Mathf.Clamp(p.x/unit,60,canvasW-60),v=canvasH-p.y/unit-32;
                float a=Mathf.Clamp01((.9f-life)*5);
                Fill(u-42,v,84,30,Alpha(Night,.86f*a));
                Type(u-42,v,84,30,mine?"你接":"我来",17,menuFont,Alpha(Ice,a),TextAnchor.MiddleCenter);
            }
        }
        float top=BoardShift+136+(lastSpeed>0 && speedReadout && NowUI-speedAt<1.6f?96:0);
        if(!duel.Service && !duel.Called){
            Fill(26,top+36,184,35,Alpha(Night,.84f));
            Keys(36,top+36,164,35,"F 我来    E 你接",17,menuFont,Ivory,TextAnchor.MiddleCenter);
        }
        Fill(26,top,184,34,Alpha(Night,.9f));
        Fill(26,top,3,34,mine?Mint:Ice);
        Type(36,top,164,34,duel.Called?(mine?"我来！":"搭档来接！"):mine?"你来接球":"搭档接球",18,menuFont,mine?Mint:Ivory,TextAnchor.MiddleCenter);
    }
 }
}

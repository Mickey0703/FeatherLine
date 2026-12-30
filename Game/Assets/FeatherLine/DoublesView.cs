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
    float pairLift,liftRate;
    void PairCamera(Vector3 ball,bool snap,Practice subject=null){
        // Centre the optical axis on the net. The longer baseline reduces near/far
        // magnification changes without following a player's footwork.
        Transform cam=eye.transform;
        cam.position=broadcast?new Vector3(0,7.05f,-14.0f):new Vector3(0,4.14f,-12.4f);
        float rise(Vector3 p)=>Mathf.Atan2(p.y-cam.position.y,p.z-cam.position.z)*Mathf.Rad2Deg;
        float pitch=broadcast?28.05f:17.85f;
        float half=broadcast?21.6f:23.4f;
        float top=rise(ball),peak=top;
        var m=subject??practice;
        if(m.Path!=null && duel.State==RallyState.Play){
            for(int i=1;i<=4;i++)peak=Mathf.Max(peak,rise(World(m.Path.At(m.Time+i*.09).P)));
        }
        // A flat drive or smash never moves the lens. Only make room near the
        // upper edge, easing back more slowly as a high clear descends.
        float excess=Mathf.Max(0,peak+pitch-half+2.2f);
        float target=.5f*excess*Mathf.SmoothStep(0,1,excess/3);
        if(snap){pairLift=target;liftRate=0;}
        else pairLift=Mathf.SmoothDamp(pairLift,target,ref liftRate,target>pairLift?.17f:.44f,24,Mathf.Min(.05f,Time.unscaledDeltaTime));
        cam.rotation=Quaternion.Euler(pitch-pairLift,0,0);
        // Expand around the lower edge as we tilt so both rear corners stay put.
        // Only the current shuttle can override the safety margin, never a forecast.
        Vector3 corner=new Vector3(3.48f,0,-7.28f)-cam.position;
        Vector3 local=cam.InverseTransformDirection(corner);
        float edge=Mathf.Atan(Mathf.Abs(local.x)/(eye.aspect*local.z)*1.06f)*Mathf.Rad2Deg;
        eye.fieldOfView=2*Mathf.Max(half+pairLift,Mathf.Max(edge,top+pitch-pairLift+1.25f));
    }
    // Sample between 120 Hz steps. The simulation, collision tests and network
    // snapshots always read the original Practice instances.
    readonly Practice[] pairFrames={new Practice(),new Practice(),new Practice(),new Practice()};
    Practice PairFrame(Practice source,int slot,double ahead){
        if(ahead<=0)return source;
        var f=pairFrames[slot];
        f.X=System.Math.Max(-3.45,System.Math.Min(3.45,source.X+source.VX*ahead));
        f.Z=System.Math.Max(-7.28,System.Math.Min(-.38,source.Z+source.VZ*ahead));
        f.VX=source.VX;f.VZ=source.VZ;
        f.Stride=source.Stride+System.Math.Sqrt(f.VX*f.VX+f.VZ*f.VZ)*ahead*4.3;
        f.Clock=source.Clock+ahead;f.Time=source.Time+ahead;
        f.Swing=source.Swing+ahead;f.Jump=source.Jump+ahead;
        f.Height=source.Height;
        if(source.Height>0 && source.Jump>0 && source.Jump<.59)
            f.Height*=System.Math.Max(0,f.Jump*(.59-f.Jump)/(source.Jump*(.59-source.Jump)));
        f.Width=source.Width;f.Path=source.Path;f.Phase=source.Phase;f.Contact=source.Contact;f.Landing=source.Landing;
        f.Stroke=source.Stroke;f.Style=source.Style;f.Visible=source.Visible;f.Armed=source.Armed;
        f.LeftHanded=source.LeftHanded;f.Backhand=source.Backhand;f.AimX=source.AimX;f.AimZ=source.AimZ;
        return f;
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
    Texture2D corkDetail;
    void PairCork(){
        if(duel.State!=RallyState.Play || !shuttle.gameObject.activeInHierarchy)return;
        var p=eye.WorldToScreenPoint(shuttle.position);
        if(p.z<=0)return;
        // A small antialiased core after temporal upscaling keeps the fast, distant
        // cork readable. Project the actual rendered shuttle; never lead the shot.
        float diameter=canvasH*.126f/(2*p.z*Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f));
        if(diameter>=13)return;
        if(!corkDetail){
            const int n=48;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float r=new Vector2(x+.5f-n/2,y+.5f-n/2).magnitude;
                var c=Color.Lerp(Color.white,Night,Mathf.SmoothStep(0,1,(r-13)/4));
                c.a=1-Mathf.SmoothStep(0,1,(r-16)/7);
                pixels[y*n+x]=c;
            }
            corkDetail=SurfaceMap(n,n,pixels);
        }
        float size=Mathf.Max(8,diameter*1.4f);
        Art(corkDetail,p.x/unit-size*.5f,canvasH-p.y/unit-size*.5f,size,size,
            Alpha(Ivory,Mathf.SmoothStep(0,.95f,(13-diameter)/5)));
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
        Type(36,top,164,34,duel.Called?(mine?"我来！":"搭档来接！"):mine?"建议你接":"建议搭档接",18,menuFont,mine?Mint:Ivory,TextAnchor.MiddleCenter);
    }
 }
}

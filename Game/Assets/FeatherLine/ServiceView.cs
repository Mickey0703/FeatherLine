using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    int tossIndex;
    TossPhase lastToss;
    readonly string[] tossLabels={"先发球","先接发","选 A 端","选 B 端"};
    int TossCount=>duel.Toss==TossPhase.Free?4:2;
    int TossStart=>duel.Toss==TossPhase.End?2:0;
    bool ShiftHeld=>Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
    Rect TossRect(int i)=>new Rect(canvasW*.5f+(i-TossCount*.5f)*168+5,canvasH*.5f+8,158,60);
    TossChoice? ReadToss(){
        if(!duel.HomeChooses)return null;
        if(probeRoom)return duel.Toss==TossPhase.End?TossChoice.EndB:TossChoice.Serve;
        if(lastToss!=duel.Toss){lastToss=duel.Toss;tossIndex=0;lastMouse=Input.mousePosition;}
        tossIndex=(tossIndex+TossCount+MenuStep())%TossCount;
        bool click=Input.GetMouseButtonDown(0);
        Vector3 m=Input.mousePosition;
        if(click || (m-lastMouse).sqrMagnitude>1){
            lastMouse=m;
            Vector2 pos=new Vector2(m.x/unit,canvasH-m.y/unit);
            for(int i=0;i<TossCount;i++)if(TossRect(i).Contains(pos)){
                tossIndex=i;
                if(click)return (TossChoice)(TossStart+i);
            }
        }
        if(Input.GetKeyDown(KeyCode.LeftArrow))tossIndex=(tossIndex+TossCount-1)%TossCount;
        if(Input.GetKeyDown(KeyCode.RightArrow))tossIndex=(tossIndex+1)%TossCount;
        if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))return (TossChoice)(TossStart+tossIndex);
        return null;
    }
    void TossHud(){
        float x=canvasW*.5f-380,y=canvasH*.5f-148;
        Fill(x,y,760,296,Alpha(Solid,.94f));Glow(x,y,112,Mint);
        string who=watching?(duel.HomeWonToss?HomeTeam:AwayTeam):duel.HomeWonToss?"我方":"对方";
        Type(x,y+19,760,36,EventName+"    /    赛前挑边",18,ui,Mint,TextAnchor.MiddleCenter);
        string task=duel.Toss==TossPhase.Free?"选择发接发或场地":
            duel.Toss==TossPhase.End?(duel.Score.AServes?"我方先发，选择场地":"对方先发，选择场地"):
            (duel.Score.Swapped?"我方在 B 端，选择发接发":"我方在 A 端，选择发接发");
        Type(x,y+63,760,62,who+"赢得挑边    "+task,27,menuFont,Ivory,TextAnchor.MiddleCenter);
        if(!duel.HomeChooses || watching){
            Type(x,y+155,760,55,"等待对方选择",22,menuFont,Frost,TextAnchor.MiddleCenter);return;
        }
        for(int i=0;i<TossCount;i++){
            Rect r=TossRect(i);bool active=tossIndex==i;
            Fill(r.x,r.y,r.width,r.height,active?Mint:LiveCell);
            Type(r.x,r.y,r.width,r.height,tossLabels[TossStart+i],23,menuFont,active?InkBlack:Ivory,TextAnchor.MiddleCenter);
        }
        Keys(x,y+232,760,40,"← →   选择       Enter   确认",17,ui,Frost,TextAnchor.MiddleCenter);
    }
    V3 ServiceAim(ServeKind kind){
        if(!Fine)return duel.ServeTarget(kind,mouseLane==0 && !Input.GetKey(KeyCode.LeftArrow) &&
            !Input.GetKey(KeyCode.RightArrow)?0:Lane,0,false);
        var cursor=TargetFor(Shot.Clear);
        return duel.ServeTarget(kind,cursor.x,cursor.y,true);
    }
    // A neutral backplate keeps line markings and bright uniforms out of small text.
    // Use shape as well as colour to distinguish a warning from an aim assist.
    void CourtCue(float anchor,float y,string label,Color accent,bool warning=false,bool right=false){
        int size=warning?23:19;
        Font face=warning?chineseTitle:menuFont;
        float text=NameWidth(label,size,face),height=warning?46:36;
        float width=text+(warning?74:34);
        float x=Mathf.Clamp(anchor-width*(right?1:.5f),12,canvasW-12-width);
        Fill(x,y+2,width,height,Alpha(InkBlack,.38f));
        Fill(x,y,width,height,Alpha(Night,.94f));
        Fill(x,y,3,height,accent);
        if(warning)Art(marks[28],x+14,y+10,26,26,accent);
        Type(x+(warning?49:18),y,text+3,height,label,size,face,Ivory);
    }
    // Keep the court visible. The strip exists only while waiting for a serve.
    void ServiceHud(){
        bool mine=duel.Serving;
        string line=mine?"左键 / J  短球     右键 / K  高远球     L  平快球     Shift + J  偷后场     M  "+aimNames[ActiveAim]+(Fine?"":"    ← →  选点"):
            duel.Receiver==practice?"WASD  调整接发站位":duel.Server==duel.Partner?"搭档发球":"搭档接发";
        if(mine)line+=duel.ServerSet?"     已准备":"     空格  确认准备";
        float w=mine?1104:364,x=(canvasW-w)*.5f,y=canvasH-74;
        if(!mine)Fill(x,y,w,44,Alpha(Night,.56f));
        Keys(x,y+1,w,42,line,18,ui,Color.white,TextAnchor.MiddleCenter,mine);
        string ends=(duel.Score.Swapped?"B 端":"A 端")+"    "+(duel.Score.ServeRight?"右区":"左区");
        string pair=discipline!=Discipline.Standard?EventName+"    ":"";
        string serviceInfo=pair+ends+"    "+NameOf(duel.Server)+" 发球    "+NameOf(duel.Receiver)+" 接发";
        float infoWidth=NameWidth(serviceInfo,17,menuFont)+32;
        Fill(26,132+BoardShift,infoWidth,33,Alpha(Night,.78f));
        Runs(38,132+BoardShift,infoWidth,33,17,Ivory,TextAnchor.MiddleLeft,
            (pair+ends+"    ",menuFont),(NameOf(duel.Server),compactNameFont),(" 发球    ",menuFont),
            (NameOf(duel.Receiver),compactNameFont),(" 接发",menuFont));
        if(!mine || !Hint(2))return;
        // All serve types share the same lateral aim and map depth into legal bands.
        if(!duel.InServiceBox(ServiceAim(ServeKind.Low)))
            CourtCue(canvasW*.5f,y-57,"发球区外",Coral,true);
        // Show each trajectory's target before the player chooses a key.
        for(int i=0;i<3;i++){
            var p=ServiceAim((ServeKind)i);
            var px=eye.WorldToScreenPoint(World(p));
            if(px.z<=0)continue;
            float u=px.x/unit,v=canvasH-px.y/unit;
            bool valid=duel.InServiceBox(p);
            if(valid){
                Fill(u-6,v-6,12,12,InkBlack,45);Fill(u-4,v-4,8,8,Mint,45);
            }else{
                Fill(u-8,v-8,16,16,InkBlack,45);
                Fill(u-7,v-1.5f,14,3,Coral,45);Fill(u-7,v-1.5f,14,3,Coral,-45);
            }
        }
    }
 }
}

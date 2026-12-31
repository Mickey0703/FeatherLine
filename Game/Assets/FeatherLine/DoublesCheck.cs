using UnityEngine;
using System.Collections;

namespace FeatherLine {
 public sealed partial class CourtView {
    bool pairsCheck;
    bool HasCaption(string value){
        for(int i=0;i<itemCount;i++)
            if(items[i] is UnityEngine.UI.Text t && t.text.Contains(value))return true;
        return false;
    }
    IEnumerator PairViewProbe(){
        var steps=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--practice-check")>=0?PracticeFrames():System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--table-check")>=0?TableFrames():PairViewFrames();
        for(;;){
            try{if(!steps.MoveNext())break;}
            catch(System.Exception e){Debug.LogException(e);Application.Quit(6);yield break;}
            yield return steps.Current;
        }
        Application.Quit();
    }
    // Replay late and duplicated star frames locally, using the actual framing and decoder.
    void CheckStarOrder(){
        for(int seat=1;seat<=3;seat++){
            var wire=new System.Collections.Generic.List<byte[]>();
            int delivered=0;
            var host=new StarLink(true,seat,frame=>{
                if(frame[2]!=5 && frame[2]!=7)return;
                byte[] body=new byte[frame.Length-2];
                System.Buffer.BlockCopy(frame,2,body,0,body.Length);wire.Add(body);
            },p=>{},true,true,null,prefer:false);
            var guest=new StarLink(false,0,p=>{},p=>{
                if(p[8]!=++delivered)throw new System.Exception("star ordering");
            },true,true,null,prefer:false);
            for(byte k=1;k<=8;k++){var data=new byte[96];data[8]=k;host.Game(data);}
            foreach(int i in new[]{1,2,0,2,0,5,4,7,3,6})guest.RelayPacket(wire[i]);
            if(delivered!=8)throw new System.Exception("star missing frame");
            guest.Dispose();host.Dispose();
        }
        Debug.Log("STAR_REORDER_PASS");
    }
    IEnumerator PracticeFrames(){
        while(!menuRendered)yield return null;
        quiet=true;newsOpen=false;instantKeys=true;
        Open(Page.Home);
        activity=new LiveEvent{id="new-year-2027",effect="burst",title="新年快乐",message="2027"};
        revealed=true;
        if(!YearInput() || newYear==null)throw new System.Exception("seasonal entry");
        yield return new WaitForEndOfFrame();
        EndYear();revealed=false;activity=null;
        Debug.Log("PRACTICE_EVENT_PASS");
        SelectItem(1);selected=3;
        yield return null;yield return new WaitForEndOfFrame();SaveOptionsScreen("LessonMenu");
        SelectItem(3);
        if(!Pairs || !InLesson || duel.State!=RallyState.Play)throw new System.Exception("pair scenario");
        yield return null;yield return new WaitForEndOfFrame();SaveOptionsScreen("LessonPair");
        ResetLesson();ExitLesson();
        if(page!=Page.PracticeMenu || selected!=3)throw new System.Exception("lesson return");
        SelectItem(0);
        if(singles || InLesson)throw new System.Exception("machine");
        Open(Page.Home);SelectItem(0);
        if(Rows!=3)throw new System.Exception("quick formats");
        yield return null;yield return new WaitForEndOfFrame();SaveOptionsScreen("QuickFormats");
        SelectItem(0);
        if(Pairs || duel.Event!=Discipline.MensSingles)throw new System.Exception("singles");
        Open(Page.Home);SelectItem(0);SelectItem(1);
        if(!Pairs || duel.Event!=Discipline.MensDoubles)throw new System.Exception("doubles");
        duel.Show=Segment.Live;
        duel.StartFlight(true,Flight.Guided(Flight.Origin,Shot.Clear,1,5.6),duel.Server);
        duel.StartFlight(false,Flight.Guided(Flight.Origin,Shot.Clear,1,5.4),duel.Defender);
        for(int i=0;i<3000 && duel.State==RallyState.Play;i++)duel.Step(0,0,false);
        if(duel.Film.Total!=1)throw new System.Exception("no recording");
        var official=duel;
        EnterFilm(true);playhead=duel.Film.Duration;ShowFrame();
        yield return null;yield return new WaitForEndOfFrame();SaveOptionsScreen("PairCoach");
        StartRetry(false);
        if(duel==official || duel.State!=RallyState.Play)throw new System.Exception("incoming");
        ExitLesson();StartRetry(true);
        if(!duel.Serving)throw new System.Exception("service");
        ExitLesson();
        if(!viewing || duel!=official || duel.Points!=1)throw new System.Exception("official match");
        Debug.Log("PRACTICE_VIEW_PASS");
    }
    IEnumerator TableFrames(){
        while(!menuRendered)yield return null;
        CheckStarOrder();
        quiet=true;newsOpen=false;instantKeys=true;
        Open(Page.Home);SelectItem(0);SelectItem(1);duel.Show=Segment.Live;
        duel.Choose(duel.HomeChooses,duel.HomeChooses?TossChoice.Serve:TossChoice.Receive);
        duel.Choose(duel.HomeChooses,TossChoice.EndB);
        Present(true);
        for(int i=0;i<68;i++)yield return null;
        yield return new WaitForEndOfFrame();SaveOptionsScreen("ReadyLayout");
        duel.FriendMatch(1);
        for(int run=0;run<2;run++){
            if(run==1){duel.Continue();duel.Games.Add(new Singles.GameScore(15,8));}
            duel.Score.Restore(run==0?7:14,3,run,0,true,false,false);
            duel.StartFlight(true,Flight.Guided(Flight.Origin,Shot.Clear,-1,5.4),duel.Server);
            duel.StartFlight(false,Flight.Guided(Flight.Origin,Shot.Clear,1,5.1),duel.Defender);
            duel.StartFlight(true,Flight.Guided(Flight.Origin,Shot.Clear,1,5.3),duel.Partner);
            for(int j=0;j<600 && duel.State==RallyState.Play;j++)duel.Step(0,0,false);
            if(duel.State!=(run==0?RallyState.Interval:RallyState.Final))throw new System.Exception("table state "+duel.State);
            duel.Timer=1.1;Present(true);
            int builds=tableBuilds;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            PaintUI();Canvas.ForceUpdateCanvases();timer.Stop();
            for(int i=0;i<12;i++)yield return null;
            if(!showingTable || tableBuilds!=builds+1)throw new System.Exception("table cache "+tableBuilds);
            Debug.Log("TABLE_PASS "+duel.State+" rebuilds=1 cpuMs="+timer.Elapsed.TotalMilliseconds);
            yield return new WaitForEndOfFrame();SaveOptionsScreen(run==0?"BreakTable":"FinalTable");
        }
        chart=3;
        yield return null;yield return new WaitForEndOfFrame();SaveOptionsScreen("PairCoverage");
        if(!tableItems.Exists(g=>g is UnityEngine.UI.Text text && text.text=="双人跑位复盘"))throw new System.Exception("pair tab");
        Debug.Log("PAIR_COVERAGE_PASS");
    }
    IEnumerator PairViewFrames(){
        while(!menuRendered)yield return null;
        quiet=true;newsOpen=false;instantKeys=true;
        if(RoomCode("059461")!="059 461")throw new System.Exception("code grouping");
        foreach(var row in new[]{farAds,rearAds,sideAds})
            for(int i=1;i<row.Length;i++)if(row[i]==row[i-1])throw new System.Exception("duplicate ad");
        foreach(string name in farAds)if(name!="Final" && System.Array.IndexOf(rearAds,name)>=0)
            throw new System.Exception("shared end ad");
        Open(Page.Home);SelectItem(0);SelectItem(1);
        duel.Show=Segment.Live;
        CheckFraming();
        duel.Choose(duel.HomeChooses,duel.HomeChooses?TossChoice.Serve:TossChoice.Receive);
        duel.Choose(duel.HomeChooses,TossChoice.EndB);
        Present(true);UpdateBoards();
        yield return new WaitForEndOfFrame();SaveOptionsScreen("PairServe");
        overlay.enabled=false;
        eye.transform.position=new Vector3(0,2,-1);
        eye.transform.LookAt(new Vector3(0,.6f,-10));
        eye.fieldOfView=65;
        yield return new WaitForEndOfFrame();SaveOptionsScreen("PairRear");
        duel.AdvanceClock(21);UpdateBoards();
        eye.transform.position=new Vector3(2.3f,1.1f,6.5f);
        eye.transform.LookAt(new Vector3(4.5f,ScreenY,FarZ));
        eye.fieldOfView=26;
        yield return new WaitForEndOfFrame();SaveOptionsScreen("ServeCorner");
        overlay.enabled=true;Present(true);
        // Establish the designated server and receiver before simulating the reply.
        duel.StartFlight(true,Flight.Guided(Flight.Origin,Shot.Clear,-1,5.4),duel.Server);
        duel.StartFlight(false,Flight.Guided(Flight.Origin,Shot.Clear,-2.38,5.1),duel.Defender);
        Present(true);
        for(int i=0;i<54 && duel.State==RallyState.Play;i++){
            UpdateRally(1.0/90,-1,0,false);
            var v=eye.WorldToViewportPoint(shuttle.position);
            double t=System.Math.Min(practice.Time+lag,practice.Path.Last.Time);
            if(!shuttle.gameObject.activeInHierarchy || v.y<=0 || v.y>=1 || v.x<=0 || v.x>=1 ||
                Vector3.Distance(shuttle.position,World(practice.Path.At(t).P))>.002f || LiveRate!=.85)
                throw new System.Exception("shuttle projection "+v+" "+shuttle.position);
            if(i==32){
                yield return new WaitForEndOfFrame();
                Debug.Log("PAIR_CORK "+v+" "+shuttle.position+" fov="+eye.fieldOfView);
                SaveOptionsScreen("PairRally");
            }
            yield return null;
        }
        Debug.Log("PAIR_VIEW_PASS");
    }
    IEnumerator PairProbe(){
        var test=ProbePairs();
        for(;;){
            try{if(!test.MoveNext())yield break;}
            catch(System.Exception ex){Debug.LogException(ex);Application.Quit(6);yield break;}
            yield return test.Current;
        }
    }
    void CheckFraming(){
        void Visible(Vector3 point){
            var v=eye.WorldToViewportPoint(point);
            if(v.z<=0 || v.x<.01f || v.x>.99f || v.y<.01f || v.y>.99f)
                throw new System.Exception("camera "+point+" -> "+v);
        }
        foreach(bool wide in new[]{false,true}){
            broadcast=wide;
            foreach(float aspect in new[]{1.3333f,1.6f,1.7778f}){
                eye.aspect=aspect;
                var path=Flight.Guided(Flight.Origin,Shot.Clear,3.03,6.6);
                var incoming=path.Opposite();
                foreach(Flight f in new[]{path,incoming}){
                    for(double t=0;t<f.Last.Time;t+=.035){
                        Vector3 p=World(f.At(t).P);PairCamera(p,t==0);
                        Visible(p);
                        foreach(float x in new[]{-3.45f,3.45f}){
                            Visible(new Vector3(x,0,-7.28f));Visible(new Vector3(x,2.64f,7.28f));
                        }
                    }
                }
            }
        }
        eye.ResetAspect();broadcast=false;Present(true);Debug.Log("PAIR_FRAMING_PASS");
    }
    void CheckMenus(){
        quiet=false;demoClock=10;
        if(RepeatRow(1,0,true)!=1 || RepeatRow(1,.3f,false)!=0 || RepeatRow(1,.35f,false)!=1 ||
           RepeatRow(1,.4f,false)!=0 || RepeatRow(1,.46f,false)!=1 || RepeatRow(-1,.47f,true)!=-1 ||
           RepeatRow(0,.48f,false)!=0)throw new System.Exception("repeat");
        foreach(Page test in new[]{Page.Quick,Page.Home,Page.Settings,Page.Home,Page.Help,Page.Home,Page.Career,Page.Home}){
            Open(test);demoClock+=.1f;PaintUI();
            if(!sliding || currentPage.alpha<=0 || previousPage.alpha<=0 ||
               ((RectTransform)currentPage.transform).anchoredPosition!=Vector2.zero || backdrop.GetSiblingIndex()!=0 || !backdrop.gameObject.activeSelf)
                throw new System.Exception("transition "+test);
            demoClock+=.2f;PaintUI();
            if(sliding || currentPage.alpha!=1 || previousPage.gameObject.activeSelf)throw new System.Exception("settle");
        }
        demoClock=-1;quiet=true;Debug.Log("NAVIGATION_PASS");
    }
    void PortraitCheck(int mode){
        overlay.enabled=false;
        int i=0;
        foreach(var actor in new[]{human,partnerFigure,opponent,rivalFigure}){
            var face=actor.root.Find("Head");
            eye.transform.position=face.position+face.forward*.72f+face.right*.15f;
            eye.transform.LookAt(face.position);eye.fieldOfView=32;
            Capture("Portrait"+mode+"-"+(++i));
        }
        overlay.enabled=true;Present(true);
    }
    IEnumerator ProbePairs(){
        yield return new WaitForSecondsRealtime(.65f);
        quiet=true;instantKeys=true;pref="fl110.test.";
        Open(Page.Home);Measure();yield return null;yield return null;Capture("Menu110");
        Open(Page.Settings);SwitchTab(3);selected=9;yield return null;yield return null;Capture("FloorOptions");Open(Page.Home);CheckMenus();
        SelectItem(4);yield return null;Capture("Career110");SelectItem(2);
        if(page!=Page.Home || selected!=4)throw new System.Exception("career return");
        SelectItem(0);yield return null;Capture("Quick110");SelectItem(2);
        if(page!=Page.Home || selected!=0)throw new System.Exception("quick return");
        {
            const int mode=1;
            SelectItem(0);SelectItem(1);
            if(!Pairs || duel.Toss!=TossPhase.Free)throw new System.Exception("menu");
            CheckFraming();
            yield return null;
            Capture("Toss"+mode);
            duel.Choose(duel.HomeChooses,duel.HomeChooses?TossChoice.Serve:TossChoice.Receive);
            duel.Choose(duel.HomeChooses,TossChoice.EndB);
            Present(true);UpdateBoards();yield return null;Capture("Serve"+mode);
            {
                if(clockLast!=25 || !clockAtlas)throw new System.Exception("clock");
                quiet=false;clockFade=0;UpdateBoards(.16f);
                if(Mathf.Abs(clockFade-.5f)>.001f)throw new System.Exception("fade in");
                UpdateBoards(.16f);quiet=true;
                for(int k=0;k<3;k++){
                    courtDetail=k;ApplyOptions(false);Capture("Floor"+k);
                    if(perimeter.GetFloat("_DetailLevel")!=k || rubber.GetFloat("_DetailLevel")!=k)throw new System.Exception("floor");
                }
                duel.AdvanceClock(12);UpdateBoards();Capture("Ready13");
                eye.transform.position=new Vector3(0,3.6f,8.9f);
                eye.transform.LookAt(new Vector3(0,1.1f,0));Capture("ClockReverse");
                Present(true);
                duel.AdvanceClock(13);UmpireUpdate();
                if(umpire.clip!=rulings[0])throw new System.Exception("reminder");
                duel.AdvanceClock(5);UmpireUpdate();UpdateBoards();Capture("Yellow");
                if(umpire.clip!=rulings[1])throw new System.Exception("warning");
                if(!duel.AdvanceClock(5))throw new System.Exception("penalty");
                UmpireUpdate();
                if(umpire.clip!=rulings[2])throw new System.Exception("fault");
                quiet=false;Present(true);UpdateBoards(.16f);Capture("FadeHalf");
                if(clockTile!=5 || Mathf.Abs(clockFade-.5f)>.001f)throw new System.Exception("fade");
                UpdateBoards(.16f);Capture("Red");
                foreach(var board in serviceScreens)if(board.HasPropertyBlock())throw new System.Exception("ad restore");
                if(serviceScreens.Count!=3)throw new System.Exception("screen count");
                var local=duel;
                var host=new Singles();host.FriendMatch(1);host.BeginToss(true);
                host.Choose(true,TossChoice.Serve);host.Choose(false,TossChoice.EndA);
                duel=new Singles();duel.FriendMatch(1);
                foreach(var delay in new[]{25,5,5}){
                    host.AdvanceClock(delay);
                    byte[] state=host.Snapshot();duel.Mirror(state);
                    if(!UmpireUpdate() || announcedHome)throw new System.Exception("guest call");
                    duel.Mirror(state);
                    if(UmpireUpdate())throw new System.Exception("duplicate call");
                }
                duel=local;umpire.Stop();
                Debug.Log("UMPIRE_SCREEN_PASS");
                quiet=true;
                duel.Continue();Present(true);
                if(duel.Score.B!=1 || duel.Film.Total!=0)throw new System.Exception("penalty score");
                Rematch(47);Present(true);UpdateBoards();
                Debug.Log("CLOCK_VIEW_PASS");
            }
            PortraitCheck(mode);
            if(!duel.Serving || !HasCaption("偷后场"))throw new System.Exception("strip");
            Hit(Shot.Drop);Present(false);PaintUI();
            if(System.Math.Abs(LiveRate-.85)>.001)throw new System.Exception("pair rate");
            if(HasCaption("偷后场") || duel.State!=RallyState.Play)throw new System.Exception("stale strip");
            // End the serve unreturned to exercise a second serve from the other court.
            duel.Timer=duel.Hitter.Path.Last.Time;
            duel.Step(0,0,false);duel.Continue();
            Present(true);PaintUI();
            if(!duel.Serving || duel.Score.ServeRight || !HasCaption("偷后场"))throw new System.Exception("repeat");
            Hit(Shot.Clear);
            duel.StartFlight(false,Flight.Guided(Flight.Origin,Shot.Clear,-2.38,5.1));
            if(duel.Defender!=duel.Partner)throw new System.Exception("cover");
            Present(true);Capture("Cover"+mode);
            if(!HasCaption("搭档接球") || HasCaption("偷后场"))throw new System.Exception("partner HUD");
            EnterFilm();Capture("Film"+mode);LeaveFilm();
            Open(Page.Home);
            if(Pairs || partnerFigure.root.gameObject.activeSelf || rivalFigure.root.gameObject.activeSelf)
                throw new System.Exception("pair cleanup");
            Debug.Log("PAIR_VIEW_PASS "+mode);
            yield return null;
        }
        SelectItem(0);SelectItem(0);
        if(Pairs || duel.Toss!=TossPhase.Free)throw new System.Exception("singles");
        duel.Choose(duel.HomeChooses,duel.HomeChooses?TossChoice.Serve:TossChoice.Receive);
        duel.Choose(duel.HomeChooses,TossChoice.EndA);Present(true);UpdateBoards();Capture("Singles110");
        if(clockLast!=25)throw new System.Exception("singles clock");
        var expected=new Vector3((float)practice.X*.74f+.64f,2.72f,Mathf.Min(-7.75f,(float)practice.Z-4.45f));
        if(Vector3.Distance(expected,eye.transform.position)>.001f || eye.fieldOfView<60.999f)
            throw new System.Exception("singles baseline camera");
        Debug.Log("SINGLES_BASELINE_PASS "+eye.transform.position+" fov="+eye.fieldOfView);
        if(!HasCaption("偷后场"))throw new System.Exception("singles strip");
        Hit(Shot.Smash);Present(false);PaintUI();
        if(System.Math.Abs(LiveRate-.85)>.001)throw new System.Exception("single rate");
        if(HasCaption("偷后场"))throw new System.Exception("singles flight");
        duel.StartFlight(false,Flight.Guided(Flight.Origin,Shot.Clear,0,5.1));
        duel.Timer=duel.Hitter.Path.Last.Time;duel.Step(0,0,false);duel.Continue();
        for(int tick=0;tick<60;tick++)duel.Step(1,1,false);
        Present(true);UpdateBoards();Capture("Receive110");
        var feet=new Vector4[2];human.Feet(feet,0);
        if(feet[0].x>=-.11f || feet[1].x>=-.11f || HasCaption("偷后场") ||
           !HasCaption("调整接发站位") || practice.Z<=-3.42)
            throw new System.Exception("receive position");
        Debug.Log("DOUBLES_VIEW_PASS");
        Application.Quit(0);
    }
 }
}

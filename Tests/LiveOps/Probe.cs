using UnityEngine;
using System.Collections;
namespace FeatherLine {
 public sealed partial class CourtView {
    IEnumerator ProbeLive(){
        Application.runInBackground=true;
        newsOpen=false;
        Screen.SetResolution(1440,900,false);
        float deadline=Time.realtimeSinceStartup+12;
        while((!ShowingLive||!liveObject)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!ShowingLive||!liveObject){Debug.LogError("LIVE_FETCH_FAILED");Application.Quit(7);yield break;}
        yield return new WaitForSecondsRealtime(1.2f);
        overlay.renderMode=RenderMode.ScreenSpaceCamera;
        overlay.worldCamera=eye;overlay.planeDistance=.096f;
        Capture("LiveMenu");
        bool ok=HasCaption("球场挑战")&&HasCaption("联网领取")&&displayCard.kit==2 && activity.mode==1;
        BeginLiveChallenge();
        ok&=duel.Difficulty==3&&!duel.Adaptive&&System.Math.Abs(duel.Home.PowerFactor-activeCard.Power*1.2)<.0001;
        Debug.Log("LIVE_CHALLENGE="+ok);
        Open(Page.Home);
        yield return ClaimLive();
        ok&=PlayerPrefs.GetString(LiveKey+"badge")=="验证称号";
        Debug.Log("LIVE_CLAIM="+ok);
        foreach(string suffix in new[]{"badge","profile","titles","probe.claimed"})PlayerPrefs.DeleteKey(LiveKey+suffix);
        PlayerPrefs.Save();
        var s=ReadLive<LiveSchedule>(System.IO.File.ReadAllText(System.IO.Path.Combine(liveDir,"schedule.json")));
        ClearLive();
        ApplyLive(s,1);TickLive();
        ok&=ShowingLive&&liveObject!=null;
        activity.trigger="score";activity.goal=1;revealed=false;
        Begin(true);TickLive();
        ok&=!revealed;
        duel.Score.Point(true);TickLive();
        ok&=revealed;
        Open(Page.Home);
        Debug.Log("LIVE_EGG="+ok);
        ApplyLive(s,activity.end-s.now);
        ok&=!ShowingLive&&liveObject==null&&challenge==null&&displayCard.kit==PlayerLook(false,true).kit;
        Debug.Log("LIVE_RESTORE="+ok);
        Application.Quit(ok?0:8);
    }
 }
}
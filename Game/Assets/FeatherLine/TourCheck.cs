using System;
using System.IO;
using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    void InitTourCheck(string[] args){
        bool restore=Array.IndexOf(args,"--tour-restore")>=0;
        if(!restore && Array.IndexOf(args,"--tour-check")<0)return;
        verify=true;Application.runInBackground=true;
        checkFolder=Path.Combine(Application.temporaryCachePath,"TourCheck095");
        Directory.CreateDirectory(checkFolder);activeSlot=0;
        StartCoroutine(TourCheck(restore));
    }
    System.Collections.IEnumerator TourCheck(bool restore){
        yield return null;yield return null;
        try{
            void Check(bool ok,string msg){if(!ok)throw new Exception("Tour "+msg+" "+tourNote);}
            if(!restore){
                foreach(string suffix in new[]{"",".bak",".tmp",".v094"})File.Delete(TourFile+suffix);
                var currentFile=Path.Combine(Application.dataPath,"../Tour095Fixture.json");
                if(File.Exists(currentFile)){
                    File.Copy(currentFile,TourFile);
                    var prior=ReadTour(TourFile);
                    Check(prior!=null && prior.serial==84 && prior.Year==2029,"0.9.5 import");
                    Check(WriteTour(prior),"0.9.5 save");
                    SimTourGuarded();
                    Check(ReadTour(TourFile).serial==85 && File.ReadAllText(TourFile+".bak")==File.ReadAllText(currentFile),"0.9.5 backup");
                    File.Delete(TourFile);File.Delete(TourFile+".bak");
                    Debug.Log("TOUR_095_PASS");
                }
                var legacyFile=Path.Combine(Application.dataPath,"../Tour094Fixture.json");
                if(File.Exists(legacyFile)){
                    File.Copy(legacyFile,TourFile);
                    var imported=ReadTour(TourFile);
                    Check(imported!=null && imported.serial==44 && imported.Size==8 && imported.Year==2029 &&
                        imported.champions.Length==6 && imported.cash==4500 && imported.losses[1]==4,"legacy JSON");
                    Check(WriteTour(imported) && ReadTour(TourFile).serial==44 && JsonUtility.FromJson<Tour094>(File.ReadAllText(TourFile)).version==2,"convert");
                    while(tour.serial<49)SimTourGuarded();
                    Check(tour.Size==16 && tour.Stop==1,"expanded draw");
                    Check(File.ReadAllText(TourFile+".v094")==File.ReadAllText(legacyFile),"preserved original");
                    Debug.Log("TOUR_LEGACY_PASS");
                    foreach(string suffix in new[]{"",".bak",".tmp",".v094"})File.Delete(TourFile+suffix);
                }
                Open(Page.Home);instantKeys=true;selected=4;Measure();Lobby();
                var cloth=player.Find("Chest/Shirt");
                var hip=player.Find("Hips");var mesh=cloth.GetComponent<MeshFilter>().sharedMesh;
                var reference=new Vector3[88];
                float max=0;
                for(int n=0;n<=180;n++){
                    human.Idle(n/30f);
                    var vertices=mesh.vertices;
                    for(int k=0;k<reference.Length;k++){
                        var hem=hip.InverseTransformPoint(cloth.TransformPoint(vertices[k]));
                        if(n==0)reference[k]=hem;
                        max=Mathf.Max(max,Vector3.Distance(hem,reference[k]));
                    }
                    if(n==0||n==39||n==118)Capture("Idle"+n);
                }
                Debug.Log("HEM_MAX_MM "+max*1000);
                Check(max<.002f,"waist anchor");
                SelectItem(4);SelectItem(1);Check(page==Page.Tour && tour.Valid(),"route");
                Capture("TourDraw");
                TourAction(2);Check(preparing,"open prep");Capture("Preparation95");
                TourAction(0);Check(!preparing && tour.prepared==1 && ReadTour(TourFile).cash==150,"save prep");
                tourTab=0;
                StartTourMatch();Check(touring && !watching,"play");Capture("TourServe");
                for(int i=0;i<200000 && duel.State!=RallyState.Final;i++){
                    if(duel.State==RallyState.Serve && duel.Score.AServes)duel.Input(Shot.Clear,1,5);
                    if(duel.BreakSeconds>0)duel.SkipBreak();
                    duel.Step(0,0,false);
                }
                // Hold the temporary file open to emulate a write failure, without touching real saves.
                using(File.Open(TourFile+".tmp",FileMode.Create,FileAccess.Write,FileShare.None)){
                    Scored();
                    Check(saveFailed && tour.serial==0 && ReadTour(TourFile).prepared==1,"failed write preserves prep");
                }
                SaveTourResult();
                Check(!saveFailed && ReadTour(TourFile).serial==1 && FinishTour() && tour.serial==1 && tour.cash==150 && tour.expenses==150 && tour.meetings.Length==1,"settlement");
                Debug.Log("TOUR_RETRY_PASS");
                FinishTour();Check(tour.serial==1,"duplicate");
                EnterFilm(true);
                Check(duel.Film.Current.won==false && duel.Film.Total==duel.Points,"coach");
                Capture("Coach09");var drill=duel.Film.Current.drill;CoachTraining();
                Check(!touring && !singles && practice.Mode==drill,"coach training");
                SetSingles(true);
                Check(duel.Points==0 && duel.Film.Total==0 && duel.State==RallyState.Serve,"F1 cannot restore a closed tour match");
                Open(Page.Home);SelectItem(4);SelectItem(1);
                Check(!tour.PlayerMatch,"pair");
                StartTourMatch();Check(watching,"spectate");
                // The first exchange can last longer than 24 seconds. Let it finish
                // within the existing match simulation budget, without rendering every tick.
                for(int i=0;i<240000 && duel.Points<1;i++)duel.SpectateStep(tour.Level(nearId,farId),WorldTour.Style(nearId));
                Present(true);
                Debug.Log("TOUR_FIRST_POINT shots="+duel.Rally+" seconds="+duel.Film.Duration);
                Check(duel.Film.Total>0,"AI point");Capture("Watch09");
                EnterFilm();Capture("Replay09");LeaveFilm();
                for(int k=0;k<240000 && duel.State!=RallyState.Final;k++){
                    if(duel.BreakSeconds>0)duel.SkipBreak();
                    duel.SpectateStep(tour.Level(nearId,farId),WorldTour.Style(nearId));
                }
                Scored();Check(ReadTour(TourFile).serial==2 && FinishTour() && tour.serial==2,"AI finish");ReturnTour();
                while(tour.serial<75)SimTourGuarded();
                Check(tour.Size==8 && tour.Stop==5,"finals");
                tourTab=0;Capture("Shanghai95");
                while(tour.serial<84)SimTourGuarded();
                tourTab=4;Capture("Career95");tourTab=5;opponentPage=tour.meetings[0].rival;Capture("Opponents95");
                tourTab=1;rankPage=2;Capture("Race95");rankPage=0;Capture("TourRanks");tourTab=2;Capture("TourNews");tourTab=3;historyYear=0;Capture("TourHistory");
                Debug.Log("TOUR_SAVED "+JsonUtility.ToJson(tour));
            }else{
                SelectItem(4);SelectItem(1);
                Check(tour!=null && tour.serial==84 && tour.Year==2029 && tour.champions.Length==6 && tour.Valid(),"resume");
                Debug.Log("TOUR_LOADED "+JsonUtility.ToJson(tour));
                SimTourGuarded();File.WriteAllText(TourFile,"{");EnterTour();
                Check(tour.serial==84,"backup");SimTourGuarded();
                LeaveTour();SelectItem(0);SelectItem(0);Check(!touring && !watching && FriendTag=="LIN","exit");
                foreach(string suffix in new[]{"",".bak",".tmp",".v094"})File.Delete(TourFile+suffix);
            }
            Debug.Log("TOUR_PLAYER_PASS restore="+restore);Application.Quit();
        }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
    }
    void SimTourGuarded(){
        int serial=tour.serial;SimTour(false);
        if(tour.serial!=serial+1)throw new Exception("No progress "+tourNote);
    }
 }
}

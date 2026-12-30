using System;
using System.Collections;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        readonly System.Diagnostics.Stopwatch bootClock=new System.Diagnostics.Stopwatch();
        bool shuttingDown,menuRendered;
        void BootStep(string step){
            Debug.Log("BOOT_"+step+" ms="+bootClock.ElapsedMilliseconds);
        }
        IEnumerator FirstMenuFrame(){
            // EndOfFrame can run before the graphics pipeline is available.
            while(lastPipeline==null)yield return null;
            yield return new WaitForEndOfFrame();
            menuRendered=true;
            BootStep("rendered");bootClock.Stop();
            if(!shuttingDown)yield return WarmMatchAudio();
        }
        void OnApplicationQuit(){
            if(shuttingDown)return;
            shuttingDown=true;
            var elapsed=System.Diagnostics.Stopwatch.StartNew();
            Debug.Log("EXIT_BEGIN page="+page+" update="+patch+" room="+(link!=null));
            var transfer=activeTransfer;
            if(transfer!=null && !transfer.isDone)transfer.Abort();
            StopAllCoroutines();
            transfer?.Dispose();activeTransfer=null;
            if(theme && !verify)SaveMusic();
            if(theme){theme.Stop();theme.clip=null;}
            foreach(var tail in tails){tail.source.Stop();tail.source.clip=null;}
            tails.Clear();
            CloseLink();
            Debug.Log("EXIT_RELEASED ms="+elapsed.ElapsedMilliseconds);
        }
        IEnumerator HomeExitProbe(){
            while(!menuRendered)yield return null;
            yield return new WaitForSecondsRealtime(2.15f);
            if(page==Page.Home)SelectItem(homeOptions.Length-1);
            else Application.Quit(6);
        }
    }
}

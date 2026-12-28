using System.Collections;
using System.IO;
using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    // Exercise the public release channel against an older comparison version.
    // Never run a downloaded program or replace a file in this probe.
    bool updateProbe;
    IEnumerator UpdateProbe(){
        updateProbe=true;
        yield return null;
        quiet=true;instantKeys=true;Open(Page.Home);Measure();
        yield return CheckRelease(true);
        updatePanel=true;
        if(patch!=PatchState.Offered){Debug.LogError("UPDATE_CHECK_FAILED "+patchMessage);Application.Quit(9);yield break;}
        Debug.Log("UPDATE_OFFER "+remoteVersion+" bytes="+offer.size+" newer="+ReleaseUpdate.Newer(remoteVersion,Application.version));
        Capture("UpdateOffer");
        yield return DownloadRelease(true);
        bool cancelled=cancelling && jobDir==null && patch==PatchState.Offered;
        Debug.Log("UPDATE_CANCEL="+cancelled+" received="+(long)(downloaded*offer.size));
        if(cancelled || patch==PatchState.Failed){
            string fixture=Path.GetFullPath(Path.Combine(InstallRoot(),"..",offer.name));
            if(File.Exists(fixture)){
                Debug.Log("UPDATE_LOCAL_FIXTURE "+offer.name);
                yield return DownloadRelease(true,fixture);
            }
        }
        bool valid=patch==PatchState.Offered && jobDir!=null;
        Debug.Log("UPDATE_DOWNLOAD_VERIFIED="+valid);
        DiscardStage();
        Application.Quit(valid?0:10);
    }
 }
}

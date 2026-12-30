using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Debug=UnityEngine.Debug;

namespace FeatherLine {
 public sealed partial class CourtView {
    enum PatchState { Idle, Checking, Current, Offered, Downloading, Verifying, Installing, Failed, Restored, Updated }
    static string DisplayVersion=>System.Version.TryParse(Application.version,out var version) && version.Build==0?
        version.ToString(2):Application.version;
    PatchState patch;
    bool updatePanel,cancelling;
    string patchMessage="",remoteVersion="",jobDir;
    float downloaded;
    ReleaseUpdate.Asset offer;
    bool MacPlayer=>Application.platform==RuntimePlatform.OSXPlayer;
    bool UpdateSupported=>Application.platform==RuntimePlatform.WindowsPlayer || MacPlayer;
    string InstallRoot(){
        var folder=Directory.GetParent(Application.dataPath);
        if(MacPlayer){
            if(folder.Name!="FeatherLine.app" || folder.FullName.Contains("/AppTranslocation/"))
                throw new IOException("Move the application to a writable location");
            folder=folder.Parent;
        }else if(!File.Exists(Path.Combine(folder.FullName,"FeatherLine.exe")) ||
                  !File.Exists(Path.Combine(folder.FullName,"FeatherLineUpdate.exe")))
            throw new IOException("Missing game or update helper");
        return folder.FullName;
    }
    UnityWebRequest activeTransfer;
    IEnumerator Transfer(UnityWebRequest request){
        activeTransfer=request;
        try{yield return request.SendWebRequest();}
        finally{if(activeTransfer==request)activeTransfer=null;}
    }
    IEnumerator StartupUpdate(string[] args){
        if(!UpdateSupported || verify || profileTest || recording || feature)yield break;
        if(Array.IndexOf(args,"--fl-restored")<0)FirstLaunchNews(NewsKey);
        yield return null;
        int success=Array.IndexOf(args,"--fl-updated");
        int status=success>=0?success:Array.IndexOf(args,"--fl-restored");
        if(status>=0 && status+1<args.Length && ReleaseUpdate.JobName(args[status+1])){
            try{
                string job=Path.Combine(InstallRoot(),args[status+1]);
                if(success>=0 && File.Exists(Path.Combine(job,"waiting")))
                    File.WriteAllText(Path.Combine(job,"started"),Application.version);
                patch=success>=0?PatchState.Updated:PatchState.Restored;
            }catch(Exception e){UpdateError("无法确认新版启动，旧版备份已保留。",e);}
            yield break;
        }
        // Let the menu settle. A manual check takes priority.
        while(!menuRendered && patch==PatchState.Idle)yield return null;
        yield return new WaitForSecondsRealtime(2);
        if(!shuttingDown && patch==PatchState.Idle)yield return CheckRelease(false);
    }
    void UpdateError(string message,Exception e=null){
        patch=PatchState.Failed;patchMessage=message;
        Debug.LogWarning("Update: "+message+(e==null?"":" "+e.GetType().Name+" "+e.Message));
    }
    IEnumerator CheckRelease(bool probe){
        patch=PatchState.Checking;offer=null;downloaded=0;remoteVersion=null;
        string local=probe?"0.0.0":Application.version;
        // Follow the release channel only as far as the tag. A current client
        // needs neither the full release metadata nor a GitHub API request.
        using(var head=UnityWebRequest.Get(ReleaseUpdate.Channel)){
            head.timeout=12;head.redirectLimit=0;
            head.SetRequestHeader("User-Agent","FeatherLine/"+Application.version);
            yield return Transfer(head);
            if(shuttingDown)yield break;
            if(head.responseCode>=300 && head.responseCode<400){
                try{
                    remoteVersion=ReleaseUpdate.LatestTag(head.GetResponseHeader("Location"));
                    if(!ReleaseUpdate.Newer(remoteVersion,local)){patch=PatchState.Current;yield break;}
                }catch(InvalidDataException){remoteVersion=null;}
            }
        }
        if(probe)Debug.Log("UPDATE_CHANNEL "+remoteVersion);
        for(int i=remoteVersion==null?1:0;i<2;i++){
            string url=i==0?ReleaseUpdate.Manifest(remoteVersion):ReleaseUpdate.Latest;
            // A local release manifest is accepted only by the non-installing test.
            if(probe && i==0){
                string fixture=Path.Combine(InstallRoot(),"..","UpdateFixture","FeatherLine-update.json");
                if(File.Exists(fixture))url=new Uri(Path.GetFullPath(fixture)).AbsoluteUri;
            }
            using(var request=UnityWebRequest.Get(url)){
                request.timeout=16;request.redirectLimit=i==0?5:0;
                if(i==1)request.SetRequestHeader("Accept","application/vnd.github+json");
                request.SetRequestHeader("User-Agent","FeatherLine/"+Application.version);
                yield return Transfer(request);
                if(shuttingDown)yield break;
                if(request.result!=UnityWebRequest.Result.Success){
                    if(i==0)continue;
                    Debug.LogWarning("Release check "+request.responseCode+" "+request.error);
                    UpdateError(request.responseCode==403 || request.responseCode==429?
                        "检查过于频繁，请稍后重试。":"暂时无法连接更新服务，请检查网络后重试。");yield break;
                }
                try{
                    var release=JsonUtility.FromJson<ReleaseUpdate.Release>(request.downloadHandler.text);
                    if(remoteVersion!=null && release.tag_name!=remoteVersion)throw new InvalidDataException("Tag changed");
                    offer=ReleaseUpdate.Select(release,local,MacPlayer);
                    remoteVersion=release.tag_name;
                    patch=offer==null?PatchState.Current:PatchState.Offered;
                }catch(FileNotFoundException){UpdateError("新版安装包还未就绪，请稍后重试。");}
                catch(Exception e){UpdateError("版本信息不完整，已停止更新。",e);}
                yield break;
            }
        }
    }
    void DiscardStage(){
        if(string.IsNullOrEmpty(jobDir))return;
        try{
            if(ReleaseUpdate.JobName(Path.GetFileName(jobDir)) && Directory.Exists(jobDir) &&
               !File.Exists(Path.Combine(jobDir,"waiting")) && !Directory.Exists(Path.Combine(jobDir,"previous")))
                Directory.Delete(jobDir,true);
        }catch(IOException){}catch(UnauthorizedAccessException){}
        jobDir=null;
    }
    IEnumerator DownloadRelease(bool probe,string localFixture=null){
        cancelling=false;patch=PatchState.Downloading;downloaded=0;
        UnityWebRequest request=null;
        try{
            jobDir=Path.Combine(InstallRoot(),ReleaseUpdate.JobPrefix+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(jobDir);
            string source=probe && localFixture!=null?new Uri(localFixture).AbsoluteUri:offer.browser_download_url;
            request=new UnityWebRequest(source,"GET");
            request.SetRequestHeader("User-Agent","FeatherLine/"+Application.version);
            request.redirectLimit=5;
            request.downloadHandler=new DownloadHandlerFile(Path.Combine(jobDir,"download.zip")){removeFileOnAbort=true};
            request.SendWebRequest();
        }catch(Exception e){
            request?.Dispose();DiscardStage();UpdateError("无法创建更新文件，请确认游戏目录可写且空间充足。",e);
            yield break;
        }
        bool complete;
        using(request){
            activeTransfer=request;
            float lastProgress=Time.realtimeSinceStartup;
            ulong bytes=0;
            while(!request.isDone){
                if(bytes!=request.downloadedBytes){bytes=request.downloadedBytes;lastProgress=Time.realtimeSinceStartup;}
                downloaded=Mathf.Clamp01((float)bytes/offer.size);
                if(probe && localFixture==null && bytes>=262144)cancelling=true;
                if(cancelling || bytes>(ulong)offer.size || Time.realtimeSinceStartup-lastProgress>60){
                    request.Abort();break;
                }
                yield return null;
            }
            activeTransfer=null;
            complete=request.result==UnityWebRequest.Result.Success && request.downloadedBytes==(ulong)offer.size;
            if(!complete && !cancelling)Debug.LogWarning("Download "+request.responseCode+" "+request.error);
        }
        if(cancelling || !complete){
            DiscardStage();
            if(cancelling)patch=PatchState.Offered;else UpdateError("下载中断或文件不完整，原版本未更改。");
            yield break;
        }
        patch=PatchState.Verifying;downloaded=1;
        bool mac=MacPlayer;
        string folder=jobDir;
        var asset=offer;
        Task task=Task.Run(()=>ReleaseUpdate.Prepare(folder,asset,mac));
        while(!task.IsCompleted)yield return null;
        if(task.IsFaulted || task.IsCanceled){
            var e=task.Exception?.GetBaseException();
            DiscardStage();
            UpdateError(e is InvalidDataException?"安装包校验失败，原版本未更改。":"无法解压更新，请检查磁盘空间。",e);
            yield break;
        }
        if(probe){patch=PatchState.Offered;yield break;}
        if(!mac && !File.Exists(Path.Combine(folder,"next","FeatherLineUpdate.exe"))){
            DiscardStage();UpdateError("新版安装包缺少更新组件，原版本未更改。");yield break;
        }
        yield return RunInstaller();
    }
    IEnumerator RunInstaller(){
        patch=PatchState.Installing;
        Process child;
        try{
            var id=Process.GetCurrentProcess().Id.ToString();
            string tool;
            if(MacPlayer){
                File.WriteAllText(Path.Combine(jobDir,"install.sh"),Resources.Load<TextAsset>("InstallMac").text.Replace("\r",""));
                tool="/bin/sh";id="install.sh "+id;
            }else{
                tool=Path.Combine(jobDir,"FeatherLineUpdate.exe");
                File.Copy(Path.Combine(InstallRoot(),"FeatherLineUpdate.exe"),tool);
            }
            child=Process.Start(new ProcessStartInfo(tool,id){WorkingDirectory=jobDir,UseShellExecute=false,CreateNoWindow=true});
        }catch(Exception e){DiscardStage();UpdateError("无法启动安装程序，请检查游戏目录和系统权限。",e);yield break;}
        using(child){
            string waiting=Path.Combine(jobDir,"waiting");
            float until=Time.realtimeSinceStartup+15;
            while(!child.HasExited && !File.Exists(waiting) && Time.realtimeSinceStartup<until)yield return null;
            if(!child.HasExited && File.Exists(waiting)){
                PlayerPrefs.Save();Application.Quit();yield break;
            }
            if(child.HasExited)DiscardStage();
            UpdateError("安装程序未能就绪，当前游戏仍可继续使用。");
        }
    }
    Rect UpdateLink=>new Rect(canvasW-400,71,330,43);
    Rect UpdateButton=>new Rect(canvasW/2-152,canvasH/2+46,304,54);
    bool PatchBusy=>patch==PatchState.Installing || patch==PatchState.Verifying;
    string remindedVersion;
    bool OfferReminder(){
        // Select has already checked version, platform, size and digest.
        if(page!=Page.Home || newsOpen || patch!=PatchState.Offered || offer==null ||
            remoteVersion==remindedVersion)return false;
        remindedVersion=remoteVersion;
        if(updatePanel)return false;
        updatePanel=true;
        return true; // Consume the frame so an unrelated Enter cannot install.
    }
    bool UpdateInput(){
        if(page!=Page.Home || !UpdateSupported)return false;
        if(OfferReminder())return true;
        Measure();
        var m=Input.mousePosition;var pos=new Vector2(m.x/unit,canvasH-m.y/unit);
        bool click=Input.GetMouseButtonDown(0);
        if(!updatePanel){
            if(!Input.GetKeyDown(KeyCode.U) && !(click && UpdateLink.Contains(pos)))return false;
            updatePanel=true;
            if(patch==PatchState.Idle || patch==PatchState.Current)StartCoroutine(CheckRelease(false));
            return true;
        }
        Lobby();
        bool backKey=Input.GetKeyDown(KeyCode.Escape) || click && UpdateClose.Contains(pos);
        bool action=Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || click && UpdateButton.Contains(pos);
        if(PatchBusy)return true;
        if(patch==PatchState.Downloading){if(action || backKey)cancelling=true;return true;}
        if(backKey){updatePanel=false;return true;}
        if(action){
            if(patch==PatchState.Offered)StartCoroutine(DownloadRelease(false));
            else if(patch==PatchState.Failed || patch==PatchState.Restored)StartCoroutine(CheckRelease(false));
            else if(patch!=PatchState.Checking)updatePanel=false;
        }
        return true;
    }
    Rect UpdateClose=>new Rect(canvasW/2-105,canvasH/2+115,210,43);
    void UpdateBadge(){
        if(!UpdateSupported)return;
        string label=patch==PatchState.Offered?"发现新版 "+remoteVersion:patch==PatchState.Checking?"检查更新中":
            patch==PatchState.Updated?"更新完成":patch==PatchState.Restored?"更新失败，已恢复旧版":patch==PatchState.Failed?"重新检查更新":"检查更新";
        Rect r=UpdateLink;
        Keys(r.x,r.y,r.width,r.height,"U   "+label,18,ui,patch==PatchState.Offered?Wire:Ivory,TextAnchor.MiddleRight);
    }
    void UpdateDialog(){
        float w=canvasW,h=canvasH,x=w/2-340,y=h/2-173;
        Fill(0,0,w,h,new Color(0,.015f,.055f,.72f));Fill(x,y,680,346,Solid);Glow(x,y,132,Wire);
        string title="游戏更新",body="",button="返回";
        switch(patch){
            case PatchState.Checking:body="正在检查正式版本…";button="";break;
            case PatchState.Current:body="当前没有更新的正式版本。";break;
            case PatchState.Updated:body="已完成更新，旧版文件已备份。";break;
            case PatchState.Restored:body="新版启动失败，已恢复旧版。";button="重新检查";break;
            case PatchState.Failed:body=patchMessage;button="重新检查";break;
            case PatchState.Offered:
                title="发现新版  "+remoteVersion;
                body="下载 "+(offer.size/1048576d).ToString("F1")+" MB，校验后将自动退出、安装并重启。";
                button="下载并安装";break;
            case PatchState.Downloading:body="正在下载  "+remoteVersion+"     "+(downloaded*offer.size/1048576d).ToString("F1")+" / "+(offer.size/1048576d).ToString("F1")+" MB     "+(100*downloaded).ToString("F0")+"%";button="取消下载";break;
            case PatchState.Verifying:body="正在校验并解压安装包…";button="";break;
            case PatchState.Installing:body="正在准备重启，请稍候…";button="";break;
        }
        Type(x+36,y+25,610,52,title,32,chineseTitle,Ivory,TextAnchor.MiddleLeft);
        Type(x+36,y+83,610,31,"当前版本  v"+(updateProbe?"0.0.0  (TEST)":DisplayVersion),18,ui,Frost);
        Type(x+36,y+126,610,43,body,20,ui,Ivory);
        if(patch==PatchState.Downloading){Fill(x+36,y+181,608,5,LiveCell);Fill(x+36,y+181,608*downloaded,5,Wire);}
        if(button!=""){
            var r=UpdateButton;Fill(r.x,r.y,r.width,r.height,Wire);
            Keys(r.x,r.y,r.width,r.height,"Enter   "+button,19,ui,InkBlack,TextAnchor.MiddleCenter);
        }
        if(!PatchBusy && patch!=PatchState.Downloading)Keys(x,y+288,680,43,patch==PatchState.Offered?"Esc   稍后更新":"Esc   关闭",17,ui,Frost,TextAnchor.MiddleCenter);
    }
 }
}

using System;
using System.IO;
using System.Collections;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace FeatherLine {
 public sealed partial class CourtView {
    [Serializable] class LiveSchedule {
        public long now,received;
        public LiveEvent[] events;
    }
    [Serializable] class LiveEvent {
        public string id,revision,title,message,trigger,color,effect,motion,png,wav,mesh,reward,rule;
        public long start,end;
        public int goal,mode,level,kit;
        public bool win;
    }
    [Serializable] class LiveClaim {
        public string id,revision,profile,reward;
        public bool won;
    }
    [Serializable] class LiveShape {public float[] vertices;public int[] triangles;public float[] yaw;}
    float[] liveYaw;
    LiveEvent activity,challenge;
    bool revealed,claiming;
    string liveHost,liveDir,liveNotice;
    long liveStart;
    double liveTick,lastSecret,lastReveal;
    int secretCount,liveSlot=-1;
    Color liveTint;
    Texture2D liveBanner;
    AudioClip liveSound;
    GameObject liveObject;
    Mesh liveMesh;
    Material liveMat;
    static long UtcSeconds=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    long LiveTime=>liveStart+(long)(Time.realtimeSinceStartupAsDouble-liveTick);
    string LiveKey=>pref+"events."+activeSlot+"."+ (liveHost.StartsWith("http:")?"test.":"");
    string EventKey=>LiveKey+activity.id+".";
    bool LocalCourt=>page!=Page.Room&&link==null&&!campusPlay&&!touring&&!watching&&!lab&&!feature;
    bool ShowingLive=>activity!=null&&revealed&&LocalCourt;
    static T ReadLive<T>(string s) where T:class {
        try{return JsonUtility.FromJson<T>(s);}catch(ArgumentException){return null;}
    }
    void InitLive(){
        if(verify||profileTest||Application.isBatchMode)return;
        bool local=Array.IndexOf(Environment.GetCommandLineArgs(),"--local-events")>=0;
        var file=Path.Combine(Application.streamingAssetsPath,"events.txt");
        try{
            if(local)liveHost="http://127.0.0.1:8789";
            else if(File.Exists(file)){
                liveHost=File.ReadAllText(file).Trim().TrimEnd('/');
                if(!Uri.TryCreate(liveHost,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.AbsolutePath!="/"||uri.Query!=""||uri.Fragment!="")return;
            }else return;
            liveDir=Path.Combine(Application.persistentDataPath,local?"EventsTest":"Events");
            Directory.CreateDirectory(liveDir);
            var cache=Path.Combine(liveDir,"schedule.json");
            if(File.Exists(cache)&&new FileInfo(cache).Length<16384){
                var old=ReadLive<LiveSchedule>(File.ReadAllText(cache));
                if(old!=null&&old.received<=UtcSeconds&&old.received>0)ApplyLive(old,UtcSeconds-old.received);
            }
        }catch(Exception ex){Debug.LogWarning("Events: "+ex.Message);}
        if(liveDir!=null)StartCoroutine(PollLive());
    }
    void SaveLive(string name,byte[] bytes){
        try{File.WriteAllBytes(Path.Combine(liveDir,name),bytes);}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    IEnumerator PollLive(){
        while(!shuttingDown){
            using(var req=UnityWebRequest.Get(liveHost+"/live")){
                req.timeout=8;req.redirectLimit=0;
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success&&req.downloadedBytes<16384){
                    var s=ReadLive<LiveSchedule>(req.downloadHandler.text);
                    if(s!=null&&s.now>0&&s.events!=null&&s.events.Length<=1){
                        s.received=UtcSeconds;
                        ApplyLive(s,0);
                        SaveLive("schedule.json",Encoding.UTF8.GetBytes(JsonUtility.ToJson(s)));
                    }
                }
            }
            if(activity!=null){
                var e=activity;
                if(!liveBanner)yield return FetchLive(e,e.png);
                if(!liveSound)yield return FetchLive(e,e.wav);
                if(!liveObject)yield return FetchLive(e,e.mesh);
            }
            yield return new WaitForSecondsRealtime(60);
        }
    }
    void ApplyLive(LiveSchedule s,long age){
        liveStart=s.now+age;liveTick=Time.realtimeSinceStartupAsDouble;
        LiveEvent e=s.events?.Length==1?s.events[0]:null;
        if(e==null||e.start>LiveTime||e.end<=LiveTime||string.IsNullOrEmpty(e.revision)||string.IsNullOrEmpty(e.id)||
           e.kit<0||e.kit>4||e.mode<0||e.mode>5||e.level<0||e.level>4||e.goal<1||string.IsNullOrEmpty(e.color)||
           !ColorUtility.TryParseHtmlString(e.color,out var tint)){ClearLive();return;}
        if(activity?.revision==e.revision)return;
        ClearLive();activity=e;liveTint=tint;liveSlot=-1;
        foreach(var name in new[]{e.png,e.wav,e.mesh})LoadLive(name);
    }
    void ClearLive(bool restore=true){
        if(activity==null)return;
        EndYear(restore);yearPlayed=false;
        activity=null;revealed=false;liveNotice=null;
        if(liveObject)Destroy(liveObject);
        if(liveMat)Destroy(liveMat);
        if(liveMesh)Destroy(liveMesh);
        if(liveBanner)Destroy(liveBanner);
        if(liveSound)Destroy(liveSound);
        liveObject=null;liveSound=null;liveBanner=null;liveMesh=null;liveMat=null;liveYaw=null;
        if(restore&&LocalCourt&&(page==Page.Home||page==Page.Play||page==Page.Pause||paused))DressForPlay();
    }
    static bool LiveName(string name)=>name!=null&&System.Text.RegularExpressions.Regex.IsMatch(name,@"\A[a-f0-9]{64}\.(png|wav|mesh)\z");
    IEnumerator FetchLive(LiveEvent e,string name){
        if(activity!=e||!LiveName(name))yield break;
        using(var r=UnityWebRequest.Get(liveHost+"/media/"+name)){
            r.timeout=12;r.redirectLimit=0;
            var op=r.SendWebRequest();
            while(!op.isDone){if(r.downloadedBytes>2097152||activity!=e){r.Abort();yield break;}yield return null;}
            if(activity==e&&r.result==UnityWebRequest.Result.Success&&r.downloadedBytes<=2097152)LoadLive(name,r.downloadHandler.data);
        }
    }
    void LoadLive(string name,byte[] data=null){
        if(!LiveName(name))return;
        try{
            bool fresh=data!=null;
            if(!fresh){
                var file=Path.Combine(liveDir,name);
                if(!File.Exists(file)||new FileInfo(file).Length>2097152)return;
                data=File.ReadAllBytes(file);
            }
            using(var hash=SHA256.Create()){
                if(BitConverter.ToString(hash.ComputeHash(data)).Replace("-","").ToLowerInvariant()!=name.Substring(0,64))return;
            }
            if(name.EndsWith(".png")){
                if(data.Length<33||data[16]+data[17]+data[20]+data[21]!=0||data[18]*256+data[19]>2048||data[22]*256+data[23]>2048)return;
                var image=new Texture2D(2,2);
                if(!image.LoadImage(data,true)){Destroy(image);return;}
                liveBanner=image;
            }else if(name.EndsWith(".wav")){
                if(data.Length<46)return;
                int hz=BitConverter.ToInt32(data,24);
                if(hz<8000||hz>48000)return;
                float[] samples=new float[(data.Length-44)/2];
                for(int i=0;i<samples.Length;i++)samples[i]=BitConverter.ToInt16(data,44+2*i)/32768f;
                liveSound=AudioClip.Create("Event",samples.Length,1,hz,false);
                liveSound.SetData(samples,0);
                if(fresh&&revealed)PlayLiveSound();
            }else{
                var shape=ReadLive<LiveShape>(Encoding.UTF8.GetString(data));
                if(shape?.vertices==null||shape.triangles==null||shape.vertices.Length>18000||shape.triangles.Length>36000)return;
                var v=new Vector3[shape.vertices.Length/3];
                for(int i=0;i<v.Length;i++)v[i]=new Vector3(shape.vertices[i*3],shape.vertices[i*3+1],shape.vertices[i*3+2]);
                if(Array.Exists(shape.triangles,i=>i<0||i>=v.Length))return;
                liveYaw=shape.yaw;
                liveMesh=new Mesh{vertices=v,triangles=shape.triangles};liveMesh.RecalculateNormals();
                liveObject=new GameObject("Event decoration");liveObject.transform.SetParent(transform,false);
                liveObject.AddComponent<MeshFilter>().sharedMesh=liveMesh;
                liveMat=Surface(Convert.ToInt32(activity.color.Substring(1),16));
                liveObject.AddComponent<MeshRenderer>().sharedMaterial=liveMat;
                liveObject.SetActive(false);
            }
            if(fresh)SaveLive(name,data);
        }catch(Exception ex){Debug.LogWarning("Event media: "+ex.Message);}
    }
    void PlayLiveSound(){if(liveSound&&speaker)speaker.PlayOneShot(liveSound,page==Page.Play?.55f:.055f*media[2]);}
    void TickLive(){
        if(activity==null)return;
        if(LiveTime>=activity.end){ClearLive();return;}
        if(liveSlot!=activeSlot){
            liveSlot=activeSlot;secretCount=0;revealed=false;liveNotice=null;
        }
        if(LocalCourt){
            if(!revealed){
                bool match=!InLesson&&page==Page.Play&&singles&&duel!=null&&!duel.Friends;
                if(page==Page.Home&&!newsOpen&&!updatePanel&&activity.trigger=="secret"&&Input.GetKeyDown(KeyCode.F4)){
                    if(Time.unscaledTime-lastSecret>1.5)secretCount=0;
                    lastSecret=Time.unscaledTime;secretCount++;
                }
                if((activity.trigger=="home"&&page==Page.Home)||(activity.trigger=="secret"&&secretCount>=activity.goal)||
                   (match&&((activity.trigger=="score"&&duel.Score.A>=activity.goal)||(activity.trigger=="rally"&&duel.Longest>=activity.goal)))){
                    revealed=true;lastReveal=Time.unscaledTime;DressForPlay();PlayLiveSound();
                }
            }
            if(!InLesson&&challenge==activity&&page==Page.Play&&singles&&duel.Score.GamesA==2&&!LiveWon){
                PlayerPrefs.SetString(EventKey+"win",activity.revision);PlayerPrefs.Save();
            }
        }
        if(liveObject){
            liveObject.SetActive(ShowingLive&&(page==Page.Play||page==Page.Home));
            float t=quiet?0:Time.unscaledTime;
            liveObject.transform.localPosition=new Vector3(0,4.2f+(activity.motion=="bob"?.25f*Mathf.Sin(t*2):0),9);
            float angle=activity.motion=="spin"?t*45:0;
            if(liveYaw!=null&&liveYaw.Length>1){
                float frame=Mathf.Repeat(t*12,liveYaw.Length);
                int index=(int)frame;
                angle+=Mathf.LerpAngle(liveYaw[index],liveYaw[(index+1)%liveYaw.Length],frame-index);
            }
            liveObject.transform.localRotation=Quaternion.Euler(0,angle,0);
        }
    }
    bool LiveWon=>PlayerPrefs.GetString(EventKey+"win")==activity.revision;
    void LiveDifficulty(){
        if(challenge==null||!LocalCourt)return;
        duel.Difficulty=duel.ErrorTier=challenge.level;
        duel.Adaptive=false;
    }
    void BeginLiveChallenge(){
        challenge=activity;discipline=Singles.Format(activity.mode);
        Begin(true);
    }
    bool LiveInput(){
        if(page!=Page.Home||liveDir==null)return false;
        if(Input.GetKeyDown(KeyCode.B)){
            string all=PlayerPrefs.GetString(LiveKey+"titles");
            if(all.Length==0)return false;
            var choices=(all+"\n").Split('\n');
            int i=Array.IndexOf(choices,PlayerPrefs.GetString(LiveKey+"badge"));
            PlayerPrefs.SetString(LiveKey+"badge",choices[(i+1)%choices.Length]);PlayerPrefs.Save();return true;
        }
        if(!ShowingLive)return false;
        if(activity.mode>0&&Input.GetKeyDown(KeyCode.T)){
            BeginLiveChallenge();return true;
        }
        if(Input.GetKeyDown(KeyCode.C)&&!claiming&&!PlayerPrefs.HasKey(EventKey+"claimed")&&!string.IsNullOrEmpty(activity.reward)&&(!activity.win||LiveWon)){
            StartCoroutine(ClaimLive());return true;
        }
        return false;
    }
    IEnumerator ClaimLive(){
        var e=activity;
        var key=LiveKey;
        var profile=PlayerPrefs.GetString(key+"profile");
        if(profile==""){profile=Guid.NewGuid().ToString("N");PlayerPrefs.SetString(key+"profile",profile);PlayerPrefs.Save();}
        var claim=new LiveClaim{id=e.id,revision=e.revision,profile=profile,won=LiveWon};
        claiming=true;
        using(var req=new UnityWebRequest(liveHost+"/claim","POST")){
            req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(claim)));
            req.downloadHandler=new DownloadHandlerBuffer();req.timeout=8;req.redirectLimit=0;
            req.SetRequestHeader("Content-Type","application/json");
            yield return req.SendWebRequest();
            claiming=false;
            var grant=req.result==UnityWebRequest.Result.Success?ReadLive<LiveClaim>(req.downloadHandler.text):null;
            if(grant==null||grant.id!=e.id||string.IsNullOrEmpty(grant.reward)||grant.reward.Length>12||grant.reward.IndexOfAny(new[]{'\n','\r','<','>'})>=0){
                if(activity==e&&key==LiveKey)liveNotice="领取失败，请检查联网和活动时间";
                yield break;
            }
            string all=PlayerPrefs.GetString(key+"titles");
            if(Array.IndexOf(all.Split('\n'),grant.reward)<0)PlayerPrefs.SetString(key+"titles",all==""?grant.reward:all+"\n"+grant.reward);
            PlayerPrefs.SetString(key+"badge",grant.reward);
            PlayerPrefs.SetInt(key+e.id+".claimed",1);PlayerPrefs.Save();
            if(activity==e&&key==LiveKey)liveNotice=null;
        }
    }
    void DrawLive(){
        if(liveDir==null||newsOpen||updatePanel||feature||viewing||inspectStats)return;
        if(page==Page.Home&&PlayerPrefs.HasKey(LiveKey+"titles")){
            string badge=PlayerPrefs.GetString(LiveKey+"badge");
            Type(canvasW-510,115,435,30,(badge==""?"":badge+"    /    ")+"B  切换称号",19,ui,Ivory,TextAnchor.MiddleRight);
        }
        if(!ShowingLive||(page!=Page.Home&&page!=Page.Play))return;
        if(NewYearEvent){
            if(page==Page.Home)Type(canvasW-510,155,435,36,"F4   新年快乐   /   2027",19,ui,liveTint,TextAnchor.MiddleRight);
            return;
        }
        if(!quiet&&activity.effect!="none"){
            float t=Time.unscaledTime;
            for(int i=0;i<36;i++){
                float u=Mathf.Repeat(t*.26f+i*.618f,1),a=i*2.4f;
                float px=(i%2==0?.08f:.92f)*canvasW,py=canvasH*.28f;
                if(activity.effect=="snow"){
                    px+=Mathf.Sin(a+t)*92;py=u*canvasH;
                }else{
                    u=Mathf.Repeat(t*.62f,1);px+=Mathf.Cos(a)*115*u;py+=Mathf.Sin(a)*115*u+65*u*u;
                }
                Fill(px,py,4,activity.effect=="snow"?4:10,Alpha(liveTint,1-u),a*57);
            }
        }
        if(page==Page.Play&&activity.trigger!="home"&&Time.unscaledTime-lastReveal<5){
            Fill(canvasW*.5f-265,104,530,52,Panel);
            Type(canvasW*.5f-248,107,496,45,activity.title,20,menuFont,liveTint,TextAnchor.MiddleCenter);
        }
        if(page!=Page.Home)return;
        float left=canvasW-568,top=154;
        bool banner=liveBanner!=null;
        Fill(left,top,496,banner?366:246,Panel);
        if(banner){Block<RawImage>(left,top,496,120,Color.white).texture=liveBanner;top+=120;}
        Fill(left,top,496,3,liveTint);
        Type(left+20,top+12,460,40,activity.title,20,menuFont,liveTint);
        string msg=activity.message??"";
        for(int i=0;i<msg.Length&&i<52;i+=26)Type(left+20,top+55+i,460,26,msg.Substring(i,Math.Min(26,msg.Length-i)),17,ui,Ivory);
        var leftTime=TimeSpan.FromSeconds(Math.Max(0,activity.end-LiveTime));
        Type(left+20,top+110,460,28,$"剩余 {leftTime.Days} 天 {leftTime:hh\\:mm\\:ss}",17,ui,Frost);
        if(activity.mode>0)Type(left+20,top+143,460,30,"T   挑战 · "+FormatName(Singles.Format(activity.mode))+"  /  Lv."+activity.level+
            (activity.rule=="power"?"  强力击球":activity.rule=="stamina"?"  耐力考验":""),18,ui,liveTint);
        if(!string.IsNullOrEmpty(activity.reward)){
            string action=PlayerPrefs.HasKey(EventKey+"claimed")?"已领取":claiming?"领取中":activity.win&&!LiveWon?"挑战获胜后领取":"C  联网领取";
            Type(left+20,top+181,460,36,liveNotice??(action+"  ·  "+activity.reward),18,ui,Ivory);
        }
    }
 }
}

using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    static readonly string[] Tracks={"FeatherLine","First Light","Velocity","Afterglow","Off Court","Footwork","Rising Star","Road to Glory","Centre Court","Deciding Point","One More Rally","Above the Net","HalfCourt"};
    static readonly int[] Rotation={1,2,3,7,12,0};
    static readonly int[] CueParent={0,8,5,9,7,10,11};
    const int Logo=13,WalkOn=14,BreakBeat=15,Highlight=16,Victory=17,Loss=18,Champion=19;
    // Retain overlapping tails when a second skip arrives during a crossfade.
    sealed class Tail {
        public AudioSource source;
        public float start,progress,duration;
    }
    readonly System.Collections.Generic.List<Tail> tails=new System.Collections.Generic.List<Tail>();
    float musicGain,transport=1;
    bool suspended;
    AudioSource NewDeck(){
        var deck=gameObject.AddComponent<AudioSource>();
        deck.playOnAwake=false;deck.volume=0;return deck;
    }
    int song=-1,sceneSong=-3,menuSong=-1;
    bool shuffled,musicPaused;
    float menuTime,toastUntil,blend,fadeDuration,duck=1;
    readonly float[] spectrum=new float[128];
    bool EnabledSong(int i)=>media[15+i]==1;
    int ParentTrack(int i)=>i<Tracks.Length?i:CueParent[i-Tracks.Length];
    void MenuMusic(){
        theme=NewDeck();
        musicGain=media[0]*.1f;
        shuffled=PlayerPrefs.GetInt(pref+"shuffle",1)!=0;
        menuSong=PlayerPrefs.GetInt(pref+"menuSong",-1);
        menuTime=PlayerPrefs.GetFloat(pref+"menuTime",0);
        if(menuSong<0 || menuSong>=Tracks.Length || !EnabledSong(menuSong)){menuSong=-1;NextMenu(1);}
        if(EnabledSong(0))SwitchMusic(Logo);
    }
    void SaveMusic(){
        if(song==menuSong && sceneSong==-1 && song>=0)menuTime=theme.time;
        if(verify)return;
        PlayerPrefs.SetInt(pref+"menuSong",menuSong);
        PlayerPrefs.SetFloat(pref+"menuTime",menuTime);
    }
    void NextMenu(int step,bool manual=false){
        int n=manual?Tracks.Length:Rotation.Length;
        int start=manual?menuSong:System.Array.IndexOf(Rotation,menuSong);
        int pick=-1,count=0;
        for(int j=1;j<=n;j++){
            int k=(start+step*j+n)%n;
            int id=manual?k:Rotation[k];
            if(!EnabledSong(id) || id==menuSong)continue;
            if(!shuffled || manual){pick=id;break;}
            if(Random.Range(0,++count)==0)pick=id;
        }
        if(pick<0 && menuSong>=0 && EnabledSong(menuSong))pick=menuSong;
        if(pick<0 && !manual){NextMenu(step,true);return;}
        menuSong=pick;menuTime=0;
    }
    void SwitchMusic(int next,float offset=0){
        fadeDuration=next<0?.24f:next>=Logo?.45f:2.6f;
        blend=0;
        if(theme.isPlaying && theme.volume>0){
            foreach(var tail in tails){
                tail.start=tail.source.volume;tail.progress=0;
                tail.duration=Mathf.Min(.24f,fadeDuration);
            }
            tails.Add(new Tail{source=theme,start=theme.volume,duration=fadeDuration});
            theme=NewDeck();
        }else theme.Stop();
        song=next;
        if(next<0){theme.clip=null;return;}
        string file=next>=Logo?"Cut"+(next-Logo):Tracks[next].Replace(" ","");
        theme.clip=next>=Logo && warmCuts[next-Logo]?warmCuts[next-Logo]:Sound(file);theme.volume=0;
        theme.time=offset>=0 && offset<theme.clip.length-3?offset:0;
        theme.loop=next<Logo && sceneSong!=-1 && next!=11;
        if(!suspended)theme.Play();
        toastUntil=NowUI+5;
    }
    int MusicScene(){
        if(page==Page.Settings || page==Page.Studio)return 4;
        if(page==Page.Campus)return 6;
        if(page==Page.Tour)return 7;
        if(paused)return -2;
        if(page!=Page.Play)return -1;
        if(viewing || lab)return Highlight;
        if(!singles)return 5;
        if(duel.Show==Segment.Entrance)return WalkOn;
        if(duel.Show==Segment.Replay)return Highlight;
        if(InLesson)return -2;
        if(duel.State==RallyState.Final){
            if(duel.Score.GamesA!=2)return Loss;
            if(touring && tourRound==6)return 11;
            return campusPlay || touring?Champion:Victory;
        }
        if(duel.State==RallyState.BetweenGames || duel.State==RallyState.Interval)return BreakBeat;
        return -2;
    }
    void MusicTick(){
        float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
        bool stop=musicPaused || feature;
        if(suspended && !stop){
            suspended=false;
            if(song>=0){theme.UnPause();if(!theme.isPlaying)theme.Play();}
        }
        int target=feature?sceneSong:MusicScene();
        if(target>=0 && !EnabledSong(ParentTrack(target)))target=-2;
        if(!feature && page==Page.Home && !newsOpen && !updatePanel){
            int step=Input.GetKeyDown(KeyCode.F5)?-1:Input.GetKeyDown(KeyCode.F7)?1:0;
            if(Input.GetKeyDown(KeyCode.F9)){
                shuffled=!shuffled;PlayerPrefs.SetInt(pref+"shuffle",shuffled?1:0);toastUntil=NowUI+5;
            }
            if(Input.GetKeyDown(KeyCode.F6)){
                musicPaused=!musicPaused;toastUntil=NowUI+5;
            }
            if(step!=0){NextMenu(step,true);sceneSong=-1;SwitchMusic(menuSong);}
        }
        if(song==Logo && EnabledSong(0) && target==-1 && (musicPaused || theme.isPlaying && theme.clip.length-theme.time>2.6f))target=Logo;
        if(menuSong<0 || !EnabledSong(menuSong))NextMenu(1);
        if(target!=sceneSong){
            if(sceneSong==-1)SaveMusic();
            sceneSong=target;
            if(target==-1)SwitchMusic(menuSong,menuTime);
            else if(target!=song)SwitchMusic(target<0?-1:target);else theme.loop=target>=0 && target<Logo && target!=11;
        }else if(target==-1 && !musicPaused && (song!=menuSong || song>=0 && (!theme.isPlaying || theme.clip.length-theme.time<=2.6f))){
            if(song==menuSong)NextMenu(1);
            SwitchMusic(menuSong);
        }
        bool speech=hangover>0 || testMic;
        foreach(float until in talkUntil)speech|=until>NowUI;
        transport=Mathf.MoveTowards(transport,stop?0:1,dt/(stop?.38f:.65f));
        musicGain=Mathf.MoveTowards(musicGain,media[0]*.1f,dt/.5f);
        if(transport==0 && !suspended){
            suspended=true;theme.Pause();
        }
        duck=Mathf.MoveTowards(duck,speech?.23f:1,dt*(speech?6:1.35f));
        float gain=(page==Page.Room?.17f:page==Page.Play?.42f:.65f)*musicGain*duck*Mathf.SmoothStep(0,1,transport);
        if(stands.isPlaying)gain*=.66f;
        if(umpire.isPlaying)gain*=.4f;
        blend=Mathf.Min(1,blend+dt/Mathf.Max(.01f,fadeDuration));
        theme.volume=(song==12?.86f:1)*gain*Mathf.Sin(blend*1.570796f);
        for(int i=tails.Count-1;i>=0;i--){
            var tail=tails[i];
            tail.progress=Mathf.Min(1,tail.progress+dt/tail.duration);
            tail.source.volume=Mathf.Min(tail.start,gain)*Mathf.Cos(tail.progress*1.570796f);
            if(tail.progress<1 && !suspended && tail.source.isPlaying)continue;
            tail.source.Stop();Destroy(tail.source);tails.RemoveAt(i);
        }
    }
    static string MusicTime(float t)=>((int)t/60).ToString("00")+":"+((int)t%60).ToString("00");
    void MusicCard(){
        if(!theme || song<0 || media[0]==0 || page!=Page.Home || feature || updatePanel || newsOpen)return;
        float remaining=toastUntil-NowUI;
        float x=canvasW-406,y=canvasH-208;
        bool hover=Input.mousePosition.x/unit>x && canvasH-Input.mousePosition.y/unit>y && canvasH-Input.mousePosition.y/unit<y+126;
        if(!hover && remaining<=0)return;
        float old=paintAlpha;paintAlpha*=hover?1:Mathf.Clamp01(remaining*2.5f);
        Fill(x,y,368,126,Alpha(Night,.85f));
        theme.GetOutputData(spectrum,0);
        for(int i=0;i<5;i++){
            float peak=0;for(int j=0;j<24;j++)peak=Mathf.Max(peak,Mathf.Abs(spectrum[i*24+j]));
            float h=3+Mathf.Min(19,peak*75);
            Fill(x+18+i*6,y+33-h,3,h,Wire);
        }
        Type(x+60,y+5,293,34,Tracks[ParentTrack(song)].ToUpperInvariant(),18,latinFont,Ivory);
        Type(x+18,y+36,335,22,"FeatherLine Original Soundtrack",13,latinFont,Ice);
        Type(x+18,y+60,49,23,MusicTime(theme.time),14,latinFont,Frost);
        Type(x+306,y+60,49,23,MusicTime(theme.clip.length),14,latinFont,Frost);
        Fill(x+70,y+71,222,2,LiveCell);Fill(x+70,y+71,222*theme.time/theme.clip.length,2,Ice);
        Type(x+18,y+87,340,28,"F5 上一首    F6 "+(musicPaused?"继续":"暂停")+"    F7 下一首    F9 "+(shuffled?"随机":"顺序"),15,ui,Frost);
        paintAlpha=old;
    }
 }
}

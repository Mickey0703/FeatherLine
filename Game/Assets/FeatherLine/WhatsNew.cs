using System.Collections;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        // Update these four highlights with the release. Bundled copy also works offline.
        static readonly (string title,string detail,string keys)[] highlights={
            ("游戏原声","新增 12 首音乐，按 F6 暂停或继续，按 F9 切换播放顺序。","F5 上一首    F7 下一首"),
            ("场上节奏","球员保持满体力。跨步救球需要提前向来球方向移动。","WASD 跑位"),
            ("赛事画面","统一技术统计数字，缩短发球提示条，细化场边裁判。","比赛统计"),
            ("麦克风测试","在设备、增益或测试项按 Enter 开始或停止测试。","设置    音频")
        };
        bool newsOpen;
        float newsAt;
        Rect NewsLink=>new Rect(canvasW-330,31,260,40);
        Rect NewsButton=>new Rect(canvasW/2+151,canvasH/2+193,226,52);
        string NewsKey=>pref+"seenHighlights."+Application.version;
        void OpenNews(){
            newsOpen=true;newsAt=NowUI;
        }
        void FirstLaunchNews(string key){
            if(!PlayerPrefs.HasKey(key))OpenNews();
        }
        void CloseNews(string key){
            newsOpen=false;
            if(PlayerPrefs.HasKey(key))return;
            PlayerPrefs.SetInt(key,1);PlayerPrefs.Save();
        }
        bool NewsInput(){
            if(page!=Page.Home || updatePanel)return false;
            Measure();
            var mouse=Input.mousePosition;
            var pos=new Vector2(mouse.x/unit,canvasH-mouse.y/unit);
            bool click=Input.GetMouseButtonDown(0);
            if(!newsOpen){
                if(!Input.GetKeyDown(KeyCode.F3) && !(click && NewsLink.Contains(pos)))return false;
                OpenNews();return true;
            }
            Lobby();
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) ||
               Input.GetKeyDown(KeyCode.KeypadEnter) || click && NewsButton.Contains(pos))CloseNews(NewsKey);
            return true;
        }
        void DrawNews(){
            float t=quiet?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((NowUI-newsAt)/.2f));
            float x=canvasW/2-422,y=canvasH/2-282;
            float saved=paintAlpha;paintAlpha=t;
            Fill(0,0,canvasW,canvasH,new Color(.012f,.023f,.055f,.76f));
            Fill(x,y,844,564,Night);
            Glow(x,y,152,Wire,.7f);
            Type(x+46,y+26,540,33,"FEATHERLINE    /    v"+DisplayVersion,17,latinFont,Wire);
            Type(x+44,y+59,550,65,"本次更新",44,chineseTitle,Ivory,TextAnchor.MiddleLeft);
            Art(marks[0],x+716,y+39,74,74,Alpha(Ice,.72f));
            for(int i=0;i<highlights.Length;i++){
                float row=y+135+i*80;
                var item=highlights[i];
                Fill(x+46,row,752,1,Alpha(Frost,.17f));
                Type(x+46,row+11,52,30,(i+1).ToString("D2"),18,latinFont,Ice);
                Type(x+99,row+7,470,37,item.title,24,menuFont,Ivory,TextAnchor.MiddleLeft);
                Type(x+99,row+41,653,28,item.detail,17,ui,Frost);
                Type(x+556,row+8,242,34,item.keys,17,ui,Ice,TextAnchor.MiddleRight);
            }
            var b=NewsButton;
            Fill(b.x,b.y,b.width,b.height,Wire);
            Keys(b.x,b.y,b.width,b.height,"Enter   继续",20,ui,InkBlack,TextAnchor.MiddleCenter);
            Keys(x+46,b.y,475,b.height,"F3   再次查看       Esc   关闭",17,ui,Frost);
            paintAlpha=saved;
        }
        IEnumerator NewsProbe(){
            string key="fl120.test.news."+System.Guid.NewGuid().ToString("N");
            FirstLaunchNews(key);
            yield return new WaitForSecondsRealtime(.7f);
            bool first=newsOpen && page==Page.Home;
            Capture("WhatsNew");
            CloseNews(key);
            FirstLaunchNews(key);
            bool once=!newsOpen;
            FirstLaunchNews(key+".next");
            bool upgrade=newsOpen;
            PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();
            bool ok=first && once && upgrade;
            Debug.Log($"NEWS_CHECK first={first} once={once} upgrade={upgrade}");
            remoteVersion="v9.9.9";offer=new ReleaseUpdate.Asset{size=130*1048576};
            patch=PatchState.Offered;
            ok&=!OfferReminder() && !updatePanel;
            newsOpen=false;Open(Page.Quick);
            ok&=!OfferReminder() && !updatePanel;
            Open(Page.Home);ok&=OfferReminder() && updatePanel;
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            ok&=HasCaption("发现新版") && HasCaption("下载并安装") && HasCaption("稍后更新");
            SaveOptionsScreen("UpdateReminder");
            updatePanel=false;
            ok&=!OfferReminder() && !updatePanel;
            patch=PatchState.Current;remindedVersion=null;
            ok&=!OfferReminder() && !updatePanel;
            Debug.Log("REMINDER_CHECK deferred once current="+ok);
            Application.Quit(ok?0:7);
        }
    }
}

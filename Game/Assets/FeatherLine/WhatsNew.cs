using System.Collections;
using UnityEngine;

namespace FeatherLine {
    public sealed partial class CourtView {
        // Update these four highlights with the release. Bundled copy also works offline.
        static readonly (string title,string detail,string keys)[] highlights={
            ("四人好友双打","自由组队，四人准备后自动测速，选择比赛主机。","好友对战"),
            ("双打轮转与喊球","进攻时前后配合，防守时左右补位。中间球可主动喊球。","F 我来    E 你接"),
            ("单打与双打语音","双打等待室也能通话。按 T 开关麦克风，按 N 静音。","Y 切换频道"),
            ("击球与步法","把握甜区，提前制动。追到低球时有机会跨步救球。","WASD 跑位")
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
            Type(x+44,y+59,550,65,"本次更新",44,ui,Ivory,TextAnchor.MiddleLeft,true);
            Art(marks[0],x+716,y+39,74,74,Alpha(Ice,.72f));
            for(int i=0;i<highlights.Length;i++){
                float row=y+135+i*80;
                var item=highlights[i];
                Fill(x+46,row,752,1,Alpha(Frost,.17f));
                Type(x+46,row+11,52,30,(i+1).ToString("D2"),18,codeFont,Ice);
                Type(x+99,row+7,470,37,item.title,24,ui,Ivory,TextAnchor.MiddleLeft,true);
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
            Application.Quit(ok?0:7);
        }
    }
}

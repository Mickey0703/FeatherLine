using UnityEngine;
using UnityEngine.UI;
namespace FeatherLine
{
    public sealed partial class CourtView
    {
        readonly float[] focusFrom=new float[16],focusAt=new float[16],focusTo=new float[16];
        readonly float[] rowDelay={0,.05f,.095f,.134f,.167f,.197f,.227f,.25f};
        bool instantKeys,quiet;
        float demoClock=-1;
        float NowUI=>demoClock<0?Time.unscaledTime:demoClock;
        static float Cubic(float t,float a,float b){
            float s=1-t;return 3*s*s*t*a+3*s*t*t*b+t*t*t;
        }
        // Invert the time coordinate, then evaluate the response coordinate.
        static float Response(float x,float a=.23f,float b=1,float c=.32f,float d=1){
            if(x<=0)return 0;if(x>=1)return 1;
            float lo=0,hi=1;
            for(int j=0;j<12;j++){
                float mid=(lo+hi)*.5f;
                if(Cubic(mid,a,c)<x)lo=mid;else hi=mid;
            }
            return Cubic((lo+hi)*.5f,b,d);
        }
        float Focus(int i){
            if(quiet || instantKeys)return focusTo[i];
            if(i==pressedRow && pressedInside)return 1;
            float dt=NowUI-focusAt[i];
            float u=focusTo[i]>0?Response(dt/.18f,.24f,.76f,.26f,1):Response(dt/.16f);
            return Mathf.Lerp(focusFrom[i],focusTo[i],u);
        }
        void Retarget(){
            if(paintedSelection==selected)return;
            bool fresh=paintedSelection<0;
            float clock=NowUI;
            for(int i=0;i<Rows;i++){
                float goal=i==selected?1:0;
                if(!fresh&&goal==focusTo[i])continue;
                focusFrom[i]=fresh||instantKeys?goal:Focus(i);
                focusAt[i]=clock;focusTo[i]=goal;
            }
            paintedSelection=selected;selectedAt=clock;
        }
        void Art(Texture2D t,float x,float y,float w,float h,Color color){
            Block<RawImage>(x,y,w,h,color).texture=t;
        }
        static Color Alpha(Color c,float a){c.a*=Mathf.Clamp01(a);return c;}
        void MenuRail(float y){
            float entry=quiet||instantKeys?1:Response((NowUI-opened)/.42f,.22f,.78f,.15f,1);
            float x=88-25*(1-entry);
            if(page==Page.Home){
                Type(x,y-359,620,138,"FeatherLine",111,displayFont,Alpha(new Color32(232,233,229,255),entry));
                if(entry>0)Art(wordmarkLines,x+2,y-237,292*entry,30,Alpha(Wire,.86f*entry));
                Type(x+4,y-198,452,37,"中央球场",18,ui,Alpha(Frost,entry));
                UpdateBadge();
                Type(NewsLink.x,NewsLink.y,NewsLink.width,NewsLink.height,"F3   本次更新    /    v"+DisplayVersion,17,ui,Alpha(Ivory,entry),TextAnchor.MiddleRight);
            }else Type(x,y-262,511,110,"暂停",65,chineseTitle,Alpha(Color.white,entry),TextAnchor.MiddleLeft);
            Keys(88,canvasH-84,650,38,quiet?"↑ ↓   选择        Enter   确认        F8   开启动效":"↑ ↓   选择        Enter   确认        F8   简化动效",17,ui,Frost);
        }
        void DrawChoice(int i,bool guide){
            Rect r=Row(i);
            float enter=quiet||instantKeys?1:Response((NowUI-opened-rowDelay[i])/.32f,.23f,.8f,.25f,1);
            float f=Focus(i),x=r.x-18*(1-enter),y=r.y,w=r.width,h=r.height;
            Color ink=Color.Lerp(new Color32(211,218,228,255),Ivory,f);
            if(f>0){
                Art(fade,x,y,w,h,Alpha(FocusSurface,.76f*f*enter));
                Fill(x,y+6,3,h-12,Alpha(Wire,f*enter));
            }
            int symbol=guide?17:page==Page.Pause?(i==0?20:i==1?21:i==4?17:i):homeOptions[i].icon;
            if(pressedInside && pressedRow==i)Fill(x+3,y,w-3,h,new Color32(179,214,242,29));
            float offset=quiet?0:10*f;
            Art(marks[symbol],x+19+offset,y+(h-26)/2,26,26,Alpha(Color.Lerp(Frost,Wire,f),enter));
            string name=guide?"返回":touring && i==4?"返回巡回赛":campusPlay && i==4?"返回周历":page==Page.Home?homeOptions[i].label:pauseOptions[i];
            Type(x+73+offset,y,285,h,name,25+Mathf.RoundToInt(f*2),menuFont,Alpha(ink,enter),TextAnchor.MiddleLeft);
            if(f>0)Type(x+w-48,y-2,36,h,"›",30,ui,Alpha(Ivory,f*enter));
        }
        System.Collections.IEnumerator ArcPreview(){
            string folder=System.IO.Path.Combine(Application.dataPath,"../ArcCheck");
            System.IO.Directory.CreateDirectory(folder);
            bool movie=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--frames")>=0;
            quiet=false;instantKeys=false;
            yield return null;
            demoClock=0;
            Open(Page.Home);
            for(int i=0;i<150;i++){
                demoClock=i/30f;
                if(i==28)selected=1;
                if(i==46)selected=6;
                if(i==50)selected=7;
                if(i==71)Open(Page.Settings);
                if(i==99)SwitchTab(3);
                if(i==120)SwitchTab(2);
                if(i==137)SwitchTab(1);
                Lobby();FootShadows();PaintUI();
                if(movie)Capture("ArcCheck/UI"+i.ToString("000"));
                if(i==25)Capture("ArcCheck/Home");
                if(i==116)Capture("ArcCheck/Quality");
                if(i==134)Capture("ArcCheck/Assist");
                if(i%5==0)yield return null;
            }
            var tips=new System.Collections.Generic.HashSet<string>();
            for(int t=0;t<tabs.Length;t++){
                SwitchTab(t);
                for(int i=0;i<Rows;i++){
                    selected=i;instantKeys=true;PaintUI();
                    string tip=SettingHint(CurrentRows[i]);
                    if(!tips.Add(tip)||string.IsNullOrWhiteSpace(tip))throw new System.Exception("Invalid option "+i);
                    foreach(char c in tip)if(!ui.HasCharacter(c))throw new System.Exception("Missing glyph "+c);
                }
            }
            quiet=true;Open(Page.Help);PaintUI();
            Debug.Log("ARC_MENU_OK tips="+tips.Count+" frames="+(movie?150:0)+" fastHover=true");
            Application.Quit();
        }
    }
}

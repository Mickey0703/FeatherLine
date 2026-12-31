using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
    public sealed partial class CourtView {
        static readonly Color Wire=new Color32(234,245,43,255),Ice=new Color32(103,217,232,255),
            FocusSurface=new Color32(34,46,62,217),Night=new Color32(9,13,22,252);
        static readonly Color Ivory=new Color32(241,243,245,255);
        int lastFocus=-1;
        Page previousMenu;
        float focusStart,lastTick=-1;
        void MenuFocus(){
            int row=page==Page.Tour?tourRow:page==Page.Studio?studioRow:page==Page.Campus?campusRow:page==Page.Settings?tab*32+selected:selected;
            if(previousMenu==page && lastFocus==row)return;
            if(previousMenu==page && !verify && page!=Page.Play && Time.unscaledTime-lastTick>.075f){
                speaker.PlayOneShot(dropSound,.095f);lastTick=Time.unscaledTime;
            }
            focusStart=NowUI;previousMenu=page;lastFocus=row;
        }
        Texture2D vignette;
        void TheatreMask(){
            const int w=512,h=288;
            var colors=new Color32[w*h];var grain=new System.Random(81);
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                float u=i/(float)w,v=j/(float)h;
                float rim=Mathf.Clamp01((u-.65f)*(u-.65f)*2.7f+(v-.58f)*(v-.58f)*2.1f);
                float edge=1-Mathf.SmoothStep(0,1,Mathf.Min(1,v*5));
                float warm=Mathf.Exp(-9*u*u-10*(v-.48f)*(v-.48f));
                colors[j*w+i]=new Color(.015f+.107f*warm,.025f,.061f+.02f*warm,
                    Mathf.Clamp01(.035f+rim*.69f+edge*.51f+.31f*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.22f)/.25f)))+.02f*(float)grain.NextDouble()));
            }
            vignette=SurfaceMap(w,h,colors);
        }
        float portraitPan;
        void Portrait(float t){
            float goal=page==Page.Quick?.15f:page==Page.Career?-.1f:page==Page.Settings?.24f:0;
            portraitPan=quiet?0:Mathf.Lerp(portraitPan,goal,1-Mathf.Exp(-4*Time.unscaledDeltaTime));
            float slide=quiet?0:Mathf.Sin(t*.63f);
            Vector3 center=player.position+Vector3.up*1.26f;
            var view=new Vector3(1.56f+.12f*slide+portraitPan,.08f+portraitPan*.18f,-2.13f+portraitPan*.36f);
            eye.transform.position=center+view;
            eye.transform.LookAt(center-Vector3.Cross(Vector3.up,-view).normalized*.325f*Mathf.Max(1,canvasW/Mathf.Max(1,canvasH)/1.6f));
            eye.fieldOfView=quiet?36:36f+.32f*slide;
        }
        void SettingSummary(float x,float y){
            string a,b,c;
            switch(tab){
                case 6:
                    a="当前工坊档案    0"+(activeSlot+1);b=LoadCard(activeSlot).tag;
                    c="生涯和巡回赛沿用开季时的姓名和球衣。";break;
                case 0:
                    a="输出分辨率";b=Screen.width+" × "+Screen.height;
                    c=sync?"垂直同步已开启":frameCaps[cap]<0?"帧率不限":"帧率上限    "+frameCaps[cap]+" FPS";break;
                case 1:
                    a="人机比赛";b=levels[difficulty];c=adaptive?"电脑会根据连续得分调整难度。":"电脑使用固定难度。";break;
                case 2:
                    int n=0;foreach(bool on in hints)if(on)n++;
                    a="击球辅助";b="已开启 "+n+" 项";c="比赛中按 H 可显示或隐藏辅助提示。";break;
                default:
                    a=Rebuilt?"图像重建":"场景渲染分辨率";
                    b=Rebuilt?(activeMode==1?"DLAA":ProviderName+"   "+OptionValue(Provider(activeMode))):Mathf.RoundToInt(Screen.width*scales[scaleIndex]*.01f)+" × "+Mathf.RoundToInt(Screen.height*scales[scaleIndex]*.01f);
                    c=Rebuilt?"界面使用屏幕分辨率。":"多重采样抗锯齿    "+OptionValue(18);break;
            }
            Type(x,y+520,380,38,a,17,ui,Frost);
            Type(x,y+562,384,58,b,Rebuilt && tab==3?23:30,ui,Ice);
            Keys(x,y+631,384,38,c,17,ui,Frost);
        }
        Texture2D bloom,meshGrid;
        void NeonArt(){
            TheatreMask();
            var pixels=new Color32[128*32];
            for(int j=0;j<32;j++)for(int i=0;i<128;i++){
                float dx=Mathf.Max(0,Mathf.Abs(i-63.5f)-49)/8f,dy=(j-15.5f)/7;
                pixels[j*128+i]=new Color(1,1,1,Mathf.Exp(-dx*dx-dy*dy));
            }
            bloom=SurfaceMap(128,32,pixels);
            var grid=new Color32[128*128];
            for(int j=0;j<128;j++)for(int i=0;i<128;i++)
                grid[j*128+i]=new Color(1,1,1,i==0||j==0?.22f:j%4==0?.07f:0);
            meshGrid=SurfaceMap(128,128,grid);meshGrid.wrapMode=TextureWrapMode.Repeat;
        }
        void Grid(float x,float y,float w,float h,float opacity){
            var g=Block<RawImage>(x,y,w,h,Alpha(Frost,opacity));
            g.texture=meshGrid;g.uvRect=new Rect(0,0,w/105,h/105);
        }
        void Glow(float x,float y,float w,Color c,float intensity=1){
            Art(bloom,x-w*.12f,y-7,w*1.24f,17,Alpha(c,.12f*intensity));
            Fill(x,y,w,3,c);
        }
        void Segments(float x,float y,float width,int count,int current,bool focus){
            float step=width/count,len=step-Mathf.Min(6,step*.18f);
            for(int j=0;j<count;j++){
                float left=x+step*j;
                if(j==current){
                    float peak=quiet||!focus?0:Mathf.Clamp01(1-(NowUI-Mathf.Max(focusStart,changedAt))*4);
                    Glow(left,y,len,focus?Ice:Alpha(Ice,.68f),(focus?1f:.12f)+.45f*peak);
                    if(focus)Fill(left,y+1,len,1,Color.white);
                }else Fill(left,y,len,3,focus?new Color32(82,101,116,255):new Color32(59,65,80,255));
            }
        }
        void Edge(float x,float y,float w,float h,bool focus){
            if(!focus)return;
            Art(fade,x,y,w,h,Alpha(FocusSurface,.83f));
            Fill(x,y+6,3,h-12,Wire);
        }
        CanvasGroup optionLayer;
        readonly System.Collections.Generic.List<Graphic> optionItems=new System.Collections.Generic.List<Graphic>();
        void DrawOptions(){
            // Clip the list as a unit. Its graphics stay separate from the fixed page
            // so a half-visible row cannot overwrite a tab or the footer.
            if(!optionLayer){
                var node=new GameObject("Settings list",typeof(RectTransform),typeof(CanvasGroup),typeof(RectMask2D));
                optionLayer=node.GetComponent<CanvasGroup>();
            }
            var viewport=(RectTransform)optionLayer.transform;
            if(viewport.parent!=currentPage.transform)viewport.SetParent(currentPage.transform,false);
            if(viewport.GetSiblingIndex()!=currentPage.transform.childCount-1)viewport.SetAsLastSibling();
            viewport.gameObject.SetActive(true);
            viewport.anchorMin=viewport.anchorMax=viewport.pivot=Vector2.up;
            viewport.anchoredPosition=new Vector2(SettingsX,-ScrollTrack.y)*unit;
            viewport.sizeDelta=new Vector2(OptionBox(0).width,ScrollTrack.height)*unit;
            var layer=currentPage;var pool=items;int count=itemCount;
            currentPage=optionLayer;items=optionItems;itemCount=0;
            try{
                PaintOptionRows();
                for(int i=itemCount;i<items.Count;i++)if(items[i].gameObject.activeSelf)items[i].gameObject.SetActive(false);
            }finally{
                currentPage=layer;items=pool;itemCount=count;
            }
        }
        void PaintOptionRows(){
            const float x=0;
            for(int i=0;i<CurrentRows.Length;i++){
                var r=OptionBox(i);r.x=0;r.y-=ScrollTrack.y;int id=CurrentRows[i];bool hot=i==selected,locked=Locked(id);
                Edge(r.x,r.y,r.width,r.height,hot && !locked);
                if(locked && hot)Fill(r.x,r.y,4,r.height,Frost);
                Color muted=new Color32(153,163,178,255);
                Color text=locked?muted:hot?Ivory:Secondary;
                string label=id>=51?Tracks[id-51]:labels08[id]+(id==FsrRow && fsrGeneration>0?" "+fsrVersion:"");
                Type(x+26,r.y,306,r.height,label,22,menuFont,locked?muted:hot?Ivory:Secondary);
                if(id==24 || id==26 || id==43 || id==50){
                    Keys(x+724,r.y,92,66,"Enter",16,latinFont,Frost,TextAnchor.MiddleCenter);
                }else if(!locked){
                    Type(x+340,r.y,45,r.height-4,"‹",37,ui,hot?Ice:Frost,TextAnchor.MiddleCenter);
                    Type(x+777,r.y,45,r.height-4,"›",37,ui,hot?Ice:Frost,TextAnchor.MiddleCenter);
                    Segments(x+393,r.y+r.height-13,381,CountFor(id),Choice(id),hot);
                }
                if((id==25||id==27) && Choice(id)>0)Fill(x+426,r.y+17,15,15,KitColors[Choice(id)-1]);
                bool input=id==24 || id==26 || id==43 || id==50;
                Type(x+385,r.y+(locked||input?0:1),396,locked||input?r.height:r.height-18,OptionValue(id),21,(id==24||id==26)?playerNameFont:menuFont,text,TextAnchor.MiddleCenter);
            }
        }
        void SettingsPanel(){
            float x=SettingsX,y=SettingsY;
            Fill(0,0,canvasW,canvasH,new Color(.027f,.04f,.076f,.89f));
            Fill(x+860,y+166,1,508,Alpha(Frost,.18f));
            Type(x,y,310,61,"设置",43,chineseTitle,Ivory,TextAnchor.MiddleLeft);
            Type(x+112,y+10,380,42,"FeatherLine    /    v"+DisplayVersion,18,latinFont,Frost);
            Keys(x+820,y+8,451,42,"Q   /   E    切换分类",19,ui,Ice,TextAnchor.MiddleRight);
            Fill(x,y+67,1272,1,Alpha(Frost,.28f));Glow(x,y+66,46,Wire,.45f);
            for(int i=0;i<tabs.Length;i++){
                var r=TabBox(i);bool on=tab==i;
                if(on)Art(fade,r.x,r.y,r.width,r.height,Alpha(Frost,.05f));
                Type(r.x,r.y,r.width,r.height,tabs[i],22,menuFont,on?Wire:Frost,TextAnchor.MiddleCenter);
                if(on)Fill(r.center.x-29,r.y+r.height-2,58,2,Wire);
            }
            AnimateOptions();
            if(ScrollLimit>0){
                var track=ScrollTrack;var thumb=ScrollThumb;
                Fill(track.center.x-2,track.y,4,track.height,Alpha(Frost,.18f));
                float grip=scrollDrag?9:6;
                Fill(thumb.center.x-grip*.5f,thumb.y,grip,thumb.height,scrollDrag?Ivory:Ice);
                int first=Mathf.RoundToInt(scrollPosition);
                Type(x+1120,y+97,152,30,(first+1)+" – "+(first+VisibleRows)+" / "+CurrentRows.Length,15,latinFont,Frost,TextAnchor.MiddleRight);
            }
            DrawOptions();
            int key=CurrentRows[selected];
            float right=x+886;
            float reveal=quiet||instantKeys?0:12*(1-Response((NowUI-focusStart)/.19f,.19f,.75f,.25f,1));
            Fill(right-12,y+172,410,ScrollTrack.height,new Color32(12,20,32,174));
            Fill(right,y+172,386,1,Alpha(Frost,.34f));
            Type(right+reveal,y+190,386,54,key>=51?Tracks[key-51]:labels08[key],27,menuFont,Ivory,TextAnchor.MiddleLeft);
            if(key==24 || key==26 || key==32){
                string[] lines=key==32?new[]{"精彩回合结束后自动播放慢镜头。","好友对战由房主控制。关闭后仍可","在赛后按 G 回看。"}:
                    new[]{key==24?"单打、双打和自由训练使用这个名字。":"好友会在比分牌和球衣上看到名字。","输入 1 至 10 个英文字母。","按 Enter 保存，清空后按 Enter 恢复默认。"};
                for(int i=0;i<lines.Length;i++)Keys(right+reveal,y+262+i*36,380,34,lines[i],19,ui,Frost);
            }else{
            var help=Block<Text>(right+reveal,y+250,386,179,Frost);
            help.font=ui;help.fontSize=Mathf.RoundToInt(18*unit);help.lineSpacing=1.28f;
            help.horizontalOverflow=HorizontalWrapMode.Wrap;help.verticalOverflow=VerticalWrapMode.Truncate;
            help.alignment=TextAnchor.UpperLeft;help.text=SettingHint(key).TrimEnd('。');
            }
            if(!OptionPreview(key,right,y+438))SettingSummary(right,y);
            Fill(x,y+704,1272,1,Alpha(Frost,.28f));
            var b=ExitBox;Edge(b.x,b.y,b.width,b.height,false);
            Keys(x,b.y,b.width,b.height,editingName>=0?"Esc    取消":"Esc    返回",20,ui,Ice,TextAnchor.MiddleCenter);
            Keys(x+223,b.y,810,b.height,editingName>=0?"输入英文字母    Enter 保存    Delete 清空":"↑ ↓   选择设置项        ← →   调整数值",18,ui,Frost);
            Type(x+965,b.y,307,b.height,editingName>=0?"姓名最多 10 个字母":"更改会自动保存",18,ui,Ice,TextAnchor.MiddleRight);
        }
    }
}

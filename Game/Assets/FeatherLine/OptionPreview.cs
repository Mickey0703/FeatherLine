using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
    public sealed partial class CourtView {
        Camera detailEye;
        RenderTexture detailTexture;
        float nextDetail;
        int detailKey=-1,detailChoice;
        void ClosePreview(){
            if(detailEye)Destroy(detailEye.gameObject);
            if(detailTexture){detailTexture.Release();Destroy(detailTexture);}
            detailEye=null;detailTexture=null;detailKey=-1;
        }
        void SceneDetail(int key,float x,float y){
            if(!detailEye){
                detailEye=new GameObject("Settings detail camera").AddComponent<Camera>();
                detailEye.enabled=false;detailEye.nearClipPlane=.045f;
                detailEye.cullingMask=eye.cullingMask & ~(1<<5);
                detailEye.clearFlags=CameraClearFlags.SolidColor;detailEye.backgroundColor=Night;
                detailTexture=new RenderTexture(772,448,24,RenderTextureFormat.ARGB32);
                detailEye.targetTexture=detailTexture;
            }
            if(detailKey!=key || detailChoice!=Choice(key) || NowUI>=nextDetail){
                detailKey=key;detailChoice=Choice(key);nextDetail=NowUI+.12f;
                bool shirt=key==25 || key==27;
                var p=player.position;
                var camera=detailEye.transform;
                detailEye.fieldOfView=37;
                Vector3 target;
                if(shirt){
                    human.Dress(PlayerLook(key==27,true));
                    target=p+Vector3.up*1.27f;
                    camera.position=target+new Vector3(.62f,.09f,-1.55f);
                }else if(key==34){
                    target=new Vector3(-.15f,0,-2.02f);camera.position=target+new Vector3(.48f,.39f,-.75f);
                }else if(key==19 || key==23){
                    target=p+Vector3.up*.11f;camera.position=target+new Vector3(.69f,.62f,-1.32f);
                }else{
                    target=new Vector3(0,.9f,0);camera.position=new Vector3(2.2f,4.1f,-10.8f);
                }
                camera.LookAt(target);
                try{detailEye.Render();}
                finally{if(shirt)human.Dress(Look,touring?WorldTour.Association(nearId):0);}
            }
            Block<RawImage>(x,y,386,224,Color.white).texture=detailTexture;
        }
        bool OptionPreview(int key,float x,float y){
            if(key==2 || key==19 || key==23 || key==34 || key==25 || key==27){
                SceneDetail(key,x,y);return true;
            }
            if(key==35){
                Fill(x,y,386,217,Night);
                for(int i=0;i<4;i++){
                    float left=x+(i%2)*362,top=y+(i/2)*193;
                    Art(marks[6],left,top,24,24,Alpha(Frost,.45f));
                }
                if(fpsPosition>0)Type(x+(fpsPosition%2==0?259:18),y+(fpsPosition<=2?15:166),109,34,
                    fpsLabel?fpsLabel.text:"-- FPS",17,numberFont,Ice,TextAnchor.MiddleCenter);
                Art(marks[0],x+163,y+78,60,60,Alpha(Ivory,.48f));return true;
            }
            if(key>=36 && key<=44 || key==4){
                bool input=key>=41;
                float value=input?micLevel:Choice(key)*.1f;
                Art(marks[input?23:9],x,y+15,36,36,Ice);
                Type(x+55,y+10,316,44,input?"麦克风输入":labels08[key],22,menuFont,Ivory);
                for(int i=0;i<32;i++)Fill(x+12*i,y+85,9,30,i<32*value?(i>27?Coral:Ice):LiveCell);
                Type(x,y+140,386,38,input?(NowUI<micWarning?"请检查麦克风权限或设备":testMic?"正在测试，按 Enter 停止":MicRow(key)?"按 Enter 开始测试":"选择麦克风测试"):OptionValue(key),18,ui,Frost);
                return true;
            }
            if(key>=51){
                Type(x,y+8,380,40,"ORIGINAL SOUNDTRACK",17,latinFont,Ice);
                Type(x,y+56,380,46,Tracks[key-51],22,latinFont,Ivory);
                Keys(x,y+130,380,40,"← →  "+OptionValue(key),18,ui,Frost);
                return true;
            }
            if(tab==5){
                Art(marks[8],x,y+16,34,34,Ice);
                Type(x+46,y+8,320,50,"网络质量检测",22,menuFont,Ivory);
                Type(x,y+71,376,55,checkingRoute?"检测中…":routeResult,27,routeResult.EndsWith("ms")?numberFont:menuFont,Ice);
                Type(x,y+148,380,44,media[13]==1?"优先直连    /    中继备用":"仅使用中继",18,ui,Frost);
                return true;
            }
            if(tab==2 || key==13){
                float l=x+16,t=y+28,w=352,h=159;
                Fill(l,t,w,h,new Color32(22,74,73,255));
                foreach(float k in new[]{0f,.08f,.92f,1f})Fill(l,t+h*k,w,1,Ivory);
                foreach(float k in new[]{0f,.06f,.35f,.65f,.94f,1f})Fill(l+w*k,t,1,h,Ivory);
                Fill(l,t+h/2,w*.35f,1,Ivory);Fill(l+w*.65f,t+h/2,w*.35f,1,Ivory);
                Fill(l+w*.5f,t,2,h,Ivory);
                var m=Input.mousePosition;
                float u=Mathf.Clamp((m.x/unit-l)/w,.53f,.97f),v=Mathf.Clamp((canvasH-m.y/unit-t)/h,.06f,.94f);
                if(!new Rect(l,t,w,h).Contains(new Vector2(m.x/unit,canvasH-m.y/unit))){u=.79f;v=.27f;}
                if(key==13 || Choice(key)!=0){
                    float px=l+u*w,py=t+v*h;
                    if(key==9 || key==6){px=l+.19f*w;py=t+h*.65f;}
                    if(key==8)for(int i=0;i<14;i++)Fill(l+60+(px-l-60)*i/14,Mathf.Lerp(t+100,py,i/14f)-43*Mathf.Sin(i*Mathf.PI/14),3,3,Ice);
                    if(key==10)Type(l,t,w,h,"预计出界",19,menuFont,Coral,TextAnchor.MiddleCenter);
                    else if(key==11)Type(l,t,w,h,"杀球   /   甜区",19,menuFont,Ivory,TextAnchor.MiddleCenter);
                    else Art(marks[1],px-15,py-15,30,30,Wire);
                }
                return true;
            }
            return false;
        }
    }
}

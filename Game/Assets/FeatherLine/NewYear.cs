using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FeatherLine {
 public sealed partial class CourtView {
    bool NewYearEvent=>activity?.id=="new-year-2027" && activity.effect=="burst";
    bool yearPlayed;
    float yearStart,yearTime;
    const float YearDuration=9;
    YearLights newYear;
    bool YearInput(){
        if(!NewYearEvent||!ShowingLive||page!=Page.Home||newsOpen||updatePanel||sliding){
            EndYear();return false;
        }
        if(newYear==null){
            if(yearPlayed&&!Input.GetKeyDown(KeyCode.F4))return false;
            if(!menuRendered)return false;
            yearPlayed=true;yearStart=Time.unscaledTime;
            newYear=new YearLights(this);
        }
        yearTime=Time.unscaledTime-yearStart;
        if(yearTime>=YearDuration||Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space)||Input.GetMouseButtonDown(0)){
            EndYear();return true;
        }
        newYear.Frame(yearTime,quiet);
        return true;
    }
    void EndYear(bool restore=true){
        if(newYear==null)return;
        newYear.Close(restore);newYear=null;
        if(restore&&page==Page.Home)Lobby();
    }
    void YearCaption(){
        backdrop.gameObject.SetActive(false);
        float t=yearTime,c=canvasW/2,h=canvasH*.5f-22;
        float In(float start)=>quiet?1:Mathf.SmoothStep(0,1,(t-start)/.65f);
        float fadeOut=quiet?1:1-Mathf.SmoothStep(0,1,(t-8.15f)/.8f);
        Color gold=new Color32(255,207,124,255);
        Color cream=new Color32(255,246,218,255);
        void Line(string text,float y,int size,Font font,Color color,float enter){
            float a=In(enter)*fadeOut;
            y+=14*(1-In(enter));
            Type(c-480,y-size*.75f+3,960,size*1.5f,text,size,font,new Color(.018f,.01f,.04f,.68f*a),TextAnchor.MiddleCenter);
            Type(c-480,y-size*.75f,960,size*1.5f,text,size,font,Alpha(color,a),TextAnchor.MiddleCenter);
        }
        newYear.Shade(c,h,In(.65f)*fadeOut);
        Line("2027",h-85,166,displayFont,cream,1.05f);
        Line(activity.title,h+39,68,chineseTitle,gold,2.05f);
        float length=In(2.5f)*80;
        if(length>0)foreach(int side in new[]{-1,1})
            Fill(c+side*(179+length*.5f)-length*.5f,h+41,length,2,Alpha(gold,.75f*fadeOut));
        Line(activity.message,h+116,27,menuFont,cream,2.85f);
        Type(canvasW-228,canvasH-66,174,34,"Esc   跳过",17,ui,Alpha(Ivory,.72f*fadeOut),TextAnchor.MiddleRight);
        if(!quiet)Fill(0,0,canvasW,canvasH,new Color(.01f,.012f,.035f,.9f*(1-In(0)*fadeOut)));
        for(int i=itemCount;i<items.Count;i++)if(items[i].gameObject.activeSelf)items[i].gameObject.SetActive(false);
    }

    // World-space sparks and trails share a single dynamic mesh. The camera and the
    // arena materials are restored before the menu accepts normal input again.
    sealed class YearLights {
        readonly CourtView court;
        readonly GameObject root;
        readonly Material mat;
        readonly Texture2D glow;
        readonly Mesh mesh;
        readonly List<Vector3> pos=new List<Vector3>(48000);
        readonly List<Color> colors=new List<Color>(48000);
        readonly List<Vector2> uv=new List<Vector2>(48000);
        readonly List<int> tris=new List<int>(72000);
        readonly Vector4 floor,edge;
        readonly Color aisle,ambient;
        readonly Light[] lamps=new Light[2];
        readonly Vector3[] dirs=new Vector3[100];
        readonly float[] speed=new float[100];
        readonly Color amber=new Color(1,.56f,.14f),rose=new Color(1,.12f,.26f),blue=new Color(.12f,.7f,1);
        Vector3 right,up;
        public YearLights(CourtView view){
            court=view;
            floor=view.rubber.GetVector("_Tone");edge=view.perimeter.GetVector("_Tone");
            aisle=view.aisleLight.color;ambient=RenderSettings.ambientLight;
            root=new GameObject("New Year | arena");
            root.transform.SetParent(view.transform,false);
            mesh=new Mesh{name="Fireworks",indexFormat=IndexFormat.UInt32};mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            glow=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float r=((x-31.5f)*(x-31.5f)+(y-31.5f)*(y-31.5f))/992;
                glow.SetPixel(x,y,new Color(1,1,1,Mathf.Exp(-r*6)));
            }
            glow.Apply(false,true);
            mat=new Material(Shader.Find("UI/Default")){mainTexture=glow,renderQueue=3010};
            var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            for(int i=0;i<2;i++){
                var l=lamps[i]=new GameObject("Festival wash").AddComponent<Light>();
                l.transform.SetParent(root.transform,false);l.type=LightType.Point;l.range=10;
                l.transform.localPosition=new Vector3(i==0?-3.5f:3.5f,3.8f,4);
            }
            var rnd=new System.Random(2027);
            for(int j=0;j<dirs.Length;j++){
                float y=1-2*(j+.5f)/dirs.Length,r=Mathf.Sqrt(1-y*y),a=j*2.39996f;
                dirs[j]=new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
                speed[j]=.65f+.36f*(float)rnd.NextDouble();
            }
            view.player.gameObject.SetActive(false);
        }
        public void Shade(float cx,float cy,float opacity){
            court.Block<UnityEngine.UI.RawImage>(cx-610,cy-457,1220,914,new Color(.018f,.012f,.05f,.74f*opacity)).texture=glow;
        }
        void Sprite(Vector3 p,Vector3 x,Vector3 y,Color color,float alpha){
            if(alpha<.006f)return;
            int n=pos.Count;
            pos.Add(p-x-y);pos.Add(p-x+y);pos.Add(p+x+y);pos.Add(p+x-y);
            uv.Add(Vector2.zero);uv.Add(Vector2.up);uv.Add(Vector2.one);uv.Add(Vector2.right);
            color.a=Mathf.Clamp01(alpha);
            for(int i=0;i<4;i++)colors.Add(color);
            tris.Add(n);tris.Add(n+1);tris.Add(n+2);tris.Add(n);tris.Add(n+2);tris.Add(n+3);
        }
        void Dot(Vector3 p,float size,Color col,float a)=>Sprite(p,right*size,up*size,col,a);
        void Streak(Vector3 p,Vector3 q,float width,Color col,float a){
            Vector3 d=p-q;
            var normal=Vector3.Cross(d,Vector3.forward).normalized;
            Sprite((p+q)*.5f,normal*width,d*1.23f,col,a);
        }
        float flare;
        void Shell(float age,float x,float y,float z,float radius,Color hue,int seed){
            if(age<-.92f||age>2.3f)return;
            var center=new Vector3(x,y,z);
            if(age<0){
                float f=-age/.92f;
                var rocket=center+Vector3.down*(y-.35f)*(.45f*f+.55f*f*f);
                Dot(rocket,.12f,Color.white,1);Dot(rocket,.46f,hue,.48f);
                for(int j=0;j<26;j++){
                    float k=j/26f;
                    Dot(rocket+Vector3.down*k*1.4f+dirs[j]*.08f*k,.043f,hue,1-k);
                }
                return;
            }
            float flash=Mathf.Exp(-age*6);
            flare=Mathf.Max(flare,flash);
            Dot(center,radius*1.5f,hue,flash*.47f);Dot(center,.6f,Color.white,flash);
            Vector3 Point(float s,Vector3 v)=>center+v*(1-Mathf.Exp(-2.05f*s))+Vector3.down*(.51f*s*s);
            for(int j=0;j<dirs.Length;j++){
                float life=1.25f+speed[j]*.91f;
                float a=Mathf.Clamp01((life-age)*1.55f);
                if(a<=0)continue;
                Vector3 v=dirs[(j+seed)%dirs.Length]*radius*speed[j];
                var p=Point(age,v);
                var tint=j%6==0?new Color(1,.88f,.55f):hue;
                float twinkle=.74f+.26f*Mathf.Sin(j*57+age*19);
                Dot(p,.147f,tint,.31f*a);Dot(p,.052f,Color.Lerp(tint,Color.white,.72f),twinkle*a);
                for(int k=0;k<4;k++){
                    float s=age-k*.055f;
                    if(s<=0)break;
                    Streak(Point(s,v),Point(Mathf.Max(0,s-.055f),v),.027f,tint,(1-.22f*k)*a*.93f);
                }
            }
        }
        public void Frame(float time,bool still){
            float t=still?4.34f:time;
            var cam=court.eye;
            cam.transform.position=new Vector3(.48f*Mathf.Sin(t*.42f),2.25f+.45f*Mathf.Cos(t*.37f),-9.65f+.19f*t);
            cam.transform.LookAt(new Vector3(0,2.72f,4));
            cam.fieldOfView=43;
            right=cam.transform.right;up=cam.transform.up;
            pos.Clear();colors.Clear();uv.Clear();tris.Clear();flare=0;
            Shell(t-1.04f,-3.84f,4.76f,3.4f,2.24f,amber,1);
            Shell(t-1.48f,4.1f,4.35f,4.6f,2.08f,rose,18);
            Shell(t-2.26f,2.9f,5.84f,6.8f,1.6f,amber,23);
            Shell(t-2.72f,-4.55f,3.43f,4.3f,1.7f,blue,32);
            Shell(t-3.52f,4.1f,4.82f,3.9f,2.28f,amber,39);
            Shell(t-3.75f,-3.85f,5.16f,3.5f,2.15f,amber,56);
            Shell(t-4.66f,-4.32f,3.35f,4.2f,1.54f,rose,61);
            Shell(t-5.12f,4.21f,3.45f,4.6f,1.78f,blue,77);
            Shell(t-5.82f,-3.72f,5.36f,4.65f,2.51f,amber,82);
            Shell(t-6.23f,4.3f,5.1f,4.7f,2.35f,rose,53);
            Shell(t-6.88f,3.5f,4.7f,2.63f,1.97f,amber,13);
            Shell(t-6.94f,-3.5f,4.7f,2.63f,1.97f,amber,29);
            for(int i=0;i<2;i++){
                int side=i==0?-1:1;
                Color hue=Color.Lerp(i==0?rose:blue,amber,.32f+.28f*Mathf.Sin(t*1.85f+side)+flare*.31f);
                lamps[i].color=hue;lamps[i].intensity=12+flare*15;
                var p=new Vector3(side*3.9f,6.5f,9.2f);
                Dot(p,3.1f,hue,.34f+flare*.25f);
                for(int j=0;j<4;j++){
                    var end=new Vector3(side*(1.7f+1.6f*Mathf.Sin(t*.7f+j*.32f)),.25f,1+j*.35f);
                    Streak(p,end,.19f+j*.045f,hue,.072f);
                }
                for(int j=0;j<48;j++){
                    float u=Mathf.Repeat(j*.618f+t*.25f,1);
                    var spark=new Vector3(side*(3.8f+dirs[j].x*.46f),.25f+u*2.4f,1.6f+dirs[j].z);
                    Streak(spark,spark+Vector3.up*.08f,.017f,amber,1-u);
                }
            }
            mesh.Clear();mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(tris,0);
            court.aisleLight.color=amber*(1.5f+.7f*flare);
            RenderSettings.ambientLight=Color.Lerp(new Color(.19f,.16f,.32f),new Color(.58f,.34f,.19f),flare*.6f);
            court.rubber.SetVector("_Tone",new Vector4(.014f+.038f*flare,.033f+.024f*flare,.109f));
            court.perimeter.SetVector("_Tone",new Vector4(.057f,.011f,.082f));
        }
        public void Close(bool restore){
            if(restore){
                court.aisleLight.color=aisle;court.rubber.SetVector("_Tone",floor);
                court.perimeter.SetVector("_Tone",edge);RenderSettings.ambientLight=ambient;
            }
            if(root)root.SetActive(false);
            Destroy(root);Destroy(mesh);Destroy(mat);Destroy(glow);
        }
    }
 }
}
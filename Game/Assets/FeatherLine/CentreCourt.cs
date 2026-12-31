using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace FeatherLine {
 public sealed partial class CourtView {
    // All four rows share the same inner rectangle. Leave half a seam at each end.
    const float StandRun=.70f,StandRise=.36f;
    const float SideX=5.05f,FarZ=9.45f,RearZ=-10.51f,Seam=.026f;
    const float EndPitch=2*SideX/5,SidePitch=(FarZ-RearZ)/9,SideCentre=(FarZ+RearZ)/2;
    const float ScreenY=.47f,ScreenH=.90f;
    // Physical order, including the corners. Reserve Final for the central end panels.
    static readonly string[] farAds={"Strata","Vector","Final","Club","Cove"};
    static readonly string[] rearAds={"Tempo","Kivo","Final","Orbis","Aster"};
    static readonly string[] sideAds={"Rail","Nami","Club","Sora","Rail","Strata","Vector","Nami","Rail"};
    static readonly string[] fascia={"RailWide","CoveWide","NamiWide","SoraWide","FinalWide","StrataWide","CoveWide","NamiWide","RailWide"};
    void Board(Transform parent,float x,float y,float z,float w,float h,float yaw,string id,bool serviceDisplay=false){
        var m=new Material(Resources.Load<Shader>("Signage"));
        var print=Resources.Load<Texture2D>(id);
        print.filterMode=FilterMode.Trilinear;print.anisoLevel=8;
        print.wrapMode=TextureWrapMode.Clamp;
        m.mainTexture=print;
        var q=Part(parent,"LED "+id,m,x,y,z,w,h,1,PrimitiveType.Quad);
        q.localRotation=Quaternion.Euler(0,yaw,0);
        var screen=q.GetComponent<Renderer>();
        screen.shadowCastingMode=ShadowCastingMode.Off;
        if(serviceDisplay)serviceScreens.Add(screen);
        if(parent!=transform && Mathf.Abs(x)<3)venueScreens.Add((screen,m,-1));
        else if(id=="Rail" || id=="RailWide")venueScreens.Add((screen,m,y>5?2:1));
    }
    Material rubber,perimeter;
    readonly Vector4[] soles=new Vector4[8], torso=new Vector4[8];
    void FootShadows(){
        if(!rubber)return;
        bool four=Pairs && !lab && partnerFigure!=null && partnerFigure.root.gameObject.activeSelf;
        Shader.SetGlobalFloat("_FeatherFootCount",four?8:4);
        if(four){
            partnerFigure.Feet(soles,4);rivalFigure.Feet(soles,6);
            partnerFigure.BodyShadow(torso,4);rivalFigure.BodyShadow(torso,6);
        }
        human.Feet(soles,0);opponent.Feet(soles,2);
        Shader.SetGlobalVectorArray("_FeatherFeet",soles);
        human.BodyShadow(torso,0);opponent.BodyShadow(torso,2);
        Shader.SetGlobalVectorArray("_FeatherBody",torso);
    }
    void DressCourt(Light key){
        rubber=new Material(Resources.Load<Shader>("Taraflex"));
        rubber.SetTexture("_Grain",Resources.Load<Texture2D>("Rubber"));
        transform.Find("Mat").GetComponent<Renderer>().sharedMaterial=rubber;
        var navy=apron=Surface(0x102C63,.24f);
        perimeter=new Material(rubber);perimeter.SetFloat("_Perimeter",1);
        perimeter.SetVector("_Tone",navy.color.linear);
        var steel=Surface(0x47516A,.48f);
        var led=Ink(0xffffff);led.color=new Color(3,3.6f,4);
        foreach(Transform t in transform){
            switch(t.name){
                case "Surround":t.GetComponent<Renderer>().sharedMaterial=perimeter;break;
                case "Stripe":case "Ribbon":case "Panel":case "Light rail":case "Vertical slat":case "Flood": t.gameObject.SetActive(false);break;
                case "Baseline":case "Sideline":case "Service":
                    t.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;break;
            }
        }
        foreach(int d in new[]{-1,1}){
            for(int j=-4;j<=4;j++)
                Board(transform,SideX*d,ScreenY,SideCentre+j*SidePitch,SidePitch-Seam,ScreenH,90*d,sideAds[j+4]);
            for(int j=0;j<5;j++){
                float x=d*(3.5f+j*.45f);
                Box("Light housing",steel,x,6.76f,9.57f,.438f,.49f,.34f);
                for(int k=0;k<3;k++)
                    Box("LED bank",led,x,6.6f+k*.15f,9.388f,.38f,.093f,.025f);
            }
            var guide=Ink(0x6A9DCB);
            for(int i=0;i<16;i++){
                float top=1.32f+i*StandRise*.5f,z=9.54f+i*StandRun*.5f;
                Box("Step",navy,d*4.95f,top-.10f,z+StandRun*.25f,.58f,.21f,StandRun*.5f);
                Box("Guide light",guide,d*4.95f,top-.026f,z-.011f,.37f,.022f,.02f);
            }
            var l=Joint(transform,"Cross light").gameObject.AddComponent<Light>();
            l.type=LightType.Spot;l.range=16;l.spotAngle=80;l.innerSpotAngle=44;
            l.transform.position=new Vector3(4*d,6,3*d);
            l.transform.LookAt(new Vector3(0,1,2*d));
            l.color=d>0?new Color(.82f,.91f,1):new Color(1,.91f,.79f);
            l.intensity=34;
        }
        for(int j=-4;j<=4;j++)
            Board(transform,j*2.30f,6.17f,10.15f,2.28f,.46f,0,fascia[j+4]);
        // Umpire ladder and padded chair outside the doubles sideline.
        for(int i=0;i<2;i++){
            float z=.25f-i*.5f;
            Box("Rail",steel,-3.78f,1,z,.046f,2,.046f);
            Box("Brace",steel,-4.11f,.82f,z,.045f,1.75f,.045f).transform.localRotation=Quaternion.Euler(0,0,-19);
        }
        for(int j=0;j<6;j++)Box("Rung",steel,-4.36f+j*.086f,.18f+j*.25f,0,.1f,.033f,.5f);
        Box("Seat",navy,-3.87f,1.66f,0,.57f,.115f,.61f);
        Box("Seat back",navy,-4.14f,1.94f,0,.09f,.61f,.61f);
        SeatOfficial(steel);
        Board(transform,-3.89f,.94f,-.29f,.64f,.38f,0,"Club");
        key.intensity=1.42f;key.shadowStrength=.80f;
        key.color=new Color(1,.963f,.92f);
        RenderSettings.ambientLight=new Color(.39f,.46f,.57f);
        eye.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        var volume=Joint(transform,"Arena grade").gameObject.AddComponent<Volume>();
        volume.isGlobal=true;
        var glow=volume.profile.Add<Bloom>();
        glow.threshold.Override(1.17f);glow.intensity.Override(.093f);glow.scatter.Override(.49f);
        var lens=volume.profile.Add<Vignette>();
        lens.intensity.Override(.22f);lens.smoothness.Override(.48f);
        var tone=volume.profile.Add<Tonemapping>();
        tone.mode.Override(TonemappingMode.Neutral);
        var grade=volume.profile.Add<ColorAdjustments>();
        grade.contrast.Override(10f);grade.saturation.Override(6f);
        ArenaLighting();CreateTourSigns();
    }
 }
}

using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    void SeatOfficial(Material steel){
        var seat=Joint(transform,"Chair umpire");
        seat.localPosition=new Vector3(-3.85f,1.795f,0);
        seat.localRotation=Quaternion.Euler(0,90,0);
        var shirt=Surface(0x1c3248);var trousers=Surface(0x171e2b);
        var shoe=Surface(0x090f19);var trim=Surface(0xbad6dd);
        var skin=Surface(0xbb876a);var blue=Ink(0x4bbbbf);
        var body=Joint(seat,"Polo");
        body.localRotation=Quaternion.Euler(7,0,0);
        body.gameObject.AddComponent<MeshFilter>().sharedMesh=Sections("Shirt",new[]{
            new Vector3(-.062f,.156f,.113f),new Vector3(.02f,.182f,.133f),
            new Vector3(.1f,.165f,.121f),new Vector3(.31f,.199f,.134f),
            new Vector3(.409f,.218f,.113f),new Vector3(.465f,.174f,.083f),
            new Vector3(.49f,.074f,.073f)},48);
        body.gameObject.AddComponent<MeshRenderer>().sharedMaterial=shirt;
        var head=Joint(body,"Official portrait");
        head.localPosition=new Vector3(0,.623f,.025f);
        head.localRotation=Quaternion.Euler(4,8,0);
        var rig=new HeadRig(head,body,Portrait("Complexion",0));
        rig.Shape("LIN",false,8);rig.Fit();
        void Link(Transform root,string name,Material m,Vector3 a,Vector3 b,float w,float depth){
            var p=Part(root,name,m,0,0,0,w,(b-a).magnitude+w*.61f,depth);
            p.localPosition=(a+b)/2;p.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        }
        Part(body,"Collar",shirt,0,.48f,0,.207f,.075f,.187f);
        Part(body,"Badge",trim,-.09f,.337f,.121f,.053f,.041f,.01f,PrimitiveType.Cube);
        Part(body,"Insignia",blue,-.09f,.34f,.128f,.042f,.012f,.004f,PrimitiveType.Cube);
        for(int i=0;i<3;i++)Part(body,"Button",trim,0,.391f-.025f*i,.122f+i*.005f,.01f,.01f,.01f);
        var pad=Joint(seat,"Score console");pad.localPosition=new Vector3(0,.145f,.39f);
        pad.localRotation=Quaternion.Euler(26,0,0);
        Part(pad,"Frame",steel,0,0,0,.305f,.019f,.217f,PrimitiveType.Cube);
        Part(pad,"Display",shoe,0,.011f,0,.288f,.005f,.2f,PrimitiveType.Cube);
        for(int i=0;i<4;i++)Part(pad,"Readout",i==0?blue:shirt,0,.015f,.061f-i*.039f,.25f,.002f,.022f,PrimitiveType.Cube);
        foreach(int d in new[]{-1,1}){
            Link(body,"Lapels",shirt,new Vector3(d*.08f,.472f,.067f),new Vector3(d*.035f,.399f,.121f),.058f,.028f);
            var elbow=new Vector3(d*.242f,.115f,.15f);
            Link(seat,"Sleeve",shirt,new Vector3(d*.184f,.395f,.047f),new Vector3(d*.228f,.231f,.11f),.145f,.155f);
            Part(seat,"Sleeve piping",trim,d*.228f,.233f,.11f,.12f,.019f,.13f);
            Link(seat,"Arm",skin,new Vector3(d*.227f,.237f,.11f),elbow,.097f,.1f);
            Link(seat,"Forearm",skin,elbow,new Vector3(d*.16f,.126f,.332f),.081f,.086f);
            Part(seat,"Palm",skin,d*.151f,.126f,.357f,.078f,.056f,.106f);
            for(int j=0;j<4;j++)Part(seat,"Finger",skin,d*(.151f-j*.004f),.097f+j*.009f,.375f+.016f*j,.065f,.019f,.02f);
            Part(seat,"Thumb",skin,d*.132f,.161f,.359f,.038f,.033f,.072f);
            var knee=new Vector3(d*.129f,-.018f,.413f);
            Link(seat,"Thigh",trousers,new Vector3(d*.109f,0,-.034f),knee,.18f,.179f);
            Link(seat,"Trouser",trousers,knee,new Vector3(d*.129f,-.407f,.353f),.141f,.14f);
            Part(seat,"Shoe",shoe,d*.129f,-.455f,.418f,.128f,.109f,.265f);
            Part(seat,"Sole",trousers,d*.129f,-.495f,.418f,.131f,.044f,.272f);
        }
        Part(seat,"Footrest",steel,0,-.522f,.419f,.488f,.025f,.175f,PrimitiveType.Cube);
        Part(head,"Headset",shoe,.092f,0,0,.033f,.064f,.051f);
        Link(head,"Boom",shoe,new Vector3(.095f,0,0),new Vector3(.041f,-.049f,.13f),.005f,.005f);
        Part(head,"Microphone",shoe,.041f,-.049f,.13f,.026f,.019f,.018f);
    }
 }
}

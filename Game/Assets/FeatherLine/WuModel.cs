using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace FeatherLine {
 public sealed partial class CourtView {
    static Mesh Anatomy(string name,bool mirrored=false){
        var file=Resources.Load<TextAsset>("Wu/"+name);
        using var reader=new BinaryReader(new MemoryStream(file.bytes));
        int count=reader.ReadInt32(),length=reader.ReadInt32();
        var xyz=new Vector3[count];var uv=new Vector2[count];
        for(int i=0;i<count;i++){
            xyz[i]=new Vector3(reader.ReadSingle()*(mirrored?-1:1),reader.ReadSingle(),reader.ReadSingle());
            uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
        }
        var tris=new int[length];
        for(int i=0;i<length;i++)tris[i]=reader.ReadInt32();
        if(mirrored)System.Array.Reverse(tris);
        var mesh=new Mesh{name=name,vertices=xyz,uv=uv,triangles=tris};
        mesh.RecalculateNormals();
        return mesh;
    }
    static Material Portrait(string texture,int mode){
        var m=new Material(Resources.Load<Shader>("Portrait"));
        m.SetTexture("_BaseMap",Resources.Load<Texture2D>("Wu/"+texture));
        m.SetFloat("_Kind",mode);
        if(mode>=2) m.SetInt("_Cull",0);
        return m;
    }
    sealed class HeadRig {
        readonly VertexHistory history=new VertexHistory();
        readonly Mesh mesh;
        readonly Transform head,body;
        readonly Vector3[] rest,posed;
        readonly int[] neck,lids;
        readonly Transform eyes;
        readonly Mesh[] layers=new Mesh[4];
        readonly Vector3[][] original=new Vector3[4][];
        readonly Material complexion;
        int count;
        string identity;
        bool female;
        public HeadRig(Transform head,Transform body,Material skin){
        this.head=head;this.body=body;
        complexion=skin;
        void Layer(string name,Material m,bool cast){
            var layer=Joint(head,name).gameObject;
            var surface=Anatomy(name);
            layers[count]=surface;original[count++]=surface.vertices;
            layer.AddComponent<MeshFilter>().sharedMesh=surface;
            var r=layer.AddComponent<MeshRenderer>();r.sharedMaterial=m;
            if(!cast)r.shadowCastingMode=ShadowCastingMode.Off;
        }
        Layer("Face",skin,true);
        mesh=head.Find("Face").GetComponent<MeshFilter>().sharedMesh;
        mesh.MarkDynamic();rest=mesh.vertices;posed=mesh.vertices;
        var indices=new System.Collections.Generic.List<int>();
        for(int i=0;i<rest.Length;i++)if(rest[i].y<-.052f && rest[i].z<.067f)indices.Add(i);
        neck=indices.ToArray();indices.Clear();
        for(int i=0;i<rest.Length;i++){
            var p=rest[i];
            if(Mathf.Abs(Mathf.Abs(p.x)-.033f)<.021f && p.z>.088f && p.y>-.005f && p.y<.018f)indices.Add(i);
        }
        lids=indices.ToArray();
        Layer("Eyes",Portrait("Iris",1),false);
        eyes=head.Find("Eyes");
        Layer("Brows",Portrait("Brow",2),false);
        Layer("Hair",Portrait("Crop",3),false);
        }
        // Start from the source geometry on every change. Warp all layers in
        // the same coordinate system to keep eyes, brows and lids registered.
        public void Shape(string tag,bool women,int slot){
            if(identity==tag && female==women)return;
            identity=tag;female=women;
            int seed=71+slot*997+(women?3709:0);
            foreach(char c in tag)seed=unchecked(seed*31+c);
            var rng=new System.Random(seed);
            float V()=>2*(float)rng.NextDouble()-1;
            float jaw=.072f*V()+(women?-.043f:.016f);
            float width=1+.051f*V(),chin=.006f*V()+(women?.003f:0);
            float cheek=.043f*V(),bridge=.005f*V()-(women?.0015f:0);
            float spacing=.004f*V(),brow=.005f*V()+(women?.002f:0);
            float lip=.12f*V()+(women?.035f:0),hair=.008f+.009f*V(),sweep=.009f*V();
            float eyesOpen=.13f*V()+(women?.18f:0),cant=.0025f*V();
            float browAngle=.003f*V();
            float tone=.86f+.16f*V();
            complexion.SetColor("_Tint",new Color(tone+.055f,tone,tone-.036f));
            for(int j=0;j<count;j++){
                var source=original[j];
                var shape=j==0?rest:layers[j].vertices;
                for(int i=0;i<shape.Length;i++){
                    var p=source[i];
                    float x=Mathf.Abs(p.x),y=p.y;
                    float front=Ease((p.z-.041f)/.048f);
                    float lower=Ease((-y-.014f)/.052f)*Ease((y+.15f)/.052f);
                    float temple=Ease((y+.135f)/.074f);
                    float cheekbone=Ease(1-Mathf.Abs(y+.024f)/.04f)*Ease(x/.047f);
                    float nose=Ease(1-x/.025f)*Ease(1-Mathf.Abs(y+.014f)/.046f);
                    float mouth=Ease(1-Mathf.Abs(y+.053f)/.026f)*Ease(1-x/.052f);
                    float eye=Ease(1-Mathf.Abs(y-.009f)/.035f)*Ease(x/.022f);
                    p.x*=1+(width-1)*temple+jaw*lower+cheek*cheekbone+lip*mouth*front;
                    p.x+=front*eye*spacing*Mathf.Sign(p.x);
                    p.y+=front*(chin*lower+brow*Ease(1-Mathf.Abs(y-.036f)/.024f));
                    float outer=Mathf.Clamp((x-.033f)/.022f,-1,1);
                    p.y+=front*(eye*((y-.009f)*eyesOpen+outer*cant)+
                        browAngle*outer*Ease(1-Mathf.Abs(y-.036f)/.019f));
                    p.z+=front*(bridge*nose+.031f*cheek*cheekbone+.024f*jaw*lower);
                    if(j==3 && y>.065f){
                        float top=Ease((y-.065f)/.078f);
                        p.y+=top*hair;p.x+=top*sweep;
                    }
                    shape[i]=p;
                }
                if(j==0)System.Array.Copy(rest,posed,rest.Length);
                layers[j].vertices=shape;layers[j].RecalculateNormals();layers[j].RecalculateBounds();
            }
        }
        public void Fit(float blink=0){
            var local=head.worldToLocalMatrix*body.localToWorldMatrix;
            foreach(int k in neck){
                Vector3 p=rest[k];
                float weight=Ease((-p.y-.052f)/.105f)*Ease((.067f-p.z)/.035f);
                Vector3 anchor=local.MultiplyPoint3x4(new Vector3(p.x,.623f+p.y,.025f+p.z));
                posed[k]=Vector3.LerpUnclamped(p,anchor,weight);
            }
            eyes.localPosition=Vector3.back*(.0023f*blink);
            foreach(int k in lids){
                var p=rest[k];
                float dx=(Mathf.Abs(p.x)-.033f)/.018f;
                float range=Ease(1.38f-dx*dx);
                float close=Ease(1-Mathf.Abs(p.y-.009f)/.008f);
                float lower=Ease(1-Mathf.Abs(p.y-.003f)/.005f);
                p.y+=blink*range*(.0016f*lower-.0065f*close);
                p.z+=blink*range*close*.0014f;
                posed[k]=p;
            }
            history.Upload(mesh,posed);
        }
    }

    sealed class Muscle {
        readonly VertexHistory history=new VertexHistory();
        readonly Mesh mesh;
        readonly bool arm;
        readonly Vector3[] rest,shape,profile;
        public Muscle(Transform parent,Material skin,bool upper,bool mirror){
            arm=upper;
            mesh=Anatomy(arm?"Arm":"Leg",mirror);
            mesh.MarkDynamic();rest=mesh.vertices;shape=new Vector3[rest.Length];profile=new Vector3[rest.Length];
            for(int k=0;k<rest.Length;k++){
                float t=rest[k].y;
                float taper=.76f+.24f*Ease((t+.72f)/.27f);
                if(!arm)taper*=1-.23f*Ease((t-.43f)/.17f);
                else taper*=1-.14f*(1-Ease((t+.45f)/.14f));
                profile[k]=new Vector3(Ease((t+.22f)/.44f),Bell((t-.28f)/.22f),taper);
            }
            var node=Joint(parent,mesh.name).gameObject;
            node.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=node.AddComponent<MeshRenderer>();r.sharedMaterial=skin;
            r.localBounds=new Bounds(Vector3.up*1.15f,new Vector3(3.6f,3.4f,3.6f));
        }
        static float Bell(float x){return Mathf.Exp(-x*x);}
        public void Fit(Vector3 a,Vector3 joint,Vector3 b,Vector3 pole,float drive,bool women){
            Vector3 first=(joint-a).normalized,second=(b-joint).normalized;
            float flex=Mathf.Clamp01((1-Vector3.Dot(first,second))*.66f);
            // The IK pole fixes the anatomical bend plane even at full extension.
            var side=Vector3.Cross((b-a).normalized,-pole).normalized;
            if(side.sqrMagnitude<.01f)side=Vector3.right;
            var frontA=Vector3.Cross(side,first);
            var frontB=Vector3.Cross(side,second);
            for(int k=0;k<rest.Length;k++){
                var p=rest[k];float t=p.y;
                var bend=Vector3.Lerp(frontA,frontB,profile[k].x).normalized;
                float belly=Bell((t+.39f-.04f*flex)/.26f);
                float load=arm?flex:.48f*flex+.52f*drive;
                float extensor=profile[k].y*drive;
                float bulge=belly*load+.48f*extensor;
                float length=t+.016f*flex*belly;
                var axis=joint+length*(t<0?joint-a:b-joint);
                float sideScale=1+.062f*bulge;
                float depth=p.z*(1+.11f*bulge)+(arm?1:-1)*.0042f*belly*load;
                // Ease the hidden ends underneath the sleeve, shorts and socks.
                float taper=profile[k].z*(women?(arm?.84f:.91f):1);
                Vector3 offset=(side*(p.x*sideScale)+bend*depth)*taper;
                if(arm && t<-.29f)offset=Vector3.ClampMagnitude(offset,.057f+.018f*Ease((t+.41f)/.12f));
                shape[k]=axis+offset;
            }
            history.Upload(mesh,shape);mesh.RecalculateNormals();
        }
    }
 }
}

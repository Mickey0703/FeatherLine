Shader "FeatherLine/Signage" {
 Properties {
    [MainTexture] _BaseMap("Artwork",2D)="white"{}
    _Digits("Serve numerals",2D)="black"{}
    _TimerBlend("Crossfade",Float)=0
    _Seconds("Seconds",Float)=0
    _Lift("Net clearance",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _BaseMap_ST;
 float _TimerBlend,_Seconds,_Lift;
 sampler2D _Digits;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
    V o;o.pos=TransformObjectToHClip(p);o.uv=uv*_BaseMap_ST.xy+_BaseMap_ST.zw;return o;
 }
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 half4 frag(V i):SV_Target{
    float2 dx=ddx(i.uv),dy=ddy(i.uv);
    // Filter over the elongated pixel footprint on receding sideboards.
    float2 major=dot(dx,dx)>dot(dy,dy)?dx:dy;
    half3 col=0;
    [unroll]for(int k=0;k<3;k++)
       col+=SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,i.uv+major*((k-1)*.39),dx*1.23,dy*1.23).rgb;
    col*=.292;
    if(_TimerBlend>0){
       float2 uv=(i.uv-_BaseMap_ST.zw)/_BaseMap_ST.xy;
       // Work entirely in the original LED quad. Keep all strokes inside the bezel.
       float2 p=uv-float2(.5,.55+_Lift*.56);
       float2 aa=max(fwidth(uv),.001);
       float2 tile=float2(fmod(_Seconds,4),7-floor(_Seconds/4));
       float2 local=clamp(p*float2(1.02,1.01)+.5,.035,.965);
       float glyph=tex2D(_Digits,(tile+local)/float2(4,8)).r;
       float3 accent=_Seconds<=5?float3(1,.245,.055):float3(.068,.79,.93);
       float3 display=lerp(float3(.004,.012,.036),float3(.013,.065,.135),uv.y);
       float bevel=abs(uv.x-.5-.14*(uv.y-.5));
       display+=accent*(.035*smoothstep(.20,.46,bevel)+.055*smoothstep(.36,.36+aa.x,bevel));
       // Paired slashes echo the wordmark, leaving the centre clear for the digits.
       float slash=min(abs(bevel-.302),abs(bevel-.337));
       float motif=(1-smoothstep(.006,.006+aa.x,slash))*(1-smoothstep(.105,.105+aa.y,abs(p.y)));
       display=lerp(display,accent,motif*.72);
       float rail=(1-smoothstep(.015,.015+aa.y,abs(uv.y-.115)))*
                  (1-smoothstep(.415,.415+aa.x,abs(uv.x-.5)));
       float remain=1-smoothstep(0,aa.x,uv.x-.085-.83*saturate(_Seconds/25));
       display=lerp(display,lerp(float3(.074,.139,.205),accent,remain),rail);
       float2 mask=smoothstep(.018,.018+aa,min(uv,1-uv));
       display=lerp(display,float3(.95,.98,1),glyph);
       col=lerp(col,display,saturate(_TimerBlend)*mask.x*mask.y);
    }
    float2 inset=min(i.uv,1-i.uv)/max(fwidth(i.uv),.00001);
    return half4(col*saturate(min(inset.x,inset.y)),1);
 }
 ENDHLSL
 }
 }
}

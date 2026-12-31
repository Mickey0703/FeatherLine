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
       float2 aa=max(fwidth(uv),.001);
       float2 tile=float2(fmod(_Seconds,4),7-floor(_Seconds/4));
       float2 local=clamp(uv-float2(0,_Lift*.38),.04,.96);
       float glyph=tex2D(_Digits,(tile+local)/float2(4,8)).r;
       float3 accent=_Seconds<=5?float3(1,.36,.075):float3(.13,.76,.9);
       float3 display=lerp(float3(.005,.014,.034),float3(.018,.057,.105),uv.y);
       // Satin inset behind the numerals. Both blocks stay fixed for single digits.
       float split=uv.x-.54-.046*(uv.y-.5);
       display+=accent*(.068*smoothstep(-aa.x,aa.x,split)+.034*saturate(uv.x+uv.y-.84));
       float rule=(1-smoothstep(.002,.002+aa.x,abs(split)))*
                  (1-smoothstep(.216,.216+aa.y,abs(local.y-.53)));
       display=lerp(display,accent,rule*.72);
       float timeBar=(1-smoothstep(.016,.016+aa.y,abs(uv.y-.102)))*
                  (1-smoothstep(.424,.424+aa.x,abs(uv.x-.5)));
       float progress=saturate(_Seconds/25);
       float remain=1-smoothstep(-aa.x,aa.x,uv.x-.076-.848*progress);
       display=lerp(display,lerp(float3(.07,.135,.19),accent,remain),timeBar);
       display=lerp(display,uv.x<.54?accent:float3(.95,.98,1),glyph);
       col=lerp(col,display,saturate(_TimerBlend));
    }
    float2 inset=min(i.uv,1-i.uv)/max(fwidth(i.uv),.00001);
    return half4(col*saturate(min(inset.x,inset.y)),1);
 }
 ENDHLSL
 }
 }
}

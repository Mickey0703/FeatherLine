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
       float2 p=uv-.5;
       p.y-=_Lift;
       float2 tile=float2(fmod(_Seconds,4),7-floor(_Seconds/4));
       float2 atlas=(tile+saturate(p*1.13+.5))/float2(4,8);
       float glyph=tex2D(_Digits,atlas).r;
       float2 circle=p*float2(2.2,1);
       float angle=frac(atan2(circle.x,circle.y)/6.2831853+1);
       float ring=saturate(.5+(.018-abs(length(circle)-.335))/max(.002,fwidth(circle.x)));
       float3 blue=lerp(float3(.002,.028,.143),float3(.003,.102,.30),uv.y);
       float3 accent=_Seconds<=5?float3(1,.21,.045):float3(.04,.78,1);
       float3 display=lerp(blue,angle<_Seconds*.04?accent:(_Seconds<=5?float3(.42,.072,.025):float3(.025,.19,.39)),ring);
       col=lerp(col,lerp(display,float3(1,1,1),glyph),_TimerBlend);
    }
    float2 inset=min(i.uv,1-i.uv)/max(fwidth(i.uv),.00001);
    return half4(col*saturate(min(inset.x,inset.y)),1);
 }
 ENDHLSL
 }
 }
}

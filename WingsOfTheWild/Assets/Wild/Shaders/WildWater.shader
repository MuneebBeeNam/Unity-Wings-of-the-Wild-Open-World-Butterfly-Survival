Shader "Wild/Water"
{
    Properties { _Shallow("Shallow",Color)=(.27,.78,.76,1) _Deep("Deep",Color)=(.03,.22,.42,1) _Foam("Foam",Color)=(.9,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Shallow,_Deep,_Foam; CBUFFER_END
            float4 _SkyTop,_SkyHorizon,_WildPlayer;
            struct V { float4 cs:SV_POSITION; float3 ws:TEXCOORD0; half fog:TEXCOORD1; };
            V vert(float4 p:POSITION) { V o; o.ws=TransformObjectToWorld(p.xyz); o.cs=TransformWorldToHClip(o.ws); o.fog=ComputeFogFactor(o.cs.z); return o; }
            float h(float2 p) { p=frac(p*float2(123.34,456.21)); p+=dot(p,p+45.32); return frac(p.x*p.y); }
            float n(float2 p) { float2 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(h(i),h(i+float2(1,0)),f.x),lerp(h(i+float2(0,1)),h(i+1),f.x),f.y); }
            float hgt(float2 p) { float t=_Time.y; return n(p*.35+t*float2(.25,.18))*.6+n(p*.9-t*float2(.35,.22))*.28+n(p*2.3+t*float2(.5,-.6))*.12; }
            half4 frag(V i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.cs); float dist=length(i.ws-_WorldSpaceCameraPos);
                float scene=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams); float surf=LinearEyeDepth(i.cs.z,_ZBufferParams);
                float3 Vd=GetWorldSpaceNormalizeViewDir(i.ws); float depth=max(0,scene-surf)*max(.15,abs(Vd.y))*1.3;
                float2 p=i.ws.xz; float e=.25; float a=hgt(p),b=hgt(p+float2(e,0)),c=hgt(p+float2(0,e)); float k=.55*saturate(60/dist);
                float3 N=normalize(float3((a-b)*k/e,1,(a-c)*k/e));
                Light L=GetMainLight(TransformWorldToShadowCoord(i.ws)); float amb=saturate(dot(_SkyHorizon.rgb,.4))*.75+.12;
                float3 col=lerp(_Shallow.rgb,_Deep.rgb,saturate(1-exp(-depth*.42)))*(amb+L.color*.55*saturate(L.direction.y)*lerp(.6,1,L.shadowAttenuation));
                float fr=.04+.96*pow(1-saturate(dot(N,Vd)),5); float3 R=reflect(-Vd,N); col=lerp(col,lerp(_SkyHorizon.rgb,_SkyTop.rgb,saturate(R.y)),fr*.8);
                col+=L.color*pow(saturate(dot(N,normalize(L.direction+Vd))),260)*2.2*L.shadowAttenuation;
                float w=sin(depth*9-_Time.y*1.7+n(p*1.3)*5); float foam=smoothstep(.5,.0,depth)*smoothstep(.3,.85,w*.5+.5+smoothstep(.12,0,depth)); foam=max(foam,smoothstep(.80,.86,a)*.18);
                float2 pd=p-_WildPlayer.xz; float r=length(pd); foam=max(foam,smoothstep(.75,1,sin(r*5-_Time.y*9))*saturate(1-r/4)*saturate(1-(_WildPlayer.y-i.ws.y)/3.5)*.6);
                col=lerp(col,_Foam.rgb*(amb+L.color*.5),foam*.8);
                return half4(MixFog(col,i.fog),saturate(smoothstep(0,.25,depth)*(.62+.34*saturate(depth*.3))+foam*.4));
            }
            ENDHLSL
        }
    }
}

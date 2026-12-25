Shader "Wild/Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [HDR] _Emission("Emission (x vertex colour)", Color) = (0,0,0,1)
        _Wind("Wind", Range(0,2)) = 0
        _Bend("Bend from player", Range(0,1)) = 0
        _Trans("Translucency", Range(0,1)) = 0
        _Gloss("Gloss", Range(0,1)) = 0.1
        _Rim("Rim", Range(0,1)) = 0.15
        [Toggle] _SeeThrough("Fade between camera and player", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _Emission;
            half _Wind; half _Bend; half _Trans; half _Gloss; half _Rim; half _SeeThrough; half _Cull;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        float4 _WildPlayer;   // xyz position
        float4 _WildWind;     // xz direction, z gust strength
        struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 c:COLOR; half fog:TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
        float3 Sway(float3 ws, half w)
        {
            if (_Wind > 0)
            {
                float t = _Time.y; float ph = dot(ws.xz, float2(.13, .17));
                float gust = sin(t*.9+ph)*.6+sin(t*2.3+ph*2.7)*.3+sin(t*5.1+ws.x*1.9+ws.y)*.12;
                float k = w*_Wind*(.18+.5*_WildWind.w);
                ws.xz += _WildWind.xz*gust*k; ws.y -= abs(gust)*k*.18;
            }
            if (_Bend > 0)
            {
                float3 d = ws-_WildPlayer.xyz; float r = length(d.xz); float f = saturate(1-r/2.6)*saturate(1-abs(d.y)/4.0);
                ws.xz += normalize(d.xz+1e-4)*f*w*_Bend; ws.y -= f*w*_Bend*.5;
            }
            return ws;
        }
        void Fade(float3 ws, float4 cs)
        {
            if (_SeeThrough > .5)
            {
                float3 cam = _WorldSpaceCameraPos; float3 to = _WildPlayer.xyz-cam; float L = length(to); float3 dir = to/max(L,1e-3);
                float3 q = ws-cam; float along = dot(q, dir); float off = length(q-dir*along);
                float keep = 1; if (along < L-1.2) keep = saturate((off-1.1)/1.6);
                keep = min(keep, saturate((length(q)-1.2)/1.6));
                float n = frac(52.9829189*frac(dot(floor(cs.xy), float2(.06711056,.00583715))));
                clip(keep-n*.98-.01);
            }
        }
        V vert(A i)
        {
            V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.ws = Sway(TransformObjectToWorld(i.p.xyz), i.c.a); o.cs = TransformWorldToHClip(o.ws);
            o.n = TransformObjectToWorldNormal(i.n); o.uv = TRANSFORM_TEX(i.uv,_BaseMap); o.c = i.c; o.fog = ComputeFogFactor(o.cs.z); return o;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            half4 frag(V i, bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); Fade(i.ws, i.cs);
                half3 vc = SRGBToLinear(saturate(i.c.rgb));
                half3 alb = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb*vc;
                half3 N = normalize(i.n); half3 Vd = GetWorldSpaceNormalizeViewDir(i.ws);
                if (!front && _Trans < .01) N = -N;
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws)); half sh = L.shadowAttenuation;
                half nl = dot(N, L.direction); half wrap = lerp(.18,.45,_Trans);
                half diff = saturate((nl+wrap)/(1+wrap));
                half3 col = alb*(SampleSH(N)+L.color*diff*sh);
                half back = pow(saturate(dot(-Vd, normalize(L.direction-N*.35))),3)*_Trans;
                col += alb*L.color*back*(.4+.6*sh)*1.1;
                half3 H = normalize(L.direction+Vd); col += L.color*pow(saturate(dot(N,H)),lerp(8,90,_Gloss))*_Gloss*.6*sh;
                half fr = pow(1-saturate(dot(N,Vd)),4); col += fr*_Rim*(SampleSH(half3(0,1,0))+L.color*.25*sh)*(alb+.15);
                col += vc*_Emission.rgb*SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex sv
            #pragma fragment sf
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 sv(A i):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 ws = Sway(TransformObjectToWorld(i.p.xyz), i.c.a);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(i.n), _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 sf():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment df
            #pragma multi_compile_instancing
            half df(V i):SV_Target { Fade(i.ws,i.cs); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormalsOnly" } ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment nf
            #pragma multi_compile_instancing
            half4 nf(V i):SV_Target { Fade(i.ws,i.cs); return half4(normalize(i.n),0); }
            ENDHLSL
        }
    }
}

Shader "Wild/Glow"
{
    Properties { [Enum(Dot,0,Petal,1,Streak,2,Beam,3,Ring,4)] _Shape("Shape",Float)=0 [HDR]_Tint("Tint",Color)=(1,1,1,1) [Enum(UnityEngine.Rendering.BlendMode)]_Dst("Dst",Float)=1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha [_Dst] ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Tint; half _Shape; half _Dst; CBUFFER_END
            struct A { float4 p:POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs:SV_POSITION; half4 c:COLOR; float2 uv:TEXCOORD0; float d:TEXCOORD1; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.cs=TransformObjectToHClip(i.p.xyz); o.c=i.c; o.uv=i.uv; o.d=o.cs.w; return o; }
            half4 frag(V i):SV_Target
            {
                float2 q=i.uv*2-1; float r=length(q); half a;
                if (_Shape<.5) a=pow(saturate(1-r),1.6);
                else if (_Shape<1.5) a=smoothstep(0,.12,1-(q.x*q.x*(1.6+q.y)*1.6+q.y*q.y));
                else if (_Shape<2.5) a=saturate(1-abs(q.x))*saturate(1-abs(q.y));
                else if (_Shape<3.5) { float s=sin(i.uv.x*37.7+_Time.y*.8)*.5+sin(i.uv.x*88+i.uv.y*9-_Time.y*3)*.5; a=(.55+.45*s)*smoothstep(0,.12,i.uv.y)*pow(1-i.uv.y,1.3); }
                else { a=smoothstep(.045,0,abs(r-.9))+.22*smoothstep(.35,.9,r)*step(r,.9); }
                return half4(i.c.rgb*_Tint.rgb,a*i.c.a*_Tint.a*saturate((i.d-.6)*.7));
            }
            ENDHLSL
        }
    }
}

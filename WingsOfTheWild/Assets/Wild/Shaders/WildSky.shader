Shader "Wild/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _SkyTop, _SkyHorizon, _SkySunCol, _SkySunDir, _SkyMoonDir, _SkyCloudCol, _SkyParams; // x stars, y cloud cover, z aurora
            struct V { float4 cs:SV_POSITION; float3 d:TEXCOORD0; };
            V vert(float4 p:POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float h(float2 p) { p = frac(p*float2(123.34,456.21)); p += dot(p,p+45.32); return frac(p.x*p.y); }
            float n(float2 p) { float2 i=floor(p), f=frac(p); f=f*f*(3-2*f); return lerp(lerp(h(i),h(i+float2(1,0)),f.x),lerp(h(i+float2(0,1)),h(i+1),f.x),f.y); }
            float fbm(float2 p) { float a=.5,s=0; for(int i=0;i<5;i++){ s+=a*n(p); p=p*2.03+17.1; a*=.5; } return s; }
            half4 frag(V i):SV_Target
            {
                float3 d = normalize(i.d); float up = saturate(d.y); float3 c = lerp(_SkyHorizon.rgb,_SkyTop.rgb,pow(up,.52));
                float sd = dot(d,_SkySunDir.xyz); c += _SkySunCol.rgb*(pow(saturate(sd),6)*.16+pow(saturate(sd),90)*.35); c += _SkySunCol.rgb*smoothstep(.9992,.9996,sd)*6*_SkySunCol.a;
                if (_SkyParams.x > .01 && d.y > 0)
                {
                    float3 a = abs(d); float2 q = d.xz/(d.y+.35)*70; float2 id = floor(q); float r = h(id); float2 f = frac(q)-.5-(float2(h(id+7),h(id+13))-.5)*.6;
                    float tw = .6+.4*sin(_Time.y*(1+r*3)+r*40); c += step(.90,r)*smoothstep(.13,.0,length(f))*tw*_SkyParams.x*float3(.9,.95,1)*1.4;
                    float md = dot(d,_SkyMoonDir.xyz); c += float3(.95,.97,1)*smoothstep(.9985,.9988,md)*1.5*_SkyParams.x; c += float3(.35,.45,.7)*pow(saturate(md),60)*.35*_SkyParams.x;
                }
                if (_SkyParams.z > .01 && d.y > 0)
                {
                    float2 p = d.xz/(d.y+.25); float band = fbm(float2(p.x*1.4+_Time.y*.03,p.y*.35)); float w = pow(saturate(1-abs(band-.5)*7),2);
                    c += lerp(float3(.1,1,.6),float3(.6,.3,1),saturate(d.y*1.6))*w*(.5+.5*n(float2(p.x*14+_Time.y*.5,1)))*_SkyParams.z*smoothstep(0,.25,d.y)*.7;
                }
                if (d.y > .01)
                {
                    float2 p = d.xz/(d.y+.12)*1.15+_Time.y*float2(.006,.003); float m = fbm(p*1.6); float cov = lerp(.62,.32,_SkyParams.y);
                    float k = smoothstep(cov,cov+.22,m); float lit = saturate((fbm(p*1.6+_SkySunDir.xz*.12)-m)*3+.55);
                    c = lerp(c, lerp(_SkyCloudCol.rgb*.62,_SkyCloudCol.rgb,lit)+_SkySunCol.rgb*pow(saturate(sd),8)*.4, k*smoothstep(.01,.22,d.y)*.9);
                }
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}

Shader "Duel/SplitEcho"
{
    Properties
    {
        _MainTex ("Pose", 2D) = "white" {}
        _Tint ("Edge", Color) = (1,0.16,0.31,1)
        _Burst ("Break phase", Float) = 0
        _Fade ("Visibility", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Burst, _Fade;
            CBUFFER_END
            struct Input
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                float4 motion : TEXCOORD1;
                float4 shard : TEXCOORD2;
            };
            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 edge : TEXCOORD1;
            };
            Output Vert(Input v)
            {
                Output o;
                float t = _Burst;
                float2 offset = v.position.xy - v.motion.xy;
                float s, c;
                sincos(v.shard.z*t, s, c);
                float2 turned = float2(c*offset.x-s*offset.y, s*offset.x+c*offset.y);
                float2 center = v.motion.xy + v.motion.zw*t*(1.65-0.65*t);
                center.y -= 183*t*t;
                float2 p = center + turned*(1-0.56*t*t);
                o.position = TransformObjectToHClip(float3(p,0));
                o.uv = v.uv;
                o.edge = float3(v.shard.xy,1-v.shard.x-v.shard.y);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half4 pose = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half edge = min(i.edge.x, min(i.edge.y,i.edge.z));
                half rim = (1-smoothstep(0,0.063,edge))*saturate(_Burst*38);
                half glow = saturate(_Burst*15)*(1-_Burst);
                half3 body = lerp(pose.rgb, _Tint.rgb, 0.53+0.25*glow);
                body += glow*(_Tint.rgb*.35+.07);
                body = lerp(body,lerp(_Tint.rgb,half3(1,1,1),.72),rim);
                return half4(body,pose.a*_Fade);
            }
            ENDHLSL
        }
    }
}

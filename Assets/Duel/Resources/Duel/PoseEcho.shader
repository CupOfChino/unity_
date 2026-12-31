Shader "Duel/PoseEcho"
{
    Properties
    {
        [HideInInspector] _HitWash ("Strike tint", Vector) = (0,0,0,0)
        [HideInInspector] _LightRamp ("Shared FX (0 silhouette, 1 light, 2 dust)", Float) = 0
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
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
            #pragma vertex EchoVertex
            #pragma fragment EchoFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _HitWash;
                float _LightRamp;
            CBUFFER_END
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Vertex
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            struct Pixel
            {
                float4 screen : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            Pixel EchoVertex(Vertex v)
            {
                Pixel o;
                o.screen = TransformObjectToHClip(UnityFlipSprite(v.position, unity_SpriteProps.xy));
                o.uv = v.uv;
                o.tint = v.tint * unity_SpriteColor;
                return o;
            }

            half4 EchoFragment(Pixel p) : SV_Target
            {
                half4 src = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, p.uv);
                half alpha = p.tint.a * src.a;
                if (_HitWash.a > 0) return half4(lerp(src.rgb, _HitWash.rgb, _HitWash.a)*p.tint.rgb,alpha);
                if (_LightRamp < 0.5) return half4(p.tint.rgb, alpha);
                // These shared sheets have orange baked into their RGB.
                // Use the original value range and fine detail, never its hue.
                half value = dot(src.rgb, half3(0.27, 0.61, 0.12));
                if (_LightRamp > 1.5)
                {
                    // Retain grit and occlusion while suppressing the soft fire halo.
                    half density = smoothstep(0.04h, 0.75h, src.a);
                    return half4(p.tint.rgb * (0.18h + value), alpha * density);
                }
                half3 light = p.tint.rgb * (0.18h + 1.45h * value);
                half core = smoothstep(0.36h, 0.85h, value);
                return half4(lerp(light, half3(1, 1, 1), core), alpha);
            }
            ENDHLSL
        }
    }
}

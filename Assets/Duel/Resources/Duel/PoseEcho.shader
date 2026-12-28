Shader "Duel/PoseEcho"
{
    Properties
    {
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
                half mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, p.uv).a;
                return half4(p.tint.rgb, p.tint.a * mask);
            }
            ENDHLSL
        }
    }
}

Shader "Duel/Shin"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Vertex { float3 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Pixel { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half fade : TEXCOORD1; };

            Pixel Vert(Vertex v)
            {
                Pixel o;
                o.position=TransformObjectToHClip(UnityFlipSprite(v.position,unity_SpriteProps.xy));
                o.uv=v.uv;
                o.fade=v.color.a*unity_SpriteColor.a;
                return o;
            }

            half4 Frag(Pixel p) : SV_Target
            {
                // The capture already contains emitted light. Fade both energy and coverage once.
                return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p.uv)*p.fade;
            }
            ENDHLSL
        }
    }
}

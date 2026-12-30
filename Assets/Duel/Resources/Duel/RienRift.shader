Shader "Duel/RienRift"
{
    Properties
    {
        _MainTex ("Layer", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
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
                float4x4 _ToUV;
                float4 _Cut, _Shift, _Tint, _Rect;
            CBUFFER_END
            struct Output { float4 position : SV_POSITION; float2 world : TEXCOORD0; };
            Output Vert(float3 pos : POSITION)
            {
                Output o;
                float3 world=TransformObjectToWorld(pos);
                o.position=TransformWorldToHClip(world);
                o.world=world.xy;
                return o;
            }
            half4 LayerAt(float2 world)
            {
                float2 uv=mul(_ToUV,float4(world,0,1)).xy;
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                c.a*=all(uv>=_Rect.xy) && all(uv<=_Rect.zw) ? 1 : 0;
                return c;
            }
            half4 Frag(Output i) : SV_Target
            {
                float2 axis=_Cut.zw, normal=float2(-axis.y,axis.x);
                float2 delta=(i.world-_Cut.xy)/_Shift.x;
                float u=abs(dot(delta,axis))/3.05;
                float v=dot(delta,normal);
                float reach=1-smoothstep(.56,1,u);
                float width=max(.05,1-.42*u*u);
                float bank=reach*(1-smoothstep(.66,1.4,abs(v)/width));
                // Sample each bank from its own side of the cut. The silver blade
                // occupies the narrow gap between them, never a mirrored strip.
                // Blend only at the outer edge. Tapering the displacement itself
                // would bend the pillars and the straight lip of a platform.
                float2 shift=(axis*_Shift.y+normal*_Shift.z)*sign(v);
                half4 base=LayerAt(i.world);
                half4 split=LayerAt(i.world-shift*_Shift.x);
                split.a*=step(_Shift.z,abs(v));
                half alpha=lerp(base.a,split.a,bank);
                half3 rgb=lerp(base.rgb*base.a,split.rgb*split.a,bank);
                return half4(rgb/max(alpha,.0001),alpha)*_Tint;
            }
            ENDHLSL
        }
    }
}

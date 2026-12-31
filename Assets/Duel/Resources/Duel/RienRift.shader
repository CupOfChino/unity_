Shader "Duel/RienRift"
{
    Properties
    {
        [HideInInspector] _HitWash ("Strike tint", Vector) = (0,0,0,0)
        _MainTex ("Layer", 2D) = "white" {}
        _Below ("Rear fighter", 2D) = "black" {}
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
            TEXTURE2D(_Below);
            SAMPLER(sampler_Below);
            CBUFFER_START(UnityPerMaterial)
                float4 _HitWash;
                float4 _Faults[12];
                float4x4 _ToUV, _BelowUV;
                float4 _BelowRect;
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
                c.rgb=lerp(c.rgb,_HitWash.rgb,_HitWash.a);
                c.a*=all(uv>=_Rect.xy) && all(uv<=_Rect.zw) ? 1 : 0;
                return c;
            }
            // The same twelve strokes seen before the cut-in divide all layers.
            // Hash the side of each cut to give each cell a rigid transform.
            half4 Fracture(float2 world,float2 delta)
            {
                float edge=1, cell=0;
                [unroll] for(int j=0;j<12;j++)
                {
                    float d=dot(delta,_Faults[j].xy)-_Faults[j].z;
                    edge=min(edge,abs(d));
                    cell=cell*2+step(0,d);
                }
                float3 seed=frac((cell+17)*float3(.618034,.414214,.732051));
                float motion=_Shift.y;
                float2 outward=(seed.xy-.5)*.047+sign(seed.xy-.5)*.004;
                float2 shift=outward*motion-float2(0,.052*motion*motion*seed.z);
                float a=(seed.z-.5)*.23*motion;
                float2 q=delta-shift;
                float2 rotated=float2(q.x*cos(a)-q.y*sin(a),q.x*sin(a)+q.y*cos(a));
                half4 tile=LayerAt(_Cut.xy+rotated*_Shift.x);
                half4 intact=LayerAt(world);
                // As fragments part, the first white flash resolves to a dark
                // fissure with a sliver of illuminated glass on the moving rim.
                float gap=smoothstep(.18,.95,motion)*(.001+seed.y*.005);
                float rim=abs(edge-gap);
                float light=1-smoothstep(.00016,.00105,rim);
                float glow=(1-smoothstep(0,.006,rim))*(1-motion);
                tile.rgb=lerp(tile.rgb,half3(.01,.025,.065),1-smoothstep(gap-.0005,gap,edge));
                tile.rgb=lerp(tile.rgb,half3(.48,.86,1),.09*(1-motion)+light*.68);
                tile.rgb+=light*.41+glow*half3(.12,.27,.45);
                float alpha=lerp(intact.a,tile.a,_Shift.z);
                float3 rgb=lerp(intact.rgb*intact.a,tile.rgb*tile.a,_Shift.z);
                return half4(rgb/max(alpha,.0001),alpha)*_Tint;
            }
            half BehindAt(float2 world)
            {
                float2 uv=mul(_BelowUV,float4(world,0,1)).xy;
                half a=SAMPLE_TEXTURE2D(_Below,sampler_Below,uv).a;
                return all(uv>=_BelowRect.xy) && all(uv<=_BelowRect.zw) ? a : 0;
            }
            half4 Crossing(float2 pos)
            {
                half4 c=LayerAt(pos)*_Tint;
                float2 dx=float2(_Shift.x,0),dy=dx.yx;
                half under=BehindAt(pos);
                half edge=min(min(BehindAt(pos-dx),BehindAt(pos+dx)),
                              min(BehindAt(pos-dy),BehindAt(pos+dy)));
                half outline=saturate(under-edge)*_Shift.y;
                c.a*=1-under*.51*_Shift.y;
                c.rgb=lerp(c.rgb,half3(.66,.9,1),outline);
                c.a=lerp(c.a,.9*c.a/max(.1,1-under*.51*_Shift.y),outline);
                return c;
            }
            half4 Frag(Output i) : SV_Target
            {
                if(_Shift.w<-.5)return Crossing(i.world);
                float2 axis=_Cut.zw, normal=float2(-axis.y,axis.x);
                float2 delta=(i.world-_Cut.xy)/_Shift.x;
                if(_Shift.w>.5)return Fracture(i.world,delta);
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

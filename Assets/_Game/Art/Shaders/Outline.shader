// Cartoon outline ("inverted hull"): draws the mesh again, pushed out along its normals by a fixed
// number of screen pixels, showing only the back faces. Add it as an extra material on a renderer.
// The width is in pixels, so tiny bees far away still get a clear outline.
// An HDR colour (brighter than 1) makes the outline glow through Bloom (used for the wasps and nest).
// _GlowBoost (0-4) lets that glow come in only on dark levels: the colour is multiplied by
// 1 + _GlowBoost * global _BB_NightGlow, and GameManager sets _BB_NightGlow to 1 at night, 0 by day.
Shader "BloomBrigade/Outline"
{
    Properties
    {
        [HDR] _OutlineColor ("Outline Colour", Color) = (0, 0, 0, 1)
        _OutlinePixels ("Width (pixels)", Range(0, 8)) = 2
        _GlowBoost ("Extra glow at night", Range(0, 4)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Outline"
            // Own pass name: a Render Objects feature on the URP renderer draws ALL outlines together right
            // after the opaque objects. Drawn in between ("bee, outline, bee, outline...") they broke the
            // SRP Batcher for every bee. Same picture, because the outline sits behind the model anyway.
            Tags { "LightMode" = "BBOutline" }
            Cull Front
            ZWrite On
            Offset 2, 8   // sit just behind the model, so thin two-sided parts (wings, legs) are not covered by it

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlinePixels;
                float _GlowBoost;
            CBUFFER_END
            float _BB_NightGlow;   // global, set by GameManager when a level starts

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float4 positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float2 normalCS = TransformWorldToHClipDir(normalWS).xy;
                float len = length(normalCS);
                if (len > 1e-5)
                {
                    // Pixels -> clip space: 2 / screen size, times w so the width stays the same at any distance.
                    positionCS.xy += (normalCS / len) * (_OutlinePixels * 2.0 / _ScreenParams.xy) * positionCS.w;
                }
                output.positionCS = positionCS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return half4(_OutlineColor.rgb * (1.0 + _GlowBoost * _BB_NightGlow), _OutlineColor.a);
            }
            ENDHLSL
        }
    }
}

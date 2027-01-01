Shader "Incremental/StylizedGrassInstanced"
{
    Properties
    {
        _RootColor ("Root Color", Color) = (0.09, 0.22, 0.05, 1)
        _MidColor  ("Mid Color",  Color) = (0.17, 0.37, 0.08, 1)
        _TipColor  ("Tip Color",  Color) = (0.32, 0.50, 0.13, 1)
        _WindSpeed ("Wind Speed", Float) = 1.85
        _WindStrength ("Wind Strength", Float) = 0.075
        _FadeStart ("Fade Start Distance", Float) = 42.0
        _FadeEnd   ("Fade End Distance",   Float) = 56.0
        _FadeInStart ("Fade In Start (LOD1)", Float) = 0.0
        _FadeInEnd   ("Fade In End (LOD1)",   Float) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Updated once per frame by AmbientFoliageRenderer so grass smoothly grows/shrinks with ZERO popping!
            float4 _FoliageFocusPos;

            CBUFFER_START(UnityPerMaterial)
                half4 _RootColor;
                half4 _MidColor;
                half4 _TipColor;
                float _WindSpeed;
                float _WindStrength;
                float _FadeStart;
                float _FadeEnd;
                float _FadeInStart;
                float _FadeInEnd;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2  uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half   fogFactor  : TEXCOORD2;
                half3  skyAmbient : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                // Compute smooth per-tuft distance fade in GPU vertex shader (zero CPU matrix rebuilds, zero pop-in!)
                float3 pivotWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float distXZ = distance(pivotWS.xz, _FoliageFocusPos.xz);

                float fadeOut = 1.0 - smoothstep(_FadeStart, max(_FadeStart + 0.5, _FadeEnd), distXZ);
                float fadeIn  = (_FadeInEnd > _FadeInStart + 0.01)
                    ? smoothstep(_FadeInStart, _FadeInEnd, distXZ)
                    : 1.0;
                float visScale = saturate(fadeOut * fadeIn);

                // Hardware clip-cull completely faded instances before rasterization (zero degenerate pixel cost!)
                if (visScale < 0.002)
                {
                    OUT.positionCS = float4(0.0, 0.0, 0.0, 0.0);
                    OUT.positionWS = pivotWS;
                    OUT.uv = (half2)IN.uv;
                    OUT.fogFactor = 0.0h;
                    OUT.skyAmbient = 0.0h;
                    return OUT;
                }

                float3 scaledOS = IN.positionOS.xyz;
                scaledOS.y *= visScale;
                scaledOS.xz *= lerp(0.45, 1.0, visScale);

                float3 posWS = TransformObjectToWorld(scaledOS);
                half h = saturate((half)IN.uv.y);

                // Smooth rolling wind gusts across the meadow (computed at tuft pivot for cohesive blades & lower ALU!)
                float wave1 = sin(_Time.y * _WindSpeed + pivotWS.x * 0.24 + pivotWS.z * 0.19);
                float wave2 = sin(_Time.y * (_WindSpeed * 1.63) + pivotWS.x * 0.61 - pivotWS.z * 0.47) * 0.35;
                float sway = (wave1 + wave2) * _WindStrength * (h * h) * visScale;
                posWS.x += sway;
                posWS.z += sway * 0.55;

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = (half2)IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                // Upward terrain-transferred SH ambient is constant per vertex — saves ~15 ALU ops per fragment!
                OUT.skyAmbient = SampleSH(half3(0.0h, 1.0h, 0.0h));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                // 3-stop painterly Elwynn grass gradient matching ground roots -> warm sunlit tips
                half h = IN.uv.y;
                half3 albedo = h < 0.5h
                    ? lerp(_RootColor.rgb, _MidColor.rgb, h * 2.0h)
                    : lerp(_MidColor.rgb, _TipColor.rgb, (h - 0.5h) * 2.0h);

                // Subtle organic warm/cool color patches across the meadow
                half patchNoise = (half)(sin(IN.positionWS.x * 0.08) * cos(IN.positionWS.z * 0.08));
                albedo = lerp(albedo, albedo * half3(1.10h, 1.04h, 0.88h), patchNoise * 0.25h + 0.25h);

                // Terrain Normal Transfer (upward normal blends grass lighting seamlessly with the terrain floor!)
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half ndotl = saturate((half)mainLight.direction.y);
                half shadow = lerp(0.42h, 1.0h, mainLight.shadowAttenuation);

                half rootAO = lerp(0.62h, 1.0h, h);
                half3 directLight = (half3)mainLight.color * (ndotl * shadow);
                half3 lit = albedo * (directLight + IN.skyAmbient) * rootAO;

                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
    }
}

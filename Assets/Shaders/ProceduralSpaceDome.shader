Shader "RoomRaid/ProceduralSpaceDome"
{
    Properties
    {
        _DeepSpaceColor ("Deep Space Color", Color) = (0.01, 0.015, 0.04, 1.0)
        _NebulaColorA ("Nebula Color A", Color) = (0.18, 0.06, 0.36, 1.0)
        _NebulaColorB ("Nebula Color B", Color) = (0.04, 0.24, 0.42, 1.0)
        _NebulaIntensity ("Nebula Intensity", Range(0.0, 2.0)) = 0.85
        _NebulaScale ("Nebula Scale", Range(0.5, 6.0)) = 2.2
        _StarDensity ("Star Grid Density", Range(20.0, 140.0)) = 68.0
        _StarBrightness ("Star Brightness", Range(0.2, 3.0)) = 1.6
        _TwinkleSpeed ("Twinkle Speed", Range(0.0, 6.0)) = 1.8
        _EnvironmentDepthBias ("Environment Depth Bias", Float) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry-2"
            "RenderType" = "Opaque"
        }

        Pass
        {
            Name "ProceduralSpaceDome"
            Tags { "LightMode" = "UniversalForward" }

            Cull Front
            ZWrite Off
            ZTest Always
            Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha

            Stencil
            {
                Ref 0
                Comp NotEqual
                Pass Keep
            }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ HARD_OCCLUSION SOFT_OCCLUSION
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.meta.xr.sdk.core/Shaders/EnvironmentDepth/URP/EnvironmentOcclusionURP.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepSpaceColor;
                float4 _NebulaColorA;
                float4 _NebulaColorB;
                float _NebulaIntensity;
                float _NebulaScale;
                float _StarDensity;
                float _StarBrightness;
                float _TwinkleSpeed;
                float _EnvironmentDepthBias;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWorld : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash13(float3 p3)
            {
                p3 = frac(p3 * 0.1031);
                p3 += dot(p3, p3.zyx + 31.32);
                return frac((p3.x + p3.y) * p3.z);
            }

            float3 Hash33(float3 p3)
            {
                p3 = frac(p3 * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yxz + 33.33);
                return frac((p3.xxy + p3.yxx) * p3.zyx);
            }

            float ValueNoise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash13(i + float3(0.0, 0.0, 0.0));
                float n100 = Hash13(i + float3(1.0, 0.0, 0.0));
                float n010 = Hash13(i + float3(0.0, 1.0, 0.0));
                float n110 = Hash13(i + float3(1.0, 1.0, 0.0));
                float n001 = Hash13(i + float3(0.0, 0.0, 1.0));
                float n101 = Hash13(i + float3(1.0, 0.0, 1.0));
                float n011 = Hash13(i + float3(0.0, 1.0, 1.0));
                float n111 = Hash13(i + float3(1.0, 1.0, 1.0));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);

                return lerp(nxy0, nxy1, f.z);
            }

            float Fbm3D(float3 p)
            {
                float sum = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    sum += amp * ValueNoise3D(p);
                    p = p * 2.03 + float3(13.7, 29.1, 7.3);
                    amp *= 0.5;
                }
                return sum;
            }

            float3 StarLayer(float3 dir, float scale, float threshold, float size)
            {
                float3 p = dir * scale;
                float3 cell = floor(p);
                float3 localPos = frac(p);

                float3 rnd = Hash33(cell);
                float spawn = step(threshold, rnd.x);

                float3 starCenter = lerp(float3(0.2, 0.2, 0.2), float3(0.8, 0.8, 0.8), rnd);
                float dist = length(localPos - starCenter);

                float core = smoothstep(size, 0.0, dist);
                core = core * core * core;

                float twinkle = 0.7 + 0.3 * sin(_Time.y * _TwinkleSpeed * (0.6 + rnd.y) + rnd.z * 6.28318);

                // Subtle color temperature variation from cool blue-white to warm gold-white
                float3 coolStar = float3(0.72, 0.86, 1.0);
                float3 warmStar = float3(1.0, 0.90, 0.72);
                float3 starTint = lerp(coolStar, warmStar, rnd.z);

                return starTint * (core * spawn * twinkle);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInputs.positionCS;
                output.posWorld = vertexInputs.positionWS;

                META_DEPTH_INITIALIZE_VERTEX_OUTPUT(output, input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 viewDir = normalize(input.posWorld - GetCameraPositionWS());

                // Layered 3D nebula clouds
                float3 nebCoordA = viewDir * _NebulaScale + float3(0.0, _Time.y * 0.008, 0.0);
                float3 nebCoordB = viewDir * (_NebulaScale * 1.65) - float3(_Time.y * 0.006, 0.0, 4.2);
                float nebA = Fbm3D(nebCoordA);
                float nebB = Fbm3D(nebCoordB);

                float cloudA = smoothstep(0.38, 0.82, nebA);
                float cloudB = smoothstep(0.42, 0.85, nebB);

                // Subtle galactic dust band
                float band = exp(-abs(viewDir.y + 0.25 * (nebA - 0.5)) * 3.5);

                float3 color = _DeepSpaceColor.rgb;
                color += _NebulaColorA.rgb * (cloudA * _NebulaIntensity);
                color += _NebulaColorB.rgb * (cloudB * _NebulaIntensity * (0.55 + 0.75 * band));

                // Two star octaves: bright hero stars + dense distant stars
                float3 heroStars = StarLayer(viewDir, _StarDensity * 0.55, 0.82, 0.20) * 1.4;
                float3 fineStars = StarLayer(viewDir + float3(1.7, -2.3, 0.9), _StarDensity, 0.68, 0.16) * 0.85;
                color += (heroStars + fineStars) * _StarBrightness;

                half4 finalColor = half4(color, 1.0);
                META_DEPTH_OCCLUDE_OUTPUT_PREMULTIPLY(input, finalColor, _EnvironmentDepthBias);
                return finalColor;
            }
            ENDHLSL
        }
    }
}

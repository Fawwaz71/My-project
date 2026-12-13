// Subtle additive light beam for the classroom projector (URP, unlit).
// Drawn on an open frustum mesh from the lens to the projected image (built by the setup menu):
// uv.y runs 0 at the lens -> 1 at the board, uv.x runs 0 -> 1 across each side.
// The beam is brightest at the lens, fades where a side is seen edge-on (soft silhouette),
// carries slowly drifting dust noise, and fades out when the camera is inside it.
Shader "Classroom/Projector Beam"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (0.85, 0.9, 1, 1)
        _Intensity ("Intensity", Range(0, 1)) = 0.06
        _LengthFalloff ("Length Falloff", Range(0.1, 8)) = 1.5
        _FarBrightness ("Brightness At Board", Range(0, 1)) = 0.15
        _EdgeSoftness ("Edge Softness", Range(0.1, 8)) = 1.5
        _DustStrength ("Dust Strength", Range(0, 1)) = 0.4
        _DustScale ("Dust Scale", Float) = 6
        _DustSpeed ("Dust Speed", Float) = 0.15
        _CameraFade ("Camera Fade Distance", Float) = 0.8
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Beam"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Intensity;
                half _LengthFalloff;
                half _FarBrightness;
                half _EdgeSoftness;
                half _DustStrength;
                float _DustScale;
                float _DustSpeed;
                float _CameraFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                Varyings output;
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            // Smooth 3D value noise in [0, 1].
            float ValueNoise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(Hash(i + float3(0, 0, 0)), Hash(i + float3(1, 0, 0)), f.x),
                         lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                         lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y),
                    f.z);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Sides seen edge-on fade out, so the cone has no hard outline.
                float facing = pow(saturate(abs(dot(normal, view))), _EdgeSoftness);
                // Soften the frustum's corners where two sides meet.
                float across = sqrt(saturate(sin(PI * input.uv.x)));
                // Brightest at the lens, dimmer towards the board.
                float along = lerp(_FarBrightness, 1.0, pow(saturate(1.0 - input.uv.y), _LengthFalloff));

                float3 drift = float3(0.13, 1.0, 0.07) * (_Time.y * _DustSpeed);
                float3 p = input.positionWS * _DustScale;
                float dust = ValueNoise(p + drift) * 0.65 + ValueNoise(p * 2.7 - drift) * 0.35;
                dust = lerp(1.0, dust * 2.0, _DustStrength);

                float cameraFade = saturate(distance(_WorldSpaceCameraPos, input.positionWS) / max(_CameraFade, 1e-3));

                float amount = facing * across * along * dust * cameraFade * _Intensity;
                return half4(_Tint.rgb * amount, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}

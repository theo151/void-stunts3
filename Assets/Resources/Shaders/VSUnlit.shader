// Light sources that ARE light: LED strips, neon, lanterns, dot-matrix signs, the screen. HDR colour drives bloom.
Shader "VoidStunts/Emissive"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1,1,1,1)
        _Intensity ("Intensity", Float) = 3
        _FarDim ("Dim with distance", Float) = 1
        _Flip ("Flipbook cols, rows, frames, fps", Vector) = (1,1,1,0)
        _Screen ("LED pitch (dots across, 0 = off)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _BaseColor; float _Intensity, _FarDim; float4 _Flip; float _Screen; CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : TEXCOORD1; float fog : TEXCOORD2; float dist : TEXCOORD3; };
            V vert(A v) { UNITY_SETUP_INSTANCE_ID(v); V o; VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz); o.positionCS = p.positionCS; o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.color = v.color; o.fog = ComputeFogFactor(p.positionCS.z); o.dist = length(p.positionVS); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 uv = i.uv;
                if (_Flip.z > 1.5)
                {
                    // animated billboard: a sprite sheet played at _Flip.w frames per second (rows read top-down)
                    float f = fmod(floor(_Time.y * _Flip.w), _Flip.z);
                    float col = fmod(f, _Flip.x), row = _Flip.y - 1 - floor(f / _Flip.x);
                    uv = (saturate(uv) * 0.992 + 0.004 + float2(col, row)) / _Flip.xy;
                }
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb * i.color.rgb * _Intensity;
                if (_Screen > 0)
                {
                    // LED-wall pitch: soft dots, readable from far away, alive up close
                    float2 g = frac(i.uv * float2(_Screen, _Screen * 0.5)) - 0.5;
                    c *= lerp(1, 0.55 + 0.6 * smoothstep(0.5, 0.15, length(g)), smoothstep(60.0, 12.0, i.dist));
                }
                c *= lerp(1.0, 0.35, smoothstep(40.0, 400.0, i.dist) * _FarDim); // thin far lights must not sparkle
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex dv
            #pragma fragment df
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 dv(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half df() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

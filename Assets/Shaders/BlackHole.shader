Shader "ManzanaTierra/BlackHole"
{
    // Agujero negro simple sobre un Quad (uv 0..1): circulo negro opaco con borde suave, sin animacion.
    // _Open 0..1 = tamaño del circulo (para abrirlo / cerrarlo).
    Properties
    {
        _Open ("Apertura", Range(0, 1)) = 1
        _Color ("Color", Color) = (0, 0, 0, 1)
        _Edge ("Borde suave (fraccion del radio)", Range(0.01, 0.6)) = 0.18
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "BlackHole"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // Macros de estereo: con Single Pass Instanced (Quest) sin ellas solo se dibuja un ojo.
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float _Open;
                float4 _Color;
                float _Edge;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float open = saturate(_Open);
                if (open <= 0.001) discard;
                float r = length((i.uv - 0.5) * 2.0) / max(open, 0.001);
                if (r > 1.0) discard;
                float a = 1.0 - smoothstep(1.0 - _Edge, 1.0, r);
                return half4(_Color.rgb, a * _Color.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

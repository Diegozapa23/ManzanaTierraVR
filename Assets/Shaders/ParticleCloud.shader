Shader "ManzanaTierra/ParticleCloud"
{
    // Particulas como esferas falsas (impostores): un quad mirando a la camara
    // sombreado como esfera, igual que la "manzana molecular" de referencia.
    // Instancia: la matriz guarda la posicion LOCAL (columna 3) y el diametro (escala);
    // _Color = rgb en sRGB + fase de vibracion en alfa.
    Properties
    {
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        ZWrite On
        Cull Off

        Pass
        {
            Name "Particles"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 quad : TEXCOORD0;
                half3 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
            UNITY_INSTANCING_BUFFER_END(Props)

            float4x4 _CloudToWorld;
            float _Jitter;
            float4 _HandL;
            float4 _HandR;
            float _PushStrength;

            float3 Push(float3 wp, float4 hand)
            {
                float3 d = wp - hand.xyz;
                float dist = length(d);
                float k = saturate(1.0 - dist / max(hand.w, 0.001)) * _PushStrength;
                return wp + d / max(dist, 0.001) * k;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                ZERO_INITIALIZE(Varyings, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float4 data = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float4x4 m = UNITY_MATRIX_M;
                float3 localCenter = float3(m._m03, m._m13, m._m23);
                float diameter = length(float3(m._m00, m._m10, m._m20));

                float3 wp = mul(_CloudToWorld, float4(localCenter, 1.0)).xyz;
                diameter *= length(float3(_CloudToWorld._m00, _CloudToWorld._m10, _CloudToWorld._m20));

                float ph = data.a * 6.2831853;
                float t = _Time.y;
                wp += float3(sin(t * 2.2 + ph), sin(t * 2.5 + ph + 2.1), sin(t * 2.8 + ph + 4.2)) * _Jitter;

                wp = Push(wp, _HandL);
                wp = Push(wp, _HandR);

                // Quad de frente a la camara (por ojo en VR).
                float3 vp = TransformWorldToView(wp);
                vp.xy += v.positionOS.xy * diameter;
                o.positionCS = TransformWViewToHClip(vp);
                o.quad = v.positionOS.xy * 2.0;
                o.color = data.rgb;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 c = i.quad;
                float d = dot(c, c);
                clip(1.0 - d);

                float3 n = float3(c.x, c.y, sqrt(1.0 - d));
                float3 L = normalize(float3(-0.45, 0.6, 0.7));
                float l = saturate(dot(n, L));
                float s = pow(saturate(dot(reflect(-L, n), float3(0, 0, 1))), 28.0);
                float3 col = i.color * (0.28 + 0.85 * l) + s * 0.4;

                #ifndef UNITY_COLORSPACE_GAMMA
                col = SRGBToLinear(saturate(col));
                #endif
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

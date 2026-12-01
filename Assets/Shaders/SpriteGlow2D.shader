Shader "Custom/SpriteGlow2D"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _GlowIntensity ("Glow Intensity", Range(0, 5)) = 1.4
        _EdgeGlow ("Edge Glow", Range(0, 3)) = 0.0
        _EdgeRadius ("Edge Radius", Range(0, 32)) = 16.0
        _EdgeColor ("Edge Glow Color", Color) = (1, 1, 1, 1)
        _AmbientLift ("Ambient Lift", Range(0, 1)) = 0.0
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Legacy properties. They're here so that materials using this shader can gracefully fallback to the legacy sprite shader.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment GlowFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _MainTex_TexelSize;
                half _GlowIntensity;
                half _EdgeGlow;
                half _EdgeRadius;
                half4 _EdgeColor;
                half _AmbientLift;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 GlowFragment(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 col = tex * input.color;
                col.rgb *= _GlowIntensity;

                if (_EdgeGlow > 0.001h)
                {
                    float2 step1 = _MainTex_TexelSize.xy * _EdgeRadius;
                    float2 step2 = step1 * 0.5;
                    half neighborAlpha = 0.0h;
                    neighborAlpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( step1.x, 0.0)).a;
                    neighborAlpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-step1.x, 0.0)).a;
                    neighborAlpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0.0,  step1.y)).a;
                    neighborAlpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0.0, -step1.y)).a;
                    neighborAlpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( step2.x,  step2.y)).a;
                    neighborAlpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-step2.x,  step2.y)).a;
                    neighborAlpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( step2.x, -step2.y)).a;
                    neighborAlpha += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-step2.x, -step2.y)).a;
                    neighborAlpha *= 0.125h;

                    half outer = saturate(neighborAlpha * (1.0h - tex.a));
                    half innerRim = tex.a * saturate((1.0h - neighborAlpha) * 2.5h);

                    col.rgb += _EdgeColor.rgb * (tex.a * _AmbientLift + innerRim * _EdgeGlow * 0.85h);

                    half haloAlpha = saturate(outer * _EdgeGlow);
                    col.rgb = lerp(_EdgeColor.rgb * max(_GlowIntensity, 1.2h), col.rgb, tex.a);
                    col.a = max(col.a, haloAlpha);
                }

                return col;
            }
            ENDHLSL
        }
    }
}

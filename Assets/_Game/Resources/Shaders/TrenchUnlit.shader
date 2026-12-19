// Unlit vertex-colour shader for generated meshes (Tunnel, Bedrock).
// Sprite shaders can't be used on a MeshRenderer: they read per-sprite values (unity_SpriteColor,
// unity_SpriteProps) that only SpriteRenderers set, so a mesh gets stale values and flickers.
// Lives in Resources/ so it's included in builds and can be loaded from code.
Shader "OpenEye/TrenchUnlit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
        CBUFFER_END

        struct Attributes { float3 positionOS : POSITION; half4 color : COLOR; };
        struct Varyings  { float4 positionCS : SV_POSITION; half4 color : COLOR; };

        Varyings vert(Attributes i)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(i.positionOS);
            o.color = i.color * _Color;
            return o;
        }

        half4 frag(Varyings i) : SV_Target { return i.color; }
        ENDHLSL

        // 2D Renderer
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }

        // Fallback for non-2D URP renderers
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }
}

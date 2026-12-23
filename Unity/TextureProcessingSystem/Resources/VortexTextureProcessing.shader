// Проходы пакета TextureProcessingSystem. Лежит в Resources, чтобы попасть в сборку игры: ссылок из сцен на него нет.
Shader "Hidden/Vortex/TextureProcessing"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #pragma target 3.0

    // Добавка к прозрачности: у полностью прозрачных пикселей сохраняется цвет, и сглаживание при показе не тянет
    // от них чёрную кайму
    #define ALPHA_BIAS (1.0 / 4096.0)

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    float4 _Axis;
    float _TargetSize;
    float _Sigma;

    float4 Fetch(float2 uv)
    {
        return tex2Dlod(_MainTex, float4(uv, 0, 0));
    }

    float4 Premultiply(v2f_img i) : SV_Target
    {
        float4 color = Fetch(i.uv);
        color.rgb *= color.a + ALPHA_BIAS;
        return color;
    }

    float4 Unpremultiply(v2f_img i) : SV_Target
    {
        float4 color = Fetch(i.uv);
        color.rgb /= color.a + ALPHA_BIAS;
        return saturate(color);
    }

    // Среднее по площади вдоль оси: каждый исходный пиксель входит с весом своей доли в итоговом
    float4 Area(v2f_img i) : SV_Target
    {
        float2 axis = _Axis.xy;
        float sourceSize = dot(_MainTex_TexelSize.zw, axis);
        float scale = sourceSize / _TargetSize;
        float start = floor(dot(i.uv, axis) * _TargetSize) * scale;
        float end = start + scale;
        float2 across = i.uv * (1.0 - axis);

        float4 sum = 0;
        float total = 0;
        int last = (int)ceil(end);
        [loop]
        for (int texel = (int)floor(start); texel < last; texel++)
        {
            float weight = max(0.0, min(end, texel + 1.0) - max(start, (float)texel));
            sum += Fetch(across + axis * ((texel + 0.5) / sourceSize)) * weight;
            total += weight;
        }
        return sum / total;
    }

    float4 Gauss(v2f_img i) : SV_Target
    {
        float2 offset = _Axis.xy * _MainTex_TexelSize.xy;
        float falloff = 0.5 / (_Sigma * _Sigma);
        int reach = (int)ceil(_Sigma * 3.0);

        float4 sum = 0;
        float total = 0;
        [loop]
        for (int tap = -reach; tap <= reach; tap++)
        {
            float shift = tap;
            float weight = exp(-falloff * shift * shift);
            sum += Fetch(i.uv + offset * shift) * weight;
            total += weight;
        }
        return sum / total;
    }
    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off

        // 0: цвет умножается на прозрачность
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Premultiply
            ENDCG
        }

        // 1: уменьшение по одной оси
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Area
            ENDCG
        }

        // 2: размытие по одной оси
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Gauss
            ENDCG
        }

        // 3: обратное деление цвета на прозрачность
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Unpremultiply
            ENDCG
        }
    }
}

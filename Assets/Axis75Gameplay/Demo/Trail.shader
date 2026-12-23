Shader "Sengine/Trail"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 position : SV_POSITION; float4 tint : COLOR; };
            Varyings vert(float4 vertex : POSITION, float4 tint : COLOR)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(vertex);
                o.tint = tint;
                return o;
            }
            float4 frag(Varyings i) : SV_Target { return i.tint; }
            ENDCG
        }
    }
}

Shader "PlanetResort/Ghost"
{
    // Placement preview: the real model, translucent, tinted green (valid) or red (blocked), softly pulsing.
    Properties
    {
        _Color ("Color", Color) = (0.4, 1, 0.6, 0.7)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" }
        // Depth pre-pass so the model does not show its own back faces through itself.
        Pass
        {
            ZWrite On
            ColorMask 0
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "PRCommon.cginc"

            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR0; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 wn = UnityObjectToWorldNormal(v.normal);
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 viewDir = normalize(_WorldSpaceCameraPos - wp);
                float rim = pow(1.0 - saturate(dot(wn, viewDir)), 2.0);
                float shade = dot(wn, normalize(wp)) * 0.25 + 0.75;
                float pulse = sin(_PR_Time * 5.0) * 0.06 + 0.94;
                float3 base = lerp(v.color.rgb, _Color.rgb, 0.55) * shade * pulse;
                o.color = fixed4(base + _Color.rgb * rim * 0.6, saturate(_Color.a + rim * 0.3));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
    FallBack Off
}

Shader "PlanetResort/Cloud"
{
    // Instanced low-poly cloud puffs. Lit per vertex like everything else, alpha-blended so they can fade
    // away as the camera descends: clouds must never sit between the player and what they are building.
    // Per instance: _Color rgb = tint (white for fair weather, grey for storm cells), a = opacity.
    // Global: _PR_CloudFade (0..1) fades every cloud at once.
    Properties
    {
        _Color ("Tint (rgb) and opacity (a)", Color) = (1,1,1,1)
    }
    SubShader
    {
        // After particles and glows, before the atmosphere shell.
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            // Depth is written so a puff's far side never blends over its near side.
            ZWrite On
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #include "UnityCG.cginc"
            #include "PRCommon.cginc"

            float _PR_CloudFade;

            struct appdata
            {
                float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR0; };

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
            UNITY_INSTANCING_BUFFER_END(Props)

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float3 wp = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                float3 wn = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
                // A slow breathing swell so the sky is never perfectly still.
                wp += wn * (sin(_PR_Time * 0.6 + dot(wp, float3(0.21, 0.17, 0.13))) * 0.04);
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));
                float3 c = PR_Shade(wp, wn, v.color.rgb * tint.rgb, 0.0);
                // Clouds catch more sky light than solid ground does.
                c += lerp(_PR_AmbientNight.rgb, _PR_AmbientDay.rgb, PR_Day(wp)) * 0.22 * tint.rgb;
                o.color.rgb = PR_Haze(c, wp);
                o.color.a = saturate(tint.a * _PR_CloudFade);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
    FallBack Off
}

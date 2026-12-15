Shader "PlanetResort/Ocean"
{
    // Sea surface. Vertex alpha = shallowness (1 at the shore, 0 over deep water).
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "PRCommon.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR0;
                float3 wp : TEXCOORD0;
                float shallow : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 up = normalize(wp);
                float t = _PR_Time;
                // Two crossing swells; calmer in the shallows so the shoreline stays put.
                float w1 = sin(dot(wp, float3(0.31, 0.17, 0.23)) * 1.9 + t * 1.1);
                float w2 = sin(dot(wp, float3(-0.19, 0.29, 0.13)) * 2.7 - t * 0.8);
                float swell = (w1 + w2) * 0.035 * (1.0 - v.color.a * 0.8);
                wp += up * swell;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));

                float day = PR_Day(wp);
                float3 viewDir = normalize(_WorldSpaceCameraPos - wp);
                float fres = pow(1.0 - saturate(dot(up, viewDir)), 3.0);
                float3 water = lerp(_PR_WaterDeep.rgb, _PR_WaterShallow.rgb, v.color.a * v.color.a);
                water *= 0.92 + (w1 * w2) * 0.06;
                float3 ambient = lerp(_PR_AmbientNight.rgb, _PR_AmbientDay.rgb, day);
                float ndl = saturate(dot(up, _PR_SunDir.xyz) * 0.6 + 0.4);
                float3 lit = water * (ambient + PR_SunTint(wp) * ndl * day);
                // Sky reflection at grazing angles and a soft sun glint.
                float3 sky = lerp(_PR_AmbientNight.rgb * 1.5, _PR_Atmosphere.rgb, day);
                lit = lerp(lit, sky, fres * 0.55);
                float3 h = normalize(viewDir + _PR_SunDir.xyz);
                float spec = pow(saturate(dot(up + float3(w1, w2, w1 * w2) * 0.05, h)), 60.0) * day;
                lit += PR_SunTint(wp) * spec * 0.6;
                o.color.rgb = PR_Haze(lit, wp);
                o.color.a = lerp(0.9, 0.5, v.color.a);
                o.wp = wp;
                o.shallow = v.color.a;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Animated foam band hugging the shoreline.
                float wave = sin(i.shallow * 34.0 - _PR_Time * 1.6 + dot(i.wp, float3(0.9, 0.7, 0.8))) * 0.5 + 0.5;
                float band = smoothstep(0.80, 0.93, i.shallow) * (1.0 - smoothstep(0.985, 1.0, i.shallow));
                float foam = band * smoothstep(0.35, 0.8, wave);
                float day = PR_Day(i.wp) * 0.75 + 0.25;
                fixed4 c = i.color;
                c.rgb = lerp(c.rgb, _PR_Foam.rgb * day, foam * 0.85);
                c.a = saturate(c.a + foam * 0.5);
                // Fade out completely where the surface meets dry land.
                c.a *= 1.0 - smoothstep(0.985, 1.0, i.shallow);
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}

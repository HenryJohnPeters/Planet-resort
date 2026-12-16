Shader "PlanetResort/Sky"
{
    // Sky dome around the camera. Near the ground it brightens toward the horizon into exactly the colour the
    // terrain's aerial haze fades to (PR_Haze), so the planet's horizon melts into the sky instead of meeting a
    // flat backdrop, deepens toward the zenith, and warms around the sun at dawn and dusk. From orbit it is the
    // plain backdrop colour, so space still looks like space.
    //
    // Cheap by construction: lit per vertex on a coarse sphere, no texture, and drawn after the opaque world
    // at the far plane with no depth write, so only pixels where the sky actually shows are shaded.
    // Global: _PR_Sky rgb = backdrop colour PlanetView picks for this altitude, a = how close to the ground (0..1).
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Geometry+499" "IgnoreProjector" = "True" "PreviewType" = "Skybox" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "PRCommon.cginc"

            float4 _PR_Sky;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; fixed3 color : COLOR0; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));
                // Pin to the far plane: anything already drawn hides the sky.
                #if defined(UNITY_REVERSED_Z)
                    o.pos.z = 1.0e-5 * o.pos.w;
                #else
                    o.pos.z = o.pos.w * (1.0 - 1.0e-5);
                #endif

                float3 camPos = _WorldSpaceCameraPos;
                float3 up = normalize(camPos);
                float3 dir = normalize(wp - camPos);
                float e = dot(dir, up);
                float day = PR_Day(camPos);
                float sunUp = dot(up, _PR_SunDir.xyz);

                float3 sky = _PR_Sky.rgb;
                float3 haze = lerp(_PR_AmbientNight.rgb * 0.8, _PR_Atmosphere.rgb, day);
                float3 zenith = sky * 0.86;
                float3 horizon = lerp(sky, haze, 0.85);
                // Golden hour: the horizon toward the sun picks up the low sun's colour.
                float golden = (1.0 - smoothstep(0.0, 0.4, sunUp)) * smoothstep(-0.3, 0.0, sunUp);
                float towardSun = saturate(dot(dir, _PR_SunDir.xyz) * 0.5 + 0.5);
                horizon = lerp(horizon, float3(1.0, 0.62, 0.42), golden * towardSun * towardSun * 0.55);
                float3 col = lerp(horizon, zenith, smoothstep(-0.02, 0.55, e));
                // Soft glow around the sun disc.
                float glow = pow(saturate(dot(dir, _PR_SunDir.xyz)), 6.0) * smoothstep(-0.25, 0.1, sunUp);
                col += PR_SunTint(camPos) * glow * 0.3;

                o.color = lerp(sky, col, saturate(_PR_Sky.a));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { return fixed4(i.color, 1.0); }
            ENDCG
        }
    }
    FallBack Off
}

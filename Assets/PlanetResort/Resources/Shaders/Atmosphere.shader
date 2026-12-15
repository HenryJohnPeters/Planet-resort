Shader "PlanetResort/Atmosphere"
{
    // Soft glowing shell around the planet: brightest at the limb, lit only on the day side.
    Properties
    {
        _Power ("Rim Power", Float) = 3.2
        _Strength ("Strength", Float) = 1.1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "PRCommon.cginc"

            float _Power, _Strength;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR0; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 n = normalize(wp);
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 viewDir = normalize(_WorldSpaceCameraPos - wp);
                float ndv = saturate(dot(n, viewDir));
                // Peak just inside the silhouette, fading to nothing at the very edge of the shell.
                float rim = pow(1.0 - ndv, _Power) * smoothstep(0.0, 0.22, ndv);
                float lit = smoothstep(-0.35, 0.45, dot(n, _PR_SunDir.xyz));
                float3 col = lerp(float3(1.0, 0.55, 0.35), _PR_Atmosphere.rgb, smoothstep(-0.1, 0.5, dot(n, _PR_SunDir.xyz)));
                o.color = fixed4(col, saturate(rim * _Strength * (0.08 + 0.92 * lit)));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
    FallBack Off
}

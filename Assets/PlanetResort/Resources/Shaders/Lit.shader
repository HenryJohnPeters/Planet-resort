Shader "PlanetResort/Lit"
{
    // Buildings, props, vegetation, ships. Vertex colour rgb = albedo, a = night-emissive mask,
    // uv.x = wind sway weight. One material for everything, GPU-instanced.
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_instancing
            // Everything drawn with this is scaled uniformly (the brief squash of a building popping in excepted,
            // where slightly-off normals do not show), so Unity can skip a per-instance inverse matrix.
            #pragma instancing_options assumeuniformscaling
            #include "UnityCG.cginc"
            #include "PRCommon.cginc"

            struct appdata
            {
                float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f { float4 pos : SV_POSITION; fixed3 color : COLOR0; };

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
            UNITY_INSTANCING_BUFFER_END(Props)

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 wn = UnityObjectToWorldNormal(v.normal);
                // Wind sway for foliage, flags and awnings.
                float sway = v.uv.x;
                float phase = _PR_Time * 1.7 + dot(wp, float3(0.37, 0.21, 0.29));
                // The wind is one world-space direction; on a sphere it must be laid flat along the ground, or
                // trees where it blows straight up and down would bob and stretch instead of sway.
                float3 up = normalize(wp);
                float3 wind = _PR_Wind.xyz - up * dot(_PR_Wind.xyz, up);
                wind *= length(_PR_Wind.xyz) * rsqrt(max(dot(wind, wind), 1.0e-4));
                wp += wind * (sin(phase) * 0.06 + sin(phase * 2.3) * 0.025) * sway * _PR_Wind.w;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));
                float4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Tint);
                float3 c = PR_Shade(wp, wn, v.color.rgb * tint.rgb, v.color.a);
                o.color = PR_Haze(c, wp);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { return fixed4(i.color, 1.0); }
            ENDCG
        }
    }
    FallBack Off
}

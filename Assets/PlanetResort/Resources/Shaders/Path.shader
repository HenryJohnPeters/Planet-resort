Shader "PlanetResort/Path"
{
    // Path ribbons draped on the terrain. Depth-biased and drawn straight after the terrain so they
    // never z-fight with it; they do not write depth, so overlapping paths blend into clean junctions.
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+5" }
        Pass
        {
            ZWrite Off
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "PRCommon.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed3 color : COLOR0; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 wn = UnityObjectToWorldNormal(v.normal);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = PR_Haze(PR_Shade(wp, wn, v.color.rgb, 0.0), wp);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { return fixed4(i.color, 1.0); }
            ENDCG
        }
    }
    FallBack Off
}

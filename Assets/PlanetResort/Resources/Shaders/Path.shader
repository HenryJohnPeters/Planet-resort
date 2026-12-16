Shader "PlanetResort/Path"
{
    // Path ribbons draped on the terrain. Depth-biased so they never z-fight with it; they do not write depth,
    // so overlapping paths blend into clean junctions. Drawn after the sea (Transparent-20), not straight after
    // the terrain: without depth, a boardwalk over a lagoon was painted over by the sea surface and looked
    // submerged. Paths are always lifted above sea level (TerrainMesher.BuildPath), so drawing them later is
    // always right, and buildings and guests still hide them through the depth test.
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Transparent-15" "IgnoreProjector" = "True" }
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

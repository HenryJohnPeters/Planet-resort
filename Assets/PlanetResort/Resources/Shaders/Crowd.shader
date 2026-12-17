Shader "PlanetResort/Crowd"
{
    // Guests, staff, birds and critters: thousands of instances, every one animated by this vertex shader.
    //
    // Mesh data (see LivingMeshes.cs):
    //   colour.rgb  albedo multiplier
    //   colour.a    tint mask: 0 = _ColorB (skin / body), 0.25 = second colour, 0.5 = untinted, 1 = _ColorA (clothes)
    //   uv.x        limb code: 0 body, -1/+1 left/right leg, -2/+2 left/right arm or wing
    //   uv.y        limbs only: distance from the limb's pivot, in model units
    // Per instance:
    //   _ColorA     rgb clothes colour, a = how far the body drops when it sits (model units)
    //   _ColorB     rgb skin / body colour, a = second colour packed as r * 2048 + g * 32 + b (5-6-5 bits, a whole number)
    //   _Anim       x = phase offset, y = animation id, z = speed (radians per second), w = uniform scale
    // Animation ids match TAnim: 0 walk, 1 idle, 2 swim, 3 dance, 4 eat (seated), 5 sleep, 6 relax, 7 cheer;
    // 8 flap (birds), 9 hop (critters); anything else is a static pose (used by the crowd impostor).
    // The instance matrix is a pure rotation + translation: +Y = planet up, +Z = heading.
    Properties
    {
        _ColorA ("Clothes", Color) = (1,1,1,0)
        _ColorB ("Skin", Color) = (1,1,1,1)
        _Anim ("Anim (phase, id, speed, scale)", Vector) = (0,1,1,1)
        _Glow ("Night self-light", Range(0,1)) = 0.25
        _Motion ("Motion amount", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #include "UnityCG.cginc"
            #include "PRCommon.cginc"

            float _PR_CrowdTime;   // global: pauses with the game, unlike _PR_Time
            float _Glow;
            float _Motion;

            struct appdata
            {
                float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f { float4 pos : SV_POSITION; fixed3 color : COLOR0; };

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ColorA)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ColorB)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Anim)
            UNITY_INSTANCING_BUFFER_END(Props)

            // 1 when the instance's animation id equals k, else 0 (ids are whole numbers).
            inline float PR_Is(float id, float k) { return saturate(1.0 - abs(id - k)); }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4 anim = UNITY_ACCESS_INSTANCED_PROP(Props, _Anim);
                float4 colA = UNITY_ACCESS_INSTANCED_PROP(Props, _ColorA);
                float4 colB = UNITY_ACCESS_INSTANCED_PROP(Props, _ColorB);

                float id = anim.y;
                float3 p = v.vertex.xyz;
                float3 n = v.normal;
                // Impostors and static wildlife (id 15) are most of the instances when zoomed out, and they need none of
                // the pose maths below; they come in their own draws, so this branch is uniform across a batch.
                UNITY_BRANCH
                if (id < 9.5)
                {
                    float t = _PR_CrowdTime * anim.z + anim.x;
                    float wWalk = PR_Is(id, 0.0);
                    float wIdle = PR_Is(id, 1.0);
                    float wSwim = PR_Is(id, 2.0);
                    float wDance = PR_Is(id, 3.0);
                    float wEat = PR_Is(id, 4.0);
                    float wSleep = PR_Is(id, 5.0);
                    float wRelax = PR_Is(id, 6.0);
                    float wCheer = PR_Is(id, 7.0);
                    float wFlap = PR_Is(id, 8.0);
                    float wHop = PR_Is(id, 9.0);

                    float code = abs(v.uv.x);
                    float side = sign(v.uv.x);
                    float limb = step(0.5, code);
                    float arm = step(1.5, code);
                    float leg = limb - arm;
                    float d = v.uv.y * limb;      // distance from the hip / shoulder / wing root
                    float h = p.y;                // height above the feet
                    float seat = colA.a;
                    float m = _Motion;
                    float s1 = sin(t);
                    float c1 = cos(t);

                    // ---- limbs, in the body's own space (shears stand in for joint rotations) ----
                    float gait = wWalk + wHop * 0.7;
                    float legSwing = side * s1 * (0.85 * gait + 0.35 * wDance + 0.4 * wSwim);
                    float armSwing = -side * s1 * 0.6 * wWalk + s1 * 0.08 * wIdle;
                    // Seated and reclined poses stretch the legs out in front.
                    float legOut = 0.95 * wEat + 0.8 * wRelax;
                    float legUp = 0.85 * wEat + 0.3 * gait * max(0.0, side * c1);
                    // Arms: up for dancing and cheering, alternate overhead strokes for swimming, hand to mouth when eating.
                    float jump = saturate(s1 * 1.5 - 0.5);
                    float rightArm = saturate(side);
                    float raise = wDance * (0.6 + 0.4 * sin(t + side * 1.3))
                                + wCheer * (0.35 + 0.65 * jump)
                                + wSwim * (0.5 + 0.5 * side * s1)
                                + wEat * rightArm * (0.45 + 0.3 * s1);
                    float spread = 0.5 * wDance + 0.4 * wCheer;
                    float armFwd = 0.6 * wEat * rightArm - 0.5 * wSwim * max(0.0, side * c1);

                    p.z += d * (leg * (legSwing + legOut) + arm * (armSwing + armFwd));
                    p.y += d * (leg * legUp + arm * 2.0 * raise);
                    p.x += d * arm * side * spread;
                    // Wings.
                    p.y += d * arm * wFlap * (s1 * 0.9 + 0.15);

                    // ---- whole-body sway, lean and twist ----
                    p.x += h * sin(t) * 0.05 * wIdle * m;
                    p.y += h * sin(t * 2.0 + 1.0) * 0.02 * wIdle;
                    p.z += h * (0.12 + 0.06 * s1) * wEat;
                    float twist = sin(t * 0.5) * 3.2 * h * wDance * m;
                    float px = p.x;
                    p.x -= p.z * twist;
                    p.z += px * twist;

                    // ---- poses that tip the whole body: prone swimming, lying asleep, reclining ----
                    float tilt = 1.15 * wSwim - 1.5708 * wSleep - 0.85 * wRelax;
                    float sT = sin(tilt);
                    float cT = cos(tilt);
                    float py = p.y;
                    p.y = py * cT - p.z * sT;
                    p.z = py * sT + p.z * cT;
                    float ny = n.y;
                    n.y = ny * cT - n.z * sT;
                    n.z = ny * sT + n.z * cT;

                    // ---- placement of each pose relative to the ground or the water line ----
                    p.z += -0.09 * wSwim + 0.11 * wSleep + 0.06 * wRelax;
                    p.y += -0.055 * wSwim + 0.032 * wSleep - seat * (0.78 * wEat + 0.6 * wRelax);
                    // Bounces: footfalls, dance beat, cheering jumps, critter hops, bobbing in the swell, breathing.
                    p.y += abs(s1) * (0.010 * wWalk + 0.030 * wDance * m + 0.045 * wHop * m)
                         + jump * jump * 0.07 * wCheer * m
                         + sin(t * 0.5) * 0.008 * wSwim
                         + s1 * 0.003 * wSleep;
                }

                p *= anim.w;
                float3 wp = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz;
                float3 wn = normalize(mul((float3x3)unity_ObjectToWorld, n));
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));

                // Tint mask in quarters: 0 skin, 1 second colour, 2 fixed, 4 clothes.
                float mask = round(v.color.a * 4.0);
                float wB = PR_Is(mask, 0.0);
                float wS = PR_Is(mask, 1.0);
                float wA = PR_Is(mask, 4.0);
                // The second colour (shorts, trousers) arrives packed as a whole number in _ColorB.a: 5-6-5 bits.
                float packed = colB.a;
                float3 second = float3(floor(packed / 2048.0), floor(fmod(packed, 2048.0) / 32.0), fmod(packed, 32.0)) * float3(1.0 / 31.0, 1.0 / 63.0, 1.0 / 31.0);
                float3 tint = colB.rgb * wB + second * wS + colA.rgb * wA + (1.0 - wA - wB - wS);
                float3 c = PR_Shade(wp, wn, v.color.rgb * tint, _Glow);
                o.color = PR_Haze(c, wp);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target { return fixed4(i.color, 1.0); }
            ENDCG
        }
    }
    FallBack Off
}

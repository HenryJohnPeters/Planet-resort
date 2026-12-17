using System.Collections.Generic;
using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Uniformed staff pottering around every working building. There is no staff simulation: each member's
    /// position is a pure function of time and the building's id (walk a stretch of the perimeter, stop to
    /// tidy, carry on), so they cost a handful of arithmetic per visible member and nothing at all when
    /// their building is over the horizon. The staffing policy decides how many appear. Uniforms follow the
    /// building's category, and so do hats (<see cref="GuestLooks.ForStaff"/>): chefs wear whites.
    /// </summary>
    public sealed class StaffCrowd
    {
        public const int Cap = 300;
        const float Margin = 0.32f, Stride = 2.4f, WalkFraction = 0.55f, WalkSpeedAnim = 10f;

        struct Post
        {
            public Placed p;
            public int count, firstSlot, hint;
            public Vector4 cloth;
            public Color32 uniform;
            public string cat;
            public byte body;
        }

        static readonly Color32[] Skins =
        {
            new Color32(246, 211, 176, 255), new Color32(232, 184, 142, 255), new Color32(201, 142, 98, 255),
            new Color32(160, 106, 68, 255), new Color32(122, 78, 50, 255), new Color32(249, 224, 200, 255)
        };
        static readonly Color32 BotShell = new Color32(200, 212, 224, 255);

        readonly List<Post> posts = new List<Post>();
        float[] heights = new float[64];
        ResortSim sim;
        int builtVersion = -1, builtPolicy = -1;

        public int Drawn { get; private set; }

        public void Init(LivingFrame f) { sim = f.Sim; }

        static Color32 Uniform(string cat)
        {
            switch (cat)
            {
                case "port": return new Color32(255, 159, 67, 255);
                case "stay": return new Color32(94, 196, 201, 255);
                case "food": return new Color32(247, 243, 234, 255);
                case "pool": return new Color32(232, 84, 84, 255);
                case "spa": return new Color32(150, 230, 200, 255);
                case "shop": return new Color32(155, 109, 222, 255);
                case "night": return new Color32(74, 66, 110, 255);
                case "ride": return new Color32(84, 140, 232, 255);
                case "future": return new Color32(200, 230, 245, 255);
                case "landmark": return new Color32(134, 199, 92, 255);
                default: return new Color32(170, 176, 188, 255);
            }
        }

        void Rebuild()
        {
            World w = sim.World;
            builtVersion = w.Version; builtPolicy = sim.Staff.Policy;
            posts.Clear();
            int slot = 0;
            GeoGrid grid = sim.Terrain.Grid;
            for (int i = 0; i < w.Items.Count; i++)
            {
                Placed p = w.Items[i];
                if (p.def.IsDeco) continue;
                int n = sim.Staff.VisibleStaff(p);
                if (n <= 0) continue;
                posts.Add(new Post
                {
                    p = p, count = n, firstSlot = slot, hint = p.entranceNode >= 0 ? p.entranceNode : grid.Nearest(p.dir),
                    cloth = LivingGfx.Rgb(Uniform(p.def.cat), LivingMeshes.SeatDrop[LivingMeshes.Human]),
                    uniform = Uniform(p.def.cat), cat = p.def.cat,
                    body = (byte)(p.def.cat == "future" ? LivingMeshes.Bot : LivingMeshes.Human)
                });
                slot += n;
            }
            if (heights.Length < slot) heights = new float[Mathf.NextPowerOfTwo(slot)];
            for (int i = 0; i < heights.Length; i++) heights[i] = float.NaN;
        }

        public void Tick(LivingFrame f, CrowdRenderer crowd)
        {
            Drawn = 0;
            World w = sim.World;
            if (w.Version != builtVersion || sim.Staff.Policy != builtPolicy) Rebuild();
            if (posts.Count == 0) return;

            float R = f.Radius;
            float limit = f.Planet.VisibleCos(0.1f);
            Vector3 camDir = f.Planet.CameraDir;
            PlanetTerrain terrain = f.Terrain;
            float time = f.LifeTime;
            int frame = f.FrameIndex;
            int drawn = 0;

            for (int i = 0; i < posts.Count && drawn < Cap; i++)
            {
                Post post = posts[i];
                Placed p = post.p;
                if (Vector3.Dot(p.dir, camDir) < limit) continue;
                BuildingDef def = p.def;
                if (!f.InFrustum(p.dir * (R + p.baseHeight), def.BoundRadius * p.scale + 1.5f)) continue;

                Vector3 fwd = SphereMath.Forward(p.dir, p.yaw);
                Vector3 right = Vector3.Cross(p.dir, fwd);
                float hw = def.HalfW * p.scale + Margin, hd = def.HalfD * p.scale + Margin;
                bool circle = def.IsCircle;
                float perimeter = circle ? LivingMath.TwoPi * hw : 4f * (hw + hd);

                for (int k = 0; k < post.count && drawn < Cap; k++)
                {
                    float hash = LivingMath.Hash01(p.uid, k + 1);
                    float sign = (k & 1) == 0 ? 1f : -1f;
                    float s = LivingMath.PatrolDistance(time, hash, 6f + hash * 3f, WalkFraction, Stride, out bool walking);
                    s = sign * s + hash * perimeter;
                    float x, z, tx, tz;
                    if (circle)
                    {
                        float ang = s / hw;
                        x = Mathf.Sin(ang) * hw; z = Mathf.Cos(ang) * hw; tx = Mathf.Cos(ang); tz = -Mathf.Sin(ang);
                    }
                    else LivingMath.RectPerimeter(hw, hd, s, out x, out z, out tx, out tz);
                    Vector3 dir = (p.dir * R + right * x + fwd * z).normalized;
                    Vector3 heading = (right * tx + fwd * tz) * sign;

                    // Footing: resampled every few frames per member, which is plenty at strolling pace.
                    int slot = post.firstSlot + k;
                    // Stored as the foot height, or -1 for "in the water".
                    float foot = heights[slot];
                    if (float.IsNaN(foot) || ((slot + frame) & 3) == 0)
                    {
                        float raw = terrain.SampleHeight(dir, post.hint);
                        int node = terrain.Grid.Nearest(dir, post.hint);
                        if (w.Nav.OnPath(node)) foot = Mathf.Max(raw, 0.1f) + CrowdRenderer.PathRise + 0.02f;
                        else foot = raw < -0.06f ? -1f : Mathf.Max(0f, raw) + 0.02f;
                        heights[slot] = foot;
                    }
                    bool afloat = foot < 0f;
                    float h = afloat ? 0f : foot;
                    Vector3 pos = dir * (R + h);

                    float grow = CrowdRenderer.DistanceGrow(Vector3.Distance(pos, f.CamPos));
                    Vector4 anim;
                    anim.x = hash * LivingMath.TwoPi;
                    anim.y = afloat ? TAnim.Swim : walking ? TAnim.Walk : TAnim.Idle;
                    anim.z = afloat ? 4.5f : walking ? WalkSpeedAnim : 1.8f;
                    anim.w = grow;
                    GuestLooks.Look look = GuestLooks.ForStaff(post.body, post.cat, post.uniform, hash);
                    Vector4 skin = post.body == LivingMeshes.Bot ? LivingGfx.Rgb(BotShell) : LivingGfx.Rgb(Skins[(int)(hash * 997f) % Skins.Length]);
                    skin.w = GuestLooks.Pack(look.second);
                    Matrix4x4 matrix = LivingGfx.Standing(pos, dir, heading);
                    if (crowd.AddFigure(f, post.body, matrix, post.cloth, skin, anim))
                        for (int a = 0; a < 3; a++)
                            if (look.Acc(a) != GuestLooks.None) crowd.AddAccessory(look.Acc(a), matrix, LivingGfx.Rgb(look.Col(a), post.cloth.w), skin, anim);
                    drawn++;
                }
            }
            Drawn = drawn;
        }
    }
}

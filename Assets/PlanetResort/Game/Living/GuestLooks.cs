using UnityEngine;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>
    /// Who wears what. Picks a guest's shirt, shorts, hair, hat and sunglasses from their seed, so the same
    /// guest always looks the same and neighbours rarely match. Pure functions of their arguments: no
    /// engine state, nothing allocated.
    /// </summary>
    public static class GuestLooks
    {
        public const byte None = 255;

        /// <summary>
        /// Everything a figure wears beyond its body mesh: up to three accessories (LivingMeshes accessory ids,
        /// or <see cref="None"/>) with the colour each is tinted, and the second colour (shorts, trousers).
        /// </summary>
        public struct Look
        {
            public byte acc0, acc1, acc2;
            public Color32 col0, col1, col2;
            public Color32 second;

            public byte Acc(int k) => k == 0 ? acc0 : k == 1 ? acc1 : acc2;
            public Color32 Col(int k) => k == 0 ? col0 : k == 1 ? col1 : col2;

            public void Add(byte acc, Color32 col)
            {
                if (acc0 == None) { acc0 = acc; col0 = col; }
                else if (acc1 == None) { acc1 = acc; col1 = col; }
                else if (acc2 == None) { acc2 = acc; col2 = col; }
            }

            public static Look Empty(Color32 second) => new Look { acc0 = None, acc1 = None, acc2 = None, second = second };
        }

        /// <summary>Holiday shirts: the resort's own bright, sunny palette.</summary>
        public static readonly Color32[] Clothes =
        {
            new Color32(255, 127, 102, 255), new Color32(255, 201, 74, 255), new Color32(94, 196, 201, 255), new Color32(155, 109, 222, 255),
            new Color32(255, 143, 177, 255), new Color32(134, 199, 92, 255), new Color32(247, 243, 234, 255), new Color32(110, 170, 240, 255),
            new Color32(255, 159, 67, 255), new Color32(232, 84, 84, 255), new Color32(72, 96, 170, 255), new Color32(150, 230, 200, 255),
            new Color32(230, 84, 160, 255), new Color32(250, 235, 120, 255)
        };

        /// <summary>Shorts: mostly calm colours, so the shirt is what you notice, with the odd loud pair.</summary>
        static readonly Color32[] Shorts =
        {
            new Color32(84, 112, 168, 255), new Color32(84, 112, 168, 255), new Color32(52, 62, 104, 255), new Color32(208, 190, 140, 255),
            new Color32(208, 190, 140, 255), new Color32(244, 240, 228, 255), new Color32(118, 132, 86, 255), new Color32(64, 170, 166, 255),
            new Color32(236, 112, 96, 255), new Color32(92, 96, 108, 255)
        };

        /// <summary>Loftian linen: pale and expensive-looking.</summary>
        static readonly Color32[] Linen =
        {
            new Color32(246, 240, 226, 255), new Color32(232, 226, 240, 255), new Color32(226, 236, 236, 255), new Color32(240, 226, 200, 255)
        };

        static readonly Color32[] Hair =
        {
            new Color32(74, 52, 40, 255), new Color32(74, 52, 40, 255), new Color32(74, 52, 40, 255), new Color32(46, 40, 44, 255),
            new Color32(46, 40, 44, 255), new Color32(124, 82, 52, 255), new Color32(124, 82, 52, 255), new Color32(232, 196, 120, 255),
            new Color32(232, 196, 120, 255), new Color32(206, 112, 56, 255), new Color32(214, 214, 220, 255), new Color32(214, 214, 220, 255)
        };

        static readonly Color32 StaffTrousers = new Color32(52, 62, 104, 255);
        static readonly Color32 Black = new Color32(40, 40, 46, 255);

        /// <summary>The second colour as the Crowd shader reads it from _ColorB.a: r * 2048 + g * 32 + b in 5-6-5 bits.</summary>
        public static float Pack(Color32 c) => (c.r >> 3) * 2048 + (c.g >> 2) * 32 + (c.b >> 3);

        static float Unit(uint h, int shift) => ((h >> shift) & 255u) / 256f;
        static Color32 From(Color32[] list, uint h, int shift) => list[(int)((h >> shift) % (uint)list.Length)];

        /// <summary>The shirt (or VIP gold) a guest wears; same bits CrowdRenderer has always used.</summary>
        public static Color32 Shirt(uint seed) => Clothes[(int)((seed >> 9) % (uint)Clothes.Length)];

        /// <summary>Hair, hat, sunglasses and shorts for a guest of the given body.</summary>
        public static Look ForGuest(int body, uint seed, bool vip)
        {
            uint h = Rng.Hash(seed ^ 0x5BD1E995u), h2 = Rng.Hash(h + 0x27D4EB2Fu);
            switch (body)
            {
                case LivingMeshes.Human:
                case LivingMeshes.Alien:
                {
                    var look = Look.Empty(From(Shorts, h2, 0));
                    bool alien = body == LivingMeshes.Alien;
                    float hatRoll = Unit(h, 16);
                    int hat = vip ? (hatRoll < 0.5f ? LivingMeshes.SunHat : -1)
                            : hatRoll < 0.2f ? LivingMeshes.SunHat : hatRoll < (alien ? 0.3f : 0.38f) ? LivingMeshes.Cap : -1;
                    if (!alien)
                    {
                        int hair = HairStyle(Unit(h, 0));
                        // Buns and curls would poke through a hat.
                        if (hat >= 0 && (hair == LivingMeshes.HairBun || hair == LivingMeshes.HairCurly)) hair = LivingMeshes.HairShort;
                        if (hair >= 0) look.Add((byte)hair, From(Hair, h2, 8));
                    }
                    if (hat >= 0) look.Add((byte)hat, From(Clothes, h2, 16));
                    if (vip || Unit(h, 24) < (alien ? 0.4f : 0.22f)) look.Add(LivingMeshes.Shades, Black);
                    return look;
                }
                case LivingMeshes.Tall:
                    return Look.Empty(From(Linen, h2, 0));
                default:
                    return Look.Empty(From(Shorts, h2, 0));
            }
        }

        /// <summary>
        /// Staff: navy trousers, their own hair, and a hat that says which building they work at (chef's hats in
        /// food, caps in the uniform colour almost everywhere else, sunglasses on the nightlife door).
        /// </summary>
        public static Look ForStaff(int body, string category, Color32 uniform, float hash)
        {
            var look = Look.Empty(StaffTrousers);
            if (body != LivingMeshes.Human) return look;
            uint h = Rng.Hash((uint)(hash * 16777216f) ^ 0x68E31DA4u);
            int hair = HairStyle(Unit(h, 0));
            if (category == "food" && (hair == LivingMeshes.HairBun || hair == LivingMeshes.HairCurly)) hair = LivingMeshes.HairShort;
            if (hair >= 0) look.Add((byte)hair, From(Hair, h, 8));
            switch (category)
            {
                case "food": look.Add(LivingMeshes.ChefHat, uniform); break;
                case "night": look.Add(LivingMeshes.Shades, Black); break;
                case "spa": break;
                default:
                    if (hair != LivingMeshes.HairBun && hair != LivingMeshes.HairCurly) look.Add(LivingMeshes.Cap, uniform);
                    break;
            }
            return look;
        }

        /// <summary>Short, long, bun, curly or (one in ten) none at all.</summary>
        static int HairStyle(float roll)
        {
            if (roll < 0.36f) return LivingMeshes.HairShort;
            if (roll < 0.6f) return LivingMeshes.HairLong;
            if (roll < 0.74f) return LivingMeshes.HairBun;
            if (roll < 0.9f) return LivingMeshes.HairCurly;
            return -1;
        }
    }
}

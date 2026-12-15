namespace PlanetResort.Core
{
    /// <summary>Small deterministic xorshift generator. Value type so systems can own independent streams.</summary>
    public struct Rng
    {
        uint s;

        public Rng(uint seed) { s = seed == 0 ? 0x9E3779B9u : seed; Next(); Next(); }

        public uint Next()
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return s;
        }

        /// <summary>Uniform in [0, 1).</summary>
        public float Value => (Next() & 0xFFFFFF) / 16777216f;

        public float Range(float min, float max) => min + (max - min) * Value;

        /// <summary>Uniform integer in [min, max).</summary>
        public int Range(int min, int max) => max <= min ? min : min + (int)(Next() % (uint)(max - min));

        public bool Chance(float p) => Value < p;

        public T Pick<T>(T[] items) => items == null || items.Length == 0 ? default : items[Range(0, items.Length)];

        public static uint Hash(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16;
            return x;
        }

        public static uint Hash(int a, int b) => Hash((uint)a * 0x9E3779B1u ^ Hash((uint)b + 0x85EBCA6Bu));

        public static float Hash01(int a, int b) => (Hash(a, b) & 0xFFFFFF) / 16777216f;
    }
}

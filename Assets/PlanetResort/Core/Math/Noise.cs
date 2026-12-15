using UnityEngine;

namespace PlanetResort.Core
{
    /// <summary>Seeded 3D simplex noise. Sampling in 3D keeps planet terrain seamless with no pole pinching.</summary>
    public sealed class Noise
    {
        readonly byte[] perm = new byte[512];

        static readonly float[] Grad =
        {
            1,1,0, -1,1,0, 1,-1,0, -1,-1,0, 1,0,1, -1,0,1, 1,0,-1, -1,0,-1, 0,1,1, 0,-1,1, 0,1,-1, 0,-1,-1
        };

        public Noise(int seed)
        {
            var rng = new Rng((uint)seed * 2654435761u + 1u);
            var p = new byte[256];
            for (int i = 0; i < 256; i++) p[i] = (byte)i;
            for (int i = 255; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                byte t = p[i]; p[i] = p[j]; p[j] = t;
            }
            for (int i = 0; i < 512; i++) perm[i] = p[i & 255];
        }

        static int FastFloor(float f) => f >= 0 ? (int)f : (int)f - 1;

        /// <summary>Simplex noise in roughly [-1, 1].</summary>
        public float Sample(float x, float y, float z)
        {
            const float F3 = 1f / 3f, G3 = 1f / 6f;
            float s = (x + y + z) * F3;
            int i = FastFloor(x + s), j = FastFloor(y + s), k = FastFloor(z + s);
            float t = (i + j + k) * G3;
            float x0 = x - (i - t), y0 = y - (j - t), z0 = z - (k - t);
            int i1, j1, k1, i2, j2, k2;
            if (x0 >= y0)
            {
                if (y0 >= z0) { i1 = 1; j1 = 0; k1 = 0; i2 = 1; j2 = 1; k2 = 0; }
                else if (x0 >= z0) { i1 = 1; j1 = 0; k1 = 0; i2 = 1; j2 = 0; k2 = 1; }
                else { i1 = 0; j1 = 0; k1 = 1; i2 = 1; j2 = 0; k2 = 1; }
            }
            else
            {
                if (y0 < z0) { i1 = 0; j1 = 0; k1 = 1; i2 = 0; j2 = 1; k2 = 1; }
                else if (x0 < z0) { i1 = 0; j1 = 1; k1 = 0; i2 = 0; j2 = 1; k2 = 1; }
                else { i1 = 0; j1 = 1; k1 = 0; i2 = 1; j2 = 1; k2 = 0; }
            }
            float x1 = x0 - i1 + G3, y1 = y0 - j1 + G3, z1 = z0 - k1 + G3;
            float x2 = x0 - i2 + 2f * G3, y2 = y0 - j2 + 2f * G3, z2 = z0 - k2 + 2f * G3;
            float x3 = x0 - 1f + 3f * G3, y3 = y0 - 1f + 3f * G3, z3 = z0 - 1f + 3f * G3;
            int ii = i & 255, jj = j & 255, kk = k & 255;
            float n = 0f;
            n += Corner(x0, y0, z0, perm[ii + perm[jj + perm[kk]]]);
            n += Corner(x1, y1, z1, perm[ii + i1 + perm[jj + j1 + perm[kk + k1]]]);
            n += Corner(x2, y2, z2, perm[ii + i2 + perm[jj + j2 + perm[kk + k2]]]);
            n += Corner(x3, y3, z3, perm[ii + 1 + perm[jj + 1 + perm[kk + 1]]]);
            return 32f * n;
        }

        static float Corner(float x, float y, float z, int hash)
        {
            float t = 0.6f - x * x - y * y - z * z;
            if (t < 0f) return 0f;
            int g = (hash % 12) * 3;
            t *= t;
            return t * t * (Grad[g] * x + Grad[g + 1] * y + Grad[g + 2] * z);
        }

        public float Sample(Vector3 p) => Sample(p.x, p.y, p.z);

        /// <summary>Fractal Brownian motion, normalised to roughly [-1, 1].</summary>
        public float Fbm(Vector3 p, int octaves, float lacunarity = 2f, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += Sample(p.x, p.y, p.z) * amp;
                norm += amp;
                p *= lacunarity; amp *= gain;
            }
            return sum / norm;
        }

        /// <summary>Ridged multifractal in [0, 1]; sharp crests for mountain ranges.</summary>
        public float Ridged(Vector3 p, int octaves, float lacunarity = 2.1f, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                float n = 1f - Mathf.Abs(Sample(p.x, p.y, p.z));
                sum += n * n * amp;
                norm += amp;
                p *= lacunarity; amp *= gain;
            }
            return sum / norm;
        }
    }
}

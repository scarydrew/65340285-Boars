using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Shared deterministic world heightfield across the entire 23.16 km x 23.16 km map.
    /// Used identically by SceneBuilder (to bake the central 1,200m Terrain) and WorldSpawner
    /// (to stream seamless procedural terrain tiles out to +-11,580m with zero height seams).
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class WorldHeightField
    {
        public const float MaxHeight = 22f;

        public static float SampleNormalized(float wx, float wz)
        {
            float distFromCamp = Mathf.Sqrt(wx * wx + wz * wz);
            // Expanded 33m dead-flat Starter Settlement plateau (Glimvale Inn + Stone Lodge + Market Courtyard)
            float campBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distFromCamp - 33f) / 42f));
            float h1 = Mathf.PerlinNoise((wx + 20000f) * 0.0085f, (wz + 20000f) * 0.0085f);
            float h2 = Mathf.PerlinNoise((wx + 50000f) * 0.022f, (wz + 50000f) * 0.022f) * 0.35f;
            float hill = Mathf.Clamp01((h1 * 0.65f + h2) * 0.72f);
            return hill * campBlend;
        }

        public static float SampleHeight(float wx, float wz)
        {
            return SampleNormalized(wx, wz) * MaxHeight;
        }

        public static Vector3 SampleNormal(float wx, float wz)
        {
            const float eps = 1.5f;
            float hL = SampleHeight(wx - eps, wz);
            float hR = SampleHeight(wx + eps, wz);
            float hD = SampleHeight(wx, wz - eps);
            float hU = SampleHeight(wx, wz + eps);
            return new Vector3(hL - hR, 2f * eps, hD - hU).normalized;
        }
    }
}

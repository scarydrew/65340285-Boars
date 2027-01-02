using UnityEngine;
using UnityEngine.Rendering;

namespace Incremental.Core
{
    /// <summary>
    /// Standalone-safe shader & material factory:
    /// - Prioritizes natively alpha-blended Sprites/Default for procedural particles & telegraphs
    /// - Automatically configures URP Transparent surface blending if falling back to URP Unlit / Particles/Unlit
    ///   so procedural particles & smoke NEVER render as opaque black/orange squares!
    /// </summary>
    public static class RuntimeShaderUtil
    {
        public static Shader FindUnlit()
        {
            return Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Unlit/Color")
                ?? Shader.Find("UI/Default")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Hidden/InternalErrorShader");
        }

        public static Shader FindParticle()
        {
            // Sprites/Default is natively alpha-blended transparent with zero URP opaque-surface pitfalls!
            return Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("UI/Default")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Hidden/InternalErrorShader");
        }

        public static Shader FindLit()
        {
            return Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard")
                ?? FindUnlit();
        }

        public static Material CreateSafeMaterial(Shader preferred, Color fallbackColor, int renderQueue = -1, bool transparent = true)
        {
            Shader sh = preferred ?? FindUnlit();
            if (sh == null) return null;
            var mat = new Material(sh);

            if (transparent && sh.name.Contains("Universal Render Pipeline"))
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                if (renderQueue < 0) renderQueue = 3000;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", fallbackColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", fallbackColor);
            if (renderQueue > 0) mat.renderQueue = renderQueue;
            return mat;
        }
    }
}

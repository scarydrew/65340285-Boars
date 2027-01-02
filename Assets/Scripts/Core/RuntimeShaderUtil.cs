using UnityEngine;

namespace Incremental.Core
{
    /// <summary>
    /// Standalone-safe shader & material factory:
    /// Guarantees runtime VFX, boss telegraphs, and particle systems NEVER throw ArgumentNullException
    /// in stripped Windows Player builds when a single shader name is missing!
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
            return Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Sprites/Default")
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

        public static Material CreateSafeMaterial(Shader preferred, Color fallbackColor, int renderQueue = -1)
        {
            Shader sh = preferred ?? FindUnlit();
            if (sh == null) return null;
            var mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", fallbackColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", fallbackColor);
            if (renderQueue > 0) mat.renderQueue = renderQueue;
            return mat;
        }
    }
}

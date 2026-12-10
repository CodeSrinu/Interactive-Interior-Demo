using System;
using UnityEngine;

namespace LowPolyToolkit
{
    /// <summary>Keeps a LowPolyToolkit/Lit material's MotionVectors pass in step with its vertex animation (wind, PSX snap).</summary>
    public static class LitMaterialSetup
    {
        const string MotionVectorsPass = "MotionVectors";
        const string AlwaysRenderMotionVectorsTag = "AlwaysRenderMotionVectors";

        public static void Apply(Material m)
        {
            // Animated materials need motion vectors even on static renderers; the rest skip the extra draw.
            bool animated = m.IsKeywordEnabled("_LPT_WIND") || m.IsKeywordEnabled("_LPT_PSX");
            string tag = animated ? "true" : "false";
            // Set only on change: the inspector calls this every repaint (same guard as URP's BaseShaderGUI).
            if (m.GetShaderPassEnabled(MotionVectorsPass) != animated) m.SetShaderPassEnabled(MotionVectorsPass, animated);
            // Unity may hand back a re-cased tag value ("false" reads as "False"); tag values are case-insensitive.
            if (!string.Equals(m.GetTag(AlwaysRenderMotionVectorsTag, false), tag, StringComparison.OrdinalIgnoreCase))
                m.SetOverrideTag(AlwaysRenderMotionVectorsTag, tag);
        }
    }
}

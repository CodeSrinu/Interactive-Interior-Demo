using UnityEditor;
using UnityEngine;

namespace LowPolyToolkit
{
    /// <summary>Default inspector for LowPolyToolkit/Lit plus <see cref="LitMaterialSetup"/> after every edit, load or undo.</summary>
    public class LitShaderGUI : ShaderGUI
    {
        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            materialEditor.PropertiesDefaultGUI(properties);
            foreach (var target in materialEditor.targets)
                if (target is Material m) LitMaterialSetup.Apply(m);
        }

        public override void ValidateMaterial(Material material) => LitMaterialSetup.Apply(material);
    }
}

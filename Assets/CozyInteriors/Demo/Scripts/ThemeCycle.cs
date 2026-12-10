using UnityEngine;

namespace CozyInteriors.Demo
{
    /// <summary>Theme gallery: fades the theme controller through its themes, one every few seconds.</summary>
    [AddComponentMenu("Cozy Interiors/Demo/Theme Cycle")]
    public sealed class ThemeCycle : MonoBehaviour
    {
        /// <summary>The controller whose themes are shown in turn.</summary>
        public ThemeController themeController;
        /// <summary>Seconds each theme stays.</summary>
        public float seconds = 3f;

        float next;
        int index;

        void Update()
        {
            if (themeController == null || themeController.themes.Length == 0 || Time.time < next) return;
            next = Time.time + seconds;
            index = (index + 1) % themeController.themes.Length;
            themeController.SetTheme(themeController.themes[index]);
        }
    }
}

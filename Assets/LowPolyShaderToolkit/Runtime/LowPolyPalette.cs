using System;
using UnityEngine;

namespace LowPolyToolkit
{
    /// <summary>64-color palette laid out as an 8x8 cell grid. Row 0 is the bottom texture row.</summary>
    [CreateAssetMenu(menuName = "Low Poly Toolkit/Palette", fileName = "LPT_Palette")]
    public sealed class LowPolyPalette : ScriptableObject
    {
        public const int GridSize = 8;
        public const int ColorCount = 64;

        [SerializeField] Color[] colors = NewColors();

        static readonly Color[] BlendScratch = new Color[ColorCount]; // main-thread only

        Texture2D texture;

        /// <summary>Incremented whenever colors change; lets consumers detect stale derived textures.</summary>
        public int Version { get; private set; }

        static Color[] NewColors()
        {
            var c = new Color[ColorCount];
            Array.Fill(c, Color.white);
            return c;
        }

        static void CheckIndex(int index)
        {
            if ((uint)index >= ColorCount) throw new ArgumentOutOfRangeException(nameof(index), index, "Palette index must be 0..63.");
        }

        public Color GetColor(int index)
        {
            CheckIndex(index);
            EnsureSize();
            return colors[index];
        }

        public void SetColor(int index, Color color)
        {
            CheckIndex(index);
            EnsureSize();
            colors[index] = color;
            Version++;
            if (texture != null) Refresh();
        }

        public Texture2D Texture
        {
            get
            {
                if (texture == null)
                {
                    texture = new Texture2D(GridSize, GridSize, TextureFormat.RGBA32, false, false)
                    {
                        name = "LPT_PaletteRuntime",
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Clamp,
                        hideFlags = HideFlags.DontSave
                    };
                    Refresh();
                }
                return texture;
            }
        }

        public static Vector2 CellUV(int index) =>
            new Vector2((index % GridSize + 0.5f) / GridSize, (index / GridSize + 0.5f) / GridSize);

        public Texture2D BakeTexture(int cellPixels = 32)
        {
            if (cellPixels < 1) throw new ArgumentOutOfRangeException(nameof(cellPixels), cellPixels, "cellPixels must be >= 1.");
            EnsureSize();
            int size = GridSize * cellPixels;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                name = "LPT_PaletteAtlas",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = colors[(y / cellPixels) * GridSize + x / cellPixels];
            tex.SetPixels(px);
            tex.Apply(false);
            return tex;
        }

        public static void BlendInto(LowPolyPalette a, LowPolyPalette b, float t, Texture2D target)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (target.width != GridSize || target.height != GridSize) throw new ArgumentException("Target must be 8x8.", nameof(target));
            var px = BlendScratch;
            for (int i = 0; i < ColorCount; i++) px[i] = Color.Lerp(a.GetColor(i), b.GetColor(i), t);
            target.SetPixels(px);
            target.Apply(false);
        }

        void Refresh()
        {
            EnsureSize();
            texture.SetPixels(colors);
            texture.Apply(false);
        }

        void EnsureSize()
        {
            if (colors != null && colors.Length == ColorCount) return;
            var old = colors;
            colors = NewColors();
            if (old != null) Array.Copy(old, colors, Math.Min(old.Length, ColorCount));
        }

        void OnValidate()
        {
            Version++;
            EnsureSize();
            if (texture != null) Refresh();
        }

        void OnDisable() => DestroyTexture();
        void OnDestroy() => DestroyTexture();

        void DestroyTexture()
        {
            if (texture == null) return;
            if (Application.isPlaying) Destroy(texture); else DestroyImmediate(texture);
            texture = null;
        }
    }
}

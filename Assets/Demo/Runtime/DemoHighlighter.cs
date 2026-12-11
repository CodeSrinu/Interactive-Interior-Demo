using System.Collections.Generic;
using UnityEngine;

namespace InteriorDemo
{
    /// <summary>
    /// Soft selection tint for whatever the crosshair is on. Furniture and objects get a clear warm lift;
    /// an individual wall piece gets only a faint cool lift, while a whole floor or ceiling is tinted as
    /// one surface. The tint goes through a MaterialPropertyBlock, so shared materials and paint colours
    /// are never modified, and it is rebuilt when a pick replaces the piece it was drawn on.
    /// </summary>
    public static class DemoHighlighter
    {
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly List<Renderer> shown = new List<Renderer>(64);
        static MaterialPropertyBlock block;

        /// <summary>
        /// Highlight an action. <paramref name="part"/> is the exact renderer the ray hit (walls, floors,
        /// switch plates), <paramref name="roomIndex"/> is its index in a <see cref="RoomAction"/> so the
        /// tint can follow the piece after a flooring swap, <paramref name="scope"/> tints a fixed group
        /// such as every ceiling tile, and <paramref name="subtle"/> is used for large room surfaces.
        /// </summary>
        public static void Show(DemoAction action, Renderer part, int roomIndex, bool subtle, Renderer[] scope = null)
        {
            Clear();
            if (action == null) return;

            // Ceiling tiles and other fixed groups highlight as one surface.
            if (scope != null && scope.Length > 0)
            {
                for (int i = 0; i < scope.Length; i++) Tint(scope[i], true);
                return;
            }

            if (action is RoomAction room)
            {
                // The whole floor is one customisation target, not the single tile under the crosshair.
                if (room.kind == RoomAction.Kind.Floor)
                {
                    var parts = room.Parts();
                    for (int i = 0; i < parts.Length; i++) Tint(parts[i], true);
                    return;
                }

                if (roomIndex >= 0) part = room.PartAt(roomIndex);

                // Never fall back to "tint everything" for a wall: that would light up the whole flat.
                if (part == null) return;
                Tint(part, subtle);
                return;
            }

            if (part != null)
            {
                Tint(part, subtle);
                return;
            }

            var children = action.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < children.Length; i++) Tint(children[i], false);
        }

        static void Tint(Renderer r, bool subtle)
        {
            if (r == null || !r.enabled || r.sharedMaterial == null) return;
            if (!r.sharedMaterial.HasProperty(TintId)) return;

            Vector4 t = r.sharedMaterial.GetVector(TintId);
            Vector4 tint = subtle
                ? new Vector4(t.x * 1.05f, t.y * 1.11f, t.z * 1.22f, t.w)
                : new Vector4(t.x * 1.34f, t.y * 1.28f, t.z * 1.10f, t.w);

            block ??= new MaterialPropertyBlock();
            block.Clear();
            block.SetVector(TintId, tint);
            r.SetPropertyBlock(block);
            shown.Add(r);
        }

        public static void Clear()
        {
            for (int i = 0; i < shown.Count; i++)
                if (shown[i] != null) shown[i].SetPropertyBlock(null);
            shown.Clear();
        }
    }
}

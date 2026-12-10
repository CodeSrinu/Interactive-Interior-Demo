using System.Text.RegularExpressions;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>What a shell piece is to the bake.</summary>
    public enum ShellPieceKind { Wall, Corner, Floor, Ceiling, Trim, Window, Door, Other }

    /// <summary>Bake data of one shell piece, read from its name. Lengths in metres along the piece's +X at scale 1.</summary>
    public struct ShellPiece
    {
        /// <summary>What the piece is to the bake.</summary>
        public ShellPieceKind kind;
        /// <summary>Model name without CI_Shell_ (for example Wall_Window_2m).</summary>
        public string id;
        /// <summary>Wall length, or the edge of a square floor or ceiling slab.</summary>
        public float length;
        /// <summary>True for a wall piece with a hole.</summary>
        public bool hasOpening;
        /// <summary>Window or door, for a wall piece with a hole.</summary>
        public Opening.Kind openingKind;
        /// <summary>The hole in piece space: x along the wall from the pivot, y up from the floor.</summary>
        public Rect hole;
        /// <summary>Door swing width along the wall and depth into the room; zero when the hole has no swing.</summary>
        public Vector2 swing;
        /// <summary>True when the hole needs a window or door piece in it (arches do not).</summary>
        public bool needsFill;
        /// <summary>True for the dado rail trims.</summary>
        public bool dado;
    }

    /// <summary>The one mapping from shell piece names to bake data. Pieces are found by name, so a renamed or scaled instance still bakes;
    /// sizes follow the spec scale table (door 0.9 x 2.1 m, double door 1.6 x 2.1 m, window 1.0 x 1.2 m from a 0.9 m sill).</summary>
    public static class ShellPieces
    {
        /// <summary>Name prefix of every shell piece.</summary>
        public const string Prefix = "CI_Shell_";
        /// <summary>Wall height at scale 1.</summary>
        public const float WallHeight = 2.7f;
        /// <summary>The ceiling slab sinks this far into the wall tops (shell ruling: no light leak), so the ceiling underside is at 2.65 m at scale 1.</summary>
        public const float CeilingSink = 0.05f;
        /// <summary>Half the wall thickness at scale 1; the corner junction sits this far from the corner pivot on both axes.</summary>
        public const float HalfThickness = 0.075f;

        static readonly Regex Size = new Regex(@"_(\d+)(?:p(\d+))?m$");

        /// <summary>Model name of a scene object: drops " (1)" and "(Clone)" endings.</summary>
        public static string ModelName(string objectName)
        {
            int cut = objectName.IndexOfAny(new[] { ' ', '(' });
            return cut < 0 ? objectName : objectName.Substring(0, cut);
        }

        /// <summary>True when the object name is a CI_Shell_ model name, known or not.</summary>
        public static bool IsShellName(string objectName) => objectName.StartsWith(Prefix, System.StringComparison.Ordinal);

        /// <summary>Resolves a scene object name to bake data; false for names that are not shell pieces this version knows.</summary>
        public static bool TryResolve(string objectName, out ShellPiece p)
        {
            p = default;
            var name = ModelName(objectName);
            if (!name.StartsWith(Prefix, System.StringComparison.Ordinal)) return false;
            var id = name.Substring(Prefix.Length);
            p.id = id;
            var m = Size.Match(id);
            float len = m.Success ? float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)
                                    + (m.Groups[2].Success ? float.Parse("0." + m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture) : 0f) : 0f;
            p.length = len;
            if (id.StartsWith("Wall_EndCap") || id.StartsWith("HalfWall_") || id.StartsWith("Threshold")) { p.kind = ShellPieceKind.Other; return true; }
            if (id.StartsWith("Wall_") || id == "Window_Shop_2m")
            {
                if (len <= 0f) return false;
                p.kind = ShellPieceKind.Wall;
                // holes as the Shell records give them (x along the wall from the pivot, y up)
                switch (id)
                {
                    case "Wall_Window_2m": Hole(ref p, Opening.Kind.Window, 0.5f, 0.9f, 1.5f, 2.1f, Vector2.zero, true); break;
                    case "Wall_Window_1m": Hole(ref p, Opening.Kind.Window, 0.2f, 1.5f, 0.8f, 2.1f, Vector2.zero, true); break;
                    case "Wall_Door_1m": Hole(ref p, Opening.Kind.Door, 0.05f, 0f, 0.95f, 2.1f, SingleSwing, true); break;
                    case "Wall_DoorDouble_2m": Hole(ref p, Opening.Kind.Door, 0.2f, 0f, 1.8f, 2.1f, DoubleSwing, true); break;
                    case "Wall_Arch_1p5m": Hole(ref p, Opening.Kind.Door, 0.25f, 0f, 1.25f, 2.25f, Vector2.zero, false); break;
                    // the shop window is a whole 2 m wall piece with its own frame and glazing, so nothing fills it
                    case "Window_Shop_2m": Hole(ref p, Opening.Kind.Window, 0.1f, 0.59f, 1.9f, 2.58f, Vector2.zero, false); break;
                }
                return true;
            }
            if (id.StartsWith("Corner_")) { p.kind = ShellPieceKind.Corner; return true; }
            if (id.StartsWith("Floor_") && len > 0f) { p.kind = ShellPieceKind.Floor; return true; }
            if (id.StartsWith("Ceiling_") && len > 0f) { p.kind = ShellPieceKind.Ceiling; return true; }
            if (id.StartsWith("Trim_")) { p.kind = ShellPieceKind.Trim; p.dado = id.StartsWith("Trim_Dado"); return true; }
            if (id.StartsWith("Window_")) { p.kind = ShellPieceKind.Window; return true; }
            if (id.StartsWith("Door_")) { p.kind = ShellPieceKind.Door; return true; }
            return false;
        }

        static readonly Vector2 SingleSwing = new Vector2(0.9f, 0.9f), DoubleSwing = new Vector2(1.6f, 0.9f);

        static void Hole(ref ShellPiece p, Opening.Kind kind, float x0, float y0, float x1, float y1, Vector2 swing, bool fill)
        {
            p.hasOpening = true;
            p.openingKind = kind;
            p.hole = Rect.MinMaxRect(x0, y0, x1, y1);
            p.swing = swing;
            p.needsFill = fill;
        }

        /// <summary>Floor area a door piece sweeps (width along the wall, depth into the room): none for the sliding barn door, 1.6 x 0.9 m for
        /// the French doors, 0.9 x 0.9 m for every other door (the golden Door_Panel has no record of its own and swings like a single door);
        /// zero for windows.</summary>
        public static Vector2 FillSwing(string fillId)
        {
            if (!fillId.StartsWith("Door_", System.StringComparison.Ordinal) || fillId.StartsWith("Door_Barn", System.StringComparison.Ordinal)) return Vector2.zero;
            return fillId.StartsWith("Door_French", System.StringComparison.Ordinal) ? DoubleSwing : SingleSwing;
        }
    }
}

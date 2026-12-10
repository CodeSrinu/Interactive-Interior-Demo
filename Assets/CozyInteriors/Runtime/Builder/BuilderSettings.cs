using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Fixed numbers of the room builder (spec "Builder" and "Grid and scale").</summary>
    public static class BuilderSettings
    {
        /// <summary>Free floor, rug and ceiling snap, and the wall item snap along and up the wall.</summary>
        public const float Grid = 0.25f;
        /// <summary>Wall-backed items slide along the wall in these steps.</summary>
        public const float WallStep = 0.05f;
        /// <summary>A wall-backed item snaps flush when its back is this close to a wall.</summary>
        public const float FlushDistance = 0.3f;
        /// <summary>Side edges of wall-backed items snap to a neighbour or a corner within this distance.</summary>
        public const float EdgeSnap = 0.1f;
        /// <summary>Surface items snap to this lattice in the parent surface frame.</summary>
        public const float SurfaceStep = 0.05f;
        /// <summary>Surface items turn in these steps (degrees).</summary>
        public const int SurfaceTurn = 15;
        /// <summary>Everything that is not on a surface turns in these steps (degrees).</summary>
        public const int Turn = 90;
        /// <summary>Lowest pivot of a wall item above the floor.</summary>
        public const float WallMin = 0.3f;
        /// <summary>Highest pivot of a wall item above the floor.</summary>
        public const float WallMax = 2.4f;
        /// <summary>Margin kept round windows and doors for wall items.</summary>
        public const float OpeningMargin = 0.05f;
        /// <summary>Rectangle overlap tolerance.</summary>
        public const float Tolerance = 0.001f;
        /// <summary>Undo depth.</summary>
        public const int UndoSteps = 200;
        /// <summary>Items per layout.</summary>
        public const int MaxItems = 2000;
        /// <summary>Item count at which the builder warns that the room is nearly full.</summary>
        public const int WarnItems = 1800;
        /// <summary>Coordinates a layout may hold, in metres from the room origin; larger values are clamped.</summary>
        public const float MaxCoordinate = 100f;

        /// <summary>Wall finishes, in the order of the _CI_Finishes table (style.json finishes).</summary>
        public static readonly string[] WallFinishes = { "Paint", "PaintDado", "Stripes", "Dots", "TileLower", "Brick" };
        /// <summary>Wall finishes that show the dado rail.</summary>
        public static readonly string[] DadoFinishes = { "PaintDado" };
        /// <summary>Floor finishes; each is a floor mesh CI_Shell_Floor_&lt;finish&gt;_&lt;size&gt;.</summary>
        public static readonly string[] FloorFinishes = { "Planks", "Herringbone", "SquareTile", "HexTile", "Terrazzo", "Carpet" };

        /// <summary>Ghost tint over a free spot (sRGB, alpha 0.45).</summary>
        public static readonly Color GhostValid = new Color32(120, 190, 130, 115);
        /// <summary>Ghost tint over a blocked spot, and the outline of an invalid loaded item (sRGB, alpha 0.45).</summary>
        public static readonly Color GhostBlocked = new Color32(210, 100, 90, 115);
    }
}

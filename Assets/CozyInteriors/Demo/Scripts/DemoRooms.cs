using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CozyInteriors.Demo
{
    /// <summary>Demo: the eight rooms, one shown at a time, each with its own builder, plus the theme, time, example and save slot actions
    /// the UI calls. Every action leaves one plain line in Message.</summary>
    [AddComponentMenu("Cozy Interiors/Demo/Demo Rooms")]
    public sealed class DemoRooms : MonoBehaviour
    {
        /// <summary>One room: its name, its builder (with the shell set) and its furnished example.</summary>
        [Serializable]
        public sealed class Room
        {
            /// <summary>Room name, also the save file prefix.</summary>
            public string name;
            /// <summary>The builder working on this room's shell.</summary>
            public RoomBuilder builder;
            /// <summary>The furnished example layout.</summary>
            public TextAsset example;
        }

        /// <summary>Save slots per room.</summary>
        public const int Slots = 3;

        /// <summary>The rooms in tab order.</summary>
        public Room[] rooms = new Room[0];
        /// <summary>The theme assets in swatch order.</summary>
        public CozyTheme[] themes = new CozyTheme[0];
        /// <summary>The scene lighting controller.</summary>
        public LightingController lighting;
        /// <summary>The cutaway, moved to the room shown.</summary>
        public Cutaway cutaway;
        /// <summary>The orbit camera, framed on the room shown.</summary>
        public OrbitCamera orbit;
        /// <summary>Camera background per preset: Day, Evening, Night.</summary>
        public Color[] backdrops = { new Color32(170, 166, 158, 255), new Color32(128, 104, 86, 255), new Color32(52, 54, 70, 255) };

        /// <summary>Index of the room shown, -1 before Start.</summary>
        public int Active { get; private set; } = -1;
        /// <summary>Save slot used by Save and Load, 0 to 2.</summary>
        public int Slot { get; set; }
        /// <summary>Folder of the save slots; Application.persistentDataPath/CozyRooms unless set.</summary>
        public string SlotDirectory { get; set; }
        /// <summary>The builder of the room shown.</summary>
        public RoomBuilder Builder => Active >= 0 ? rooms[Active].builder : null;
        /// <summary>The last action's one-line message.</summary>
        public string Message { get; private set; } = "";
        /// <summary>Raised with each new message.</summary>
        public event Action<string> MessageChanged;
        /// <summary>Raised after another room is shown.</summary>
        public event Action RoomChanged;

        void Awake()
        {
            if (string.IsNullOrEmpty(SlotDirectory)) SlotDirectory = Path.Combine(Application.persistentDataPath, "CozyRooms");
        }

        void Start()
        {
            if (Active < 0 && rooms.Length > 0) Show(0);
            if (lighting != null) SetTime(lighting.Current);
        }

        void Say(string text)
        {
            Message = text ?? "";
            MessageChanged?.Invoke(Message);
        }

        /// <summary>Shows room i and hides the others; the camera frames it.</summary>
        public void Show(int i)
        {
            if (i < 0 || i >= rooms.Length) return;
            if (Builder != null) Builder.Cancel();
            for (int k = 0; k < rooms.Length; k++)
            {
                var b = rooms[k].builder;
                if (b == null) continue;
                b.gameObject.SetActive(k == i);
                if (b.shell != null) b.shell.gameObject.SetActive(k == i);
            }
            Active = i;
            var shell = Builder.shell;
            if (cutaway != null) { cutaway.shell = shell; cutaway.builder = Builder; cutaway.MarkDirty(); }
            if (orbit != null && shell != null) orbit.Frame(shell);
            PickLamps();
            Say(rooms[i].name);
            RoomChanged?.Invoke();
        }

        /// <summary>Gives the lighting controller the lamps of the room shown.</summary>
        public void PickLamps()
        {
            if (lighting == null || Builder == null || Builder.shell == null) return;
            var lamps = new List<ILampShade>();
            foreach (var it in Builder.Items) if (it.instance != null) lamps.AddRange(it.instance.GetComponentsInChildren<LampLight>());
            var c = Builder.shell.FloorCells.Bounds.center;
            lighting.PickShadowLamps(lamps, Builder.shell.RoomToWorld(new Vector3(c.x, 0f, c.y)));
        }

        /// <summary>Switches the preset and the camera background.</summary>
        public void SetTime(TimeOfDay t)
        {
            if (lighting != null) lighting.SetTimeOfDay(t);
            if (orbit != null && orbit.TryGetComponent(out Camera cam) && backdrops.Length > (int)t) cam.backgroundColor = backdrops[(int)t];
            Say(t.ToString());
        }

        /// <summary>Fades to theme i, as one undo step of the room shown.</summary>
        public void SetTheme(int i)
        {
            if (Builder == null || i < 0 || i >= themes.Length) return;
            Builder.SetTheme(themes[i]);
            Say(themes[i].displayName);
        }

        /// <summary>Loads the furnished example of the room shown.</summary>
        public void LoadExample()
        {
            if (Builder == null || rooms[Active].example == null) return;
            Builder.Load(rooms[Active].example.text);
            Say(Builder.LastMessage);
        }

        /// <summary>File of a save slot of the room shown.</summary>
        public string SlotPath(int slot) => Path.Combine(SlotDirectory, $"{rooms[Active].name}_{slot + 1}.json");

        /// <summary>Saves the room shown to the current slot.</summary>
        public void Save()
        {
            if (Builder == null) return;
            try
            {
                Directory.CreateDirectory(SlotDirectory);
                File.WriteAllText(SlotPath(Slot), Builder.Save());
                Say($"Saved to slot {Slot + 1}.");
            }
            catch (Exception e) { Say("Could not save: " + e.Message); }
        }

        /// <summary>Loads the current slot into the room shown.</summary>
        public void Load()
        {
            if (Builder == null) return;
            var path = SlotPath(Slot);
            if (!File.Exists(path)) { Say($"Slot {Slot + 1} is empty."); return; }
            try { Builder.Load(File.ReadAllText(path)); Say(Builder.LastMessage); }
            catch (Exception e) { Say("Could not load: " + e.Message); }
        }

        /// <summary>Removes every item from the room shown, as one undo step.</summary>
        public void Clear()
        {
            if (Builder == null) return;
            Builder.Clear();
            Say("Room cleared.");
        }

        /// <summary>Undoes the last step in the room shown.</summary>
        public void Undo()
        {
            if (Builder != null && !Builder.Undo()) Say("Nothing to undo.");
        }

        /// <summary>Redoes the last undone step in the room shown.</summary>
        public void Redo()
        {
            if (Builder != null && !Builder.Redo()) Say("Nothing to redo.");
        }

        /// <summary>Sets the floor finish of the room shown.</summary>
        public void SetFloor(string finish)
        {
            if (Builder != null && Builder.SetFloorFinish(finish)) Say("Floor: " + finish);
        }

        /// <summary>Sets the finish of every wall of the room shown.</summary>
        public void SetWalls(string finish)
        {
            if (Builder != null && Builder.SetWallFinish(finish)) Say("Walls: " + finish);
        }

        /// <summary>Shows a message from elsewhere (the input layer).</summary>
        public void Tell(string text) => Say(text);
    }
}

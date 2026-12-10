using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CozyInteriors.Demo
{
    /// <summary>Demo UI (UI Toolkit): room tabs, theme swatches, Day, Evening and Night, the save slots and edit buttons in the top bar; the
    /// catalogue with room filters, a text filter and the finishes on the left; the key hint in the bottom left. Calls DemoRooms and the
    /// builder, never the other way round.</summary>
    [AddComponentMenu("Cozy Interiors/Demo/Builder UI")]
    [RequireComponent(typeof(UIDocument))]
    public sealed class BuilderUi : MonoBehaviour
    {
        /// <summary>The rooms the buttons act on.</summary>
        public DemoRooms demo;
        /// <summary>Seconds before the hint fades.</summary>
        public float hintSeconds = 8f;
        /// <summary>Seconds a message stays in the top bar.</summary>
        public float messageSeconds = 4f;

        /// <summary>Catalogue filters: every room of the pack and All.</summary>
        public static readonly string[] Filters = { "All", "Bedroom", "Kitchen", "Living", "Bakery", "Cafe", "Office", "Bathroom", "Kids", "Decor" };
        /// <summary>The key hint, as the README lists it.</summary>
        public const string Hint = "LMB place, R rotate, RMB drag orbit, wheel zoom, Del delete, Ctrl+Z undo, Ctrl+Y redo, Tab hide UI";

        VisualElement root, grid;
        Label message, hint;
        TextField filter;
        string room = "All";
        float hintAt, messageAt = -1f;
        readonly List<Button> roomTabs = new List<Button>(), filterTabs = new List<Button>(), slotButtons = new List<Button>(), timeButtons = new List<Button>();

        /// <summary>True while the UI is hidden with Tab.</summary>
        public bool Hidden { get; private set; }
        /// <summary>The panel root, for tests and captures.</summary>
        public VisualElement Root => root;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null || demo == null) return;
            grid = root.Q<ScrollView>("grid");
            grid.contentContainer.style.flexDirection = FlexDirection.Row;
            grid.contentContainer.style.flexWrap = Wrap.Wrap;
            message = root.Q<Label>("message");
            hint = root.Q<Label>("hint");
            filter = root.Q<TextField>("filter");
            hint.text = Hint;
            BuildTopBar();
            BuildCatalogueTabs();
            BuildFinishes();
            filter.textEdition.placeholder = "Filter";
            onFilter ??= _ => Fill();
            filter.RegisterValueChangedCallback(onFilter);
            demo.MessageChanged += Say;
            demo.RoomChanged += Refresh;
            themeController = FindThemeController();
            if (themeController != null) themeController.ThemeChanged += MarkTheme;
            ShowHint();
            Refresh();
        }

        void OnDisable()
        {
            if (demo == null) return;
            filter?.UnregisterValueChangedCallback(onFilter);
            demo.MessageChanged -= Say;
            demo.RoomChanged -= Refresh;
            if (themeController != null) themeController.ThemeChanged -= MarkTheme;
        }

        ThemeController themeController;
        EventCallback<ChangeEvent<string>> onFilter;
        readonly List<Button> swatches = new List<Button>();

        ThemeController FindThemeController()
        {
            foreach (var r in demo.rooms) if (r.builder != null && r.builder.themeController != null) return r.builder.themeController;
            return null;
        }

        void MarkTheme(LowPolyToolkit.LowPolyPalette current)
        {
            for (int i = 0; i < swatches.Count && i < demo.themes.Length; i++)
                swatches[i].EnableInClassList("ci-selected", demo.themes[i] != null && demo.themes[i].palette == current);
        }

        static Button Add(VisualElement parent, string name, string text, System.Action click, string cls = "ci-button")
        {
            var b = new Button(click) { name = name, text = text };
            b.AddToClassList(cls);
            parent.Add(b);
            return b;
        }

        void BuildTopBar()
        {
            var rooms = root.Q("rooms");
            rooms.Clear(); roomTabs.Clear();
            for (int i = 0; i < demo.rooms.Length; i++)
            {
                int k = i;
                roomTabs.Add(Add(rooms, "room-" + demo.rooms[i].name, demo.rooms[i].name, () => demo.Show(k), "ci-tab"));
            }
            var themes = root.Q("themes");
            themes.Clear(); swatches.Clear();
            for (int i = 0; i < demo.themes.Length; i++)
            {
                int k = i;
                var t = demo.themes[i];
                var b = Add(themes, "theme-" + t.displayName, "", () => demo.SetTheme(k), "ci-swatch");
                b.tooltip = t.displayName;
                swatches.Add(b);
                if (t.palette != null) { var c = t.palette.GetColor(SwatchCell); c.a = 1f; b.style.backgroundColor = c; } // palette alpha is smoothness
            }
            var times = root.Q("times");
            times.Clear(); timeButtons.Clear();
            foreach (var t in new[] { TimeOfDay.Day, TimeOfDay.Evening, TimeOfDay.Night })
                timeButtons.Add(Add(times, "time-" + t, t.ToString(), () => { demo.SetTime(t); MarkTime(); }, "ci-tab"));
            var actions = root.Q("actions");
            actions.Clear(); slotButtons.Clear();
            Add(actions, "example", "Example", demo.LoadExample);
            for (int i = 0; i < DemoRooms.Slots; i++)
            {
                int k = i;
                slotButtons.Add(Add(actions, "slot-" + (i + 1), (i + 1).ToString(), () => { demo.Slot = k; MarkSlot(); }, "ci-slot"));
            }
            Add(actions, "save", "Save", demo.Save);
            Add(actions, "load", "Load", demo.Load);
            Add(actions, "clear", "Clear", demo.Clear);
            Add(actions, "undo", "Undo", demo.Undo);
            Add(actions, "redo", "Redo", demo.Redo);
            MarkSlot();
            MarkTime();
        }

        /// <summary>Palette cell the swatches show: the theme's main fabric.</summary>
        public const int SwatchCell = 9;

        void BuildCatalogueTabs()
        {
            var tabs = root.Q("cat-tabs");
            tabs.Clear(); filterTabs.Clear();
            foreach (var f in Filters)
            {
                var name = f;
                filterTabs.Add(Add(tabs, "filter-" + f, f, () => { room = name; Fill(); }, "ci-chip"));
            }
        }

        void BuildFinishes()
        {
            var floors = root.Q("floors");
            floors.Clear();
            foreach (var f in BuilderSettings.FloorFinishes) { var n = f; Add(floors, "floor-" + f, f, () => demo.SetFloor(n), "ci-chip"); }
            var walls = root.Q("walls");
            walls.Clear();
            foreach (var f in BuilderSettings.WallFinishes) { var n = f; Add(walls, "wall-" + f, f, () => demo.SetWalls(n), "ci-chip"); }
        }

        void Refresh()
        {
            for (int i = 0; i < roomTabs.Count; i++) roomTabs[i].EnableInClassList("ci-selected", i == demo.Active);
            if (themeController != null) MarkTheme(themeController.Current);
            MarkTime();
            Fill();
        }

        void MarkSlot()
        {
            for (int i = 0; i < slotButtons.Count; i++) slotButtons[i].EnableInClassList("ci-selected", i == demo.Slot);
        }

        void MarkTime()
        {
            var cur = demo.lighting != null ? (int)demo.lighting.Current : 0;
            for (int i = 0; i < timeButtons.Count; i++) timeButtons[i].EnableInClassList("ci-selected", i == cur);
        }

        /// <summary>Fills the catalogue grid with the items of the current filter tab and text.</summary>
        public void Fill()
        {
            if (grid == null || demo.Builder == null || demo.Builder.catalog == null) return;
            foreach (var t in filterTabs) t.EnableInClassList("ci-selected", t.text == room);
            grid.Clear();
            var text = filter.value?.Trim() ?? "";
            foreach (var e in demo.Builder.catalog.entries)
            {
                if (e.placement == PlacementType.Shell || e.prefab == null) continue;
                if (room != "All" && e.room != room) continue;
                if (text.Length > 0 && e.displayName.IndexOf(text, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                var id = e.id;
                var cell = new Button(() => Select(id)) { name = id };
                cell.AddToClassList("ci-item");
                var icon = new VisualElement();
                icon.AddToClassList("ci-icon");
                if (e.icon != null) icon.style.backgroundImage = new StyleBackground(e.icon);
                cell.Add(icon);
                var label = new Label(e.displayName);
                label.AddToClassList("ci-item-name");
                cell.Add(label);
                grid.Add(cell);
            }
        }

        /// <summary>Picks a catalogue item for placing.</summary>
        public void Select(string id)
        {
            var b = demo.Builder;
            if (b == null) return;
            if (!b.Begin(id)) Say(b.LastMessage);
            foreach (var c in grid.Children()) c.EnableInClassList("ci-selected", c.name == id);
        }

        /// <summary>Shows one line in the top bar for a few seconds.</summary>
        public void Say(string text)
        {
            if (message == null) return;
            message.text = text;
            messageAt = Time.unscaledTime;
            message.style.opacity = string.IsNullOrEmpty(text) ? 0f : 1f;
        }

        /// <summary>Shows the key hint again; it fades after hintSeconds.</summary>
        public void ShowHint()
        {
            hintAt = Time.unscaledTime;
            if (hint != null) hint.style.opacity = 1f;
        }

        /// <summary>Hides or shows the whole UI.</summary>
        public void ToggleHidden()
        {
            Hidden = !Hidden;
            if (root != null) root.style.display = Hidden ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>True when the screen point (Input System pixels, origin bottom left) is over a panel.</summary>
        public bool IsOverUi(Vector2 screen)
        {
            if (root == null || Hidden || root.panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            var picked = root.panel.Pick(p);
            return picked != null && picked != root;
        }

        void Update()
        {
            if (hint != null && hint.resolvedStyle.opacity > 0f && Time.unscaledTime - hintAt > hintSeconds) hint.style.opacity = 0f;
            if (message != null && messageAt >= 0f && Time.unscaledTime - messageAt > messageSeconds) { message.style.opacity = 0f; messageAt = -1f; }
        }
    }
}

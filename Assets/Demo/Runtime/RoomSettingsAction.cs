using System.Collections.Generic;
using CozyInteriors;
using UnityEngine;

namespace InteriorDemo
{
    /// <summary>
    /// Always-available room panel (T): the day / evening / night preset and the floor colour theme.
    /// Both rows are read back from the live controllers, so the chips always match the room.
    /// </summary>
    [AddComponentMenu("Interior Demo/Room Settings Action")]
    public class RoomSettingsAction : DemoAction
    {
        public DemoLighting lighting;
        public RoomAction floor;

        readonly List<DemoGroup> groups = new List<DemoGroup>();

        void Awake() => Build();

        public void Build()
        {
            groups.Clear();

            var tod = new DemoGroup
            {
                label = "Time of day",
                current = lighting != null ? (int)lighting.Current : 0
            };
            tod.options.Add(new DemoOption { name = "Day" });
            tod.options.Add(new DemoOption { name = "Evening" });
            tod.options.Add(new DemoOption { name = "Night" });
            tod.pick = i =>
            {
                if (lighting != null) lighting.SetTimeOfDay((TimeOfDay)i);
                tod.current = i;
            };
            groups.Add(tod);

            if (floor != null && floor.ThemeCount > 0)
            {
                var theme = new DemoGroup { label = "Floor theme", current = floor.CurrentTheme };
                for (int i = 0; i < floor.ThemeCount; i++)
                    theme.options.Add(new DemoOption { name = floor.ThemeName(i), icon = MakeSprite(floor.ThemeIcon(i)) });
                theme.pick = i =>
                {
                    floor.SetTheme(i);
                    theme.current = i;
                };
                groups.Add(theme);
            }

            title = "Room settings";
        }

        public override List<DemoGroup> Groups
        {
            get
            {
                if (lighting != null && groups.Count > 0) groups[0].current = (int)lighting.Current;
                if (floor != null && groups.Count > 1) groups[1].current = floor.CurrentTheme;
                return groups;
            }
        }
    }
}

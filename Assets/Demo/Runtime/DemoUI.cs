using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InteriorDemo
{
    /// <summary>Runtime-built UI: title card, crosshair prompt, swap panel and toasts. Uses plain uGUI so it ships as-is.</summary>
    [AddComponentMenu("Interior Demo/Demo UI")]
    public class DemoUI : MonoBehaviour
    {
        public PlayerRig rig;

        static readonly Color Ink = new Color32(0x22, 0x1D, 0x19, 255);
        static readonly Color Paper = new Color32(0xF7, 0xF2, 0xE8, 255);
        static readonly Color Muted = new Color32(0xB9, 0xAC, 0x99, 255);
        static readonly Color Accent = new Color32(0xD2, 0x8B, 0x55, 255);
        static readonly Color PanelTone = new Color32(0x1E, 0x1A, 0x17, 240);
        static readonly Color ChipTone = new Color32(255, 255, 255, 22);
        static readonly Color ChipOn = new Color32(0xF7, 0xF2, 0xE8, 255);

        Font font;
        Canvas canvas;
        RectTransform root, panel, content;
        Image panelBg, promptBg, crosshair, veil;
        Text title, hint, prompt, toast, cta;
        CanvasGroup panelGroup, toastGroup;
        GameObject startScreen;
        Text startTitle;
        float panelT, toastT, cueT, ctaT;
        bool started;

        DemoAction active;
        DemoAction targeted;
        readonly List<Chip> chips = new List<Chip>();

        public bool Started => started;
        public bool PointerOverUI { get; private set; }
        public bool PanelOpen => active != null;

        [Tooltip("Always-available room panel (time of day + floor theme).")]
        public RoomSettingsAction settings;
        public RoomSettingsAction Settings => settings;

        class Chip
        {
            public RectTransform rect;
            public Image bg;
            public Text label;
            public bool selected;
            public int group, index;
        }

        void Awake()
        {
            font = Resources.Load<Font>("Fonts/Lato-Regular");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        void OnEnable() => DemoAction.Toast += Say;
        void OnDisable() => DemoAction.Toast -= Say;

        // ------------------------------------------------------------------ build

        void Build()
        {
            var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            root = cgo.GetComponent<RectTransform>();

            // ---- crosshair
            crosshair = Img("Crosshair", root, Circle, new Color(1f, 1f, 1f, 0.62f));
            Pin(crosshair.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));

            // ---- prompt pill
            promptBg = Img("PromptBg", root, Round, new Color32(0x1E, 0x1A, 0x17, 210));
            promptBg.type = Image.Type.Sliced;
            Pin(promptBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -86f), new Vector2(320, 50));
            prompt = Txt("Prompt", promptBg.rectTransform, "", 25, Paper, TextAnchor.MiddleCenter);
            Stretch(prompt.rectTransform, 26, 0);
            promptBg.enabled = false;

            // ---- controls cue, bottom left
            var cue = Txt("Cue", root, "WASD walk    SHIFT run    E interact    T room settings    ESC close", 19,
                new Color32(0xE8, 0xDF, 0xD0, 150), TextAnchor.LowerLeft);
            Pin(cue.rectTransform, new Vector2(0f, 0f), new Vector2(42, 34), new Vector2(900, 28));

            // ---- toast
            var tgo = new GameObject("Toast", typeof(RectTransform), typeof(CanvasGroup));
            tgo.transform.SetParent(root, false);
            toastGroup = tgo.GetComponent<CanvasGroup>();
            var tr = (RectTransform)tgo.transform;
            Pin(tr, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(760, 52));
            var tbg = Img("ToastBg", tr, Round, new Color32(0x1E, 0x1A, 0x17, 200));
            tbg.type = Image.Type.Sliced;
            Stretch(tbg.rectTransform, 0, 0);
            toast = Txt("ToastText", tr, "", 24, Paper, TextAnchor.MiddleCenter);
            Stretch(toast.rectTransform, 26, 0);
            toastGroup.alpha = 0f;

            // ---- swap panel
            var pgo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            pgo.transform.SetParent(root, false);
            panel = (RectTransform)pgo.transform;
            panelGroup = pgo.GetComponent<CanvasGroup>();
            Pin(panel, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(700, 300));
            panelBg = Img("PanelBg", panel, Round, PanelTone);
            panelBg.type = Image.Type.Sliced;
            Stretch(panelBg.rectTransform, 0, 0);

            title = Txt("Title", panel, "", 27, Paper, TextAnchor.MiddleLeft);
            Pin(title.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(560, 34));

            hint = Txt("Hint", panel, "click or 1-9  ·  ESC", 16, new Color32(0x9E, 0x92, 0x82, 255), TextAnchor.MiddleRight);
            Pin(hint.rectTransform, new Vector2(1f, 1f), new Vector2(-30f, -22f), new Vector2(220, 26));

            content = (RectTransform)new GameObject("Content", typeof(RectTransform)).transform;
            content.SetParent(panel, false);
            Pin(content, new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(700, 10));

            panelGroup.alpha = 0f;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;

            // ---- title card
            startScreen = new GameObject("Start", typeof(RectTransform), typeof(CanvasGroup));
            startScreen.transform.SetParent(root, false);
            var sr = (RectTransform)startScreen.transform;
            Stretch(sr, 0, 0);

            veil = Img("Veil", sr, null, new Color32(0x16, 0x13, 0x10, 205));
            Stretch(veil.rectTransform, 0, 0);

            var bar = Img("Rule", sr, null, new Color32(0xD2, 0x8B, 0x55, 255));
            Pin(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 132f), new Vector2(64, 3));

            startTitle = Txt("Big", sr, "COZY CORNER", 96, Paper, TextAnchor.MiddleCenter);
            Pin(startTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 176f), new Vector2(1400, 120));

            var sub = Txt("Sub", sr, "a small apartment you can redecorate", 30,
                new Color32(0xC7, 0xB5, 0x9C, 255), TextAnchor.MiddleCenter);
            Pin(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 104f), new Vector2(1400, 44));

            var keys = Txt("Keys", sr,
                "WASD  walk          SHIFT  run          MOUSE  look\n" +
                "E  open the change panel for what you are looking at          T  room settings\n" +
                "ESC  close         1 - 9  pick an option while a panel is open", 24,
                new Color32(0xB3, 0xA6, 0x93, 255), TextAnchor.MiddleCenter);
            Pin(keys.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(1400, 110));

            cta = Txt("Cta", sr, "CLICK TO STEP INSIDE", 30, Accent, TextAnchor.MiddleCenter);
            Pin(cta.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(1000, 44));
        }

        // -------------------------------------------------------------------- api

        public void SetTarget(DemoAction a)
        {
            targeted = a;
            if (a == null || active != null)
            {
                promptBg.enabled = false;
                crosshair.rectTransform.sizeDelta = new Vector2(6, 6);
                crosshair.color = new Color(1f, 1f, 1f, 0.42f);
                return;
            }
            promptBg.enabled = true;
            prompt.text = "E    " + a.title;
            float w = Mathf.Max(220f, prompt.preferredWidth + 78f);
            promptBg.rectTransform.sizeDelta = new Vector2(w, 50);
            crosshair.rectTransform.sizeDelta = new Vector2(12, 12);
            crosshair.color = new Color(1f, 0.79f, 0.55f, 0.95f);
        }

        public void Open(DemoAction a)
        {
            active = a;
            Rebuild();
            panelT = 0f;
            targeted = null;
            SetTarget(null);
        }

        public void Close()
        {
            active = null;
            chips.Clear();
            panelGroup.alpha = 0f;
            panelT = 0f;
        }

        public void Say(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            toast.text = text;
            toastT = 1f;
        }

        void Begin()
        {
            started = true;
            startScreen.SetActive(false);
        }

        /// <summary>Creates the always-available room settings panel source (time of day + floor theme).</summary>
        public void Bind(DemoLighting lighting, RoomAction floor)
        {
            if (settings != null) return;
            var go = new GameObject("RoomSettings");
            go.transform.SetParent(transform, false);
            settings = go.AddComponent<RoomSettingsAction>();
            settings.lighting = lighting;
            settings.floor = floor;
            settings.Build();
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;

            if (!started)
            {
                ctaT += Time.unscaledDeltaTime;
                var c = Accent;
                c.a = 0.55f + 0.45f * Mathf.Sin(ctaT * 2.4f);
                cta.color = c;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) Begin();
                return;
            }

            Vector2 mp = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            PointerOverUI = active != null && RectTransformUtility.RectangleContainsScreenPoint(panel, mp, null);

            if (active != null && kb != null)
            {
                for (int n = 1; n <= 9; n++)
                {
                    var key = kb[(Key)((int)Key.Digit1 + (n - 1))];
                    if (key == null || !key.wasPressedThisFrame) continue;
                    if (FlatPick(n - 1)) Rebuild();
                    break;
                }
            }

            if (active != null && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                for (int i = 0; i < chips.Count; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(chips[i].rect, mp, null)) continue;
                    var c = chips[i];
                    var groups = active.Groups;
                    if (c.group >= 0 && c.group < groups.Count)
                    {
                        active.Pick(c.group, c.index);
                        Rebuild();
                    }
                    break;
                }
            }

            // Pointer feedback: cards brighten under the mouse so the panel feels like a menu.
            for (int i = 0; i < chips.Count; i++)
            {
                var c = chips[i];
                bool over = active != null && RectTransformUtility.RectangleContainsScreenPoint(c.rect, mp, null);
                if (c.selected) c.bg.color = ChipOn;
                else c.bg.color = over ? new Color(1f, 1f, 1f, 0.17f) : ChipTone;
                if (!c.selected && c.label != null)
                    c.label.color = over ? Paper : new Color32(0xE2, 0xD8, 0xC8, 255);
            }

            float dt = Time.unscaledDeltaTime;
            panelT = Mathf.MoveTowards(panelT, active != null ? 1f : 0f, dt * 7f);
            panelGroup.alpha = panelT;
            panelGroup.interactable = active != null;
            panelGroup.blocksRaycasts = active != null;
            var p = panel.anchoredPosition;
            p.y = Mathf.Lerp(70f, 130f, panelT);
            panel.anchoredPosition = p;

            toastT = Mathf.Max(0f, toastT - dt * 0.45f);
            toastGroup.alpha = Mathf.Clamp01(toastT * 2.4f);
        }

        bool FlatPick(int flat)
        {
            if (active == null) return false;
            var groups = active.Groups;
            for (int g = 0; g < groups.Count; g++)
            {
                if (flat < groups[g].options.Count)
                {
                    active.Pick(g, flat);
                    return true;
                }
                flat -= groups[g].options.Count;
            }
            return false;
        }

        // ------------------------------------------------------------- panel build

        // Cards are laid out in centred rows. Anything past five options wraps onto a second row
        // instead of running off the panel, and every label shrinks to fit rather than being cut.
        const float MaxRowWidth = 660f;
        const float MinChipW = 96f, MaxChipW = 118f, ChipH = 120f, ChipGap = 10f;
        const float GroupGap = 18f, PadX = 28f, PadTop = 58f, PadBottom = 16f;

        void Rebuild()
        {
            chips.Clear();
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            if (active == null) return;

            title.text = active.title;

            var groups = active.Groups;
            float y = 0f;
            float widest = 0f;
            int number = 1;

            for (int gi = 0; gi < groups.Count; gi++)
            {
                var g = groups[gi];
                if (!string.IsNullOrEmpty(g.label))
                {
                    var lbl = Txt("GroupLabel", content, g.label.ToUpperInvariant(), 15,
                        new Color32(0x9E, 0x92, 0x82, 255), TextAnchor.MiddleLeft);
                    Pin(lbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -y - 2f), new Vector2(MaxRowWidth, 20));
                    y += 28f;
                }

                int n = g.options.Count;
                if (n == 0) continue;

                // Five cards read comfortably in one row; longer sets split into balanced rows.
                int rows = n <= 5 ? 1 : (n <= 8 ? 2 : 2);
                int perRow = Mathf.CeilToInt(n / (float)rows);
                float chipW = Mathf.Clamp((MaxRowWidth - (perRow - 1) * ChipGap) / perRow, MinChipW, MaxChipW);

                for (int i = 0; i < n; i++)
                {
                    if (i % perRow == 0)
                    {
                        int inRow = Mathf.Min(perRow, n - i);
                        float rowW = inRow * chipW + (inRow - 1) * ChipGap;
                        widest = Mathf.Max(widest, rowW);
                    }

                    int col = i % perRow;
                    int row = i / perRow;
                    int countThisRow = Mathf.Min(perRow, n - row * perRow);
                    float rowWidth = countThisRow * chipW + (countThisRow - 1) * ChipGap;
                    float x = -rowWidth * 0.5f + chipW * 0.5f + col * (chipW + ChipGap);
                    float top = -y - row * (ChipH + ChipGap);

                    var opt = g.options[i];
                    bool sel = i == g.current;

                    var cr = (RectTransform)new GameObject("Chip", typeof(RectTransform)).transform;
                    cr.SetParent(content, false);
                    Pin(cr, new Vector2(0.5f, 1f), new Vector2(x, top), new Vector2(chipW, ChipH));

                    var bg = Img("Bg", cr, Round, sel ? ChipOn : ChipTone);
                    bg.type = Image.Type.Sliced;
                    Stretch(bg.rectTransform, 0, 0);

                    if (opt.hasColor)
                    {
                        var sw = Img("Swatch", cr, Circle, opt.color);
                        Pin(sw.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(46, 46));
                    }
                    else if (opt.icon != null)
                    {
                        var ic = Img("Icon", cr, null, Color.white);
                        ic.sprite = opt.icon;
                        ic.preserveAspect = true;
                        Pin(ic.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(52, 52));
                    }
                    else
                    {
                        var glyph = Img("Dot", cr, Circle, sel ? Ink : new Color(1f, 1f, 1f, 0.28f));
                        Pin(glyph.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(12, 12));
                    }

                    var txt = Txt("Label", cr, opt.name, 15,
                        sel ? Ink : new Color32(0xE2, 0xD8, 0xC8, 255), TextAnchor.UpperCenter);
                    Pin(txt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(chipW - 10, 42));
                    txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                    txt.verticalOverflow = VerticalWrapMode.Truncate;
                    txt.resizeTextForBestFit = true;
                    txt.resizeTextMinSize = 10;
                    txt.resizeTextMaxSize = 15;

                    // Number badges make the 1-9 shortcuts discoverable.
                    if (number <= 9)
                    {
                        var key = Img("Key", cr, Round, sel ? new Color(0f, 0f, 0f, 0.10f) : new Color(1f, 1f, 1f, 0.10f));
                        key.type = Image.Type.Sliced;
                        Pin(key.rectTransform, new Vector2(0f, 1f), new Vector2(8f, -8f), new Vector2(20, 20));
                        var kn = Txt("N", key.rectTransform, number.ToString(), 11,
                            sel ? new Color32(0x6A, 0x5C, 0x4C, 255) : new Color32(0xB9, 0xAC, 0x99, 255),
                            TextAnchor.MiddleCenter);
                        Stretch(kn.rectTransform, 0, 0);
                    }

                    chips.Add(new Chip
                    {
                        rect = cr, bg = bg, label = txt, selected = sel,
                        group = gi, index = i,
                    });
                    number++;
                }

                int groupRows = Mathf.CeilToInt(n / (float)perRow);
                y += groupRows * (ChipH + ChipGap) + GroupGap - ChipGap;
            }

            float width = Mathf.Max(440f, widest + PadX * 2f);
            content.sizeDelta = new Vector2(width - PadX * 2f, y);
            panel.sizeDelta = new Vector2(width, PadTop + y + PadBottom);

            // Long titles get the space the hint does not need.
            float hintW = Mathf.Max(120f, hint.preferredWidth + 8f);
            title.rectTransform.sizeDelta = new Vector2(Mathf.Max(190f, width - PadX * 2f - hintW - 24f), 34);
        }

        // ----------------------------------------------------------------- helpers

        static Sprite circleSprite, roundSprite;

        static Sprite Circle
        {
            get
            {
                if (circleSprite != null) return circleSprite;
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color32[s * s];
                for (int yy = 0; yy < s; yy++)
                    for (int xx = 0; xx < s; xx++)
                    {
                        float d = Vector2.Distance(new Vector2(xx + 0.5f, yy + 0.5f), new Vector2(s * 0.5f, s * 0.5f)) - s * 0.5f + 1f;
                        px[yy * s + xx] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                circleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
                return circleSprite;
            }
        }

        static Sprite Round
        {
            get
            {
                if (roundSprite != null) return roundSprite;
                const int s = 96, r = 26;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color32[s * s];
                for (int yy = 0; yy < s; yy++)
                    for (int xx = 0; xx < s; xx++)
                    {
                        Vector2 q = new Vector2(Mathf.Abs(xx + 0.5f - s * 0.5f), Mathf.Abs(yy + 0.5f - s * 0.5f))
                                    - new Vector2(s * 0.5f - r, s * 0.5f - r);
                        float d = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
                        px[yy * s + xx] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                roundSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(30, 30, 30, 30));
                return roundSprite;
            }
        }

        Image Img(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text Txt(string name, Transform parent, string value, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = value;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.25f;
            return t;
        }

        static void Pin(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt, float x, float y)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(x, y);
            rt.offsetMax = new Vector2(-x, -y);
        }
    }
}

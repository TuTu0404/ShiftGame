using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Text = TMPro.TMP_Text;

namespace SunShift
{
    // Drives the authored phone UI made by "Sun Shift/Build Phone UI". Every widget is a real scene
    // object; this component only positions them and swaps between the compact and enlarged sizes, so
    // nothing here creates objects at runtime. It also runs in edit mode, which means the layout can
    // be dialled in from the Inspector without entering play.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SunShiftPhoneGamepadNavigation))]
    public sealed class SunShiftPhoneUI : MonoBehaviour
    {
        [Header("摆位 Placement")]
        [Tooltip("距屏幕左下角的偏移")]
        public Vector2 screenMargin = new Vector2(40f, 40f);          // 机身左下角离屏幕左下角多远；X 越大越靠右，Y 越大越靠上
        [Tooltip("常态机身尺寸，画布单位（画布固定参考 1920x1080）")]
        public Vector2 phoneSize = new Vector2(320f, 620f);           // 常态“手机”的宽/高；这是整套布局的基准尺寸，放大只是乘倍率
        [Tooltip("机身外壳四角圆角半径")]
        [Range(0f, 80f)] public float bodyRadius = 44f;               // 机身外壳的圆角大小；屏幕圆角会自动比它略小一点
        [Tooltip("机身外壳厚度，即屏幕四周的边框宽度")]
        [Range(0f, 40f)] public float bezel = 14f;                    // 机身边框厚度；越大屏幕越小、四周留黑边越宽

        [Header("尺寸切换 Size toggle")]
        [Tooltip("切换大小状态的按键")]
        [HideInInspector] public KeyCode toggleKey = KeyCode.B;
        [Tooltip("放大倍率：1.5 表示放大 50%")]
        [Range(1f, 3f)] public float enlargedScale = 1.5f;            // 切换后整体缩放倍率（从左下角原位放大，不会跑出角落）
        [Tooltip("两种尺寸之间的过渡时长，0 为瞬间切换")]
        [Range(0f, .6f)] public float toggleEase = .12f;              // 切换的缓动时长；调大更“肉”，调 0 就是硬切

        [Header("图标网格 Grid")]
        [Tooltip("列数；调大只是显示/隐藏场景里已有的格子，超出需重跑 Sun Shift/Build Phone UI")]
        [Range(2, 6)] public int columns = 4;                         // 每行几个 App；场景里只有建好数量的图标，改大不会凭空多出来
        [Tooltip("行数；调大只是显示/隐藏场景里已有的格子，超出需重跑 Sun Shift/Build Phone UI")]
        [Range(2, 7)] public int rows = 5;                            // 一共几行 App；和 columns 一起决定显示前 N 个图标
        [Tooltip("图标之间的横向/纵向间距")]
        public Vector2 iconSpacing = new Vector2(12f, 16f);           // X = 列间距，Y = 行间距；间距变大图标会自动变小
        [Tooltip("屏幕边缘到图标网格的内边距")]
        [Range(0f, 60f)] public float gridPadding = 16f;              // 网格离屏幕左右边、状态栏、底部托盘的留白
        [Tooltip("图标占单元格的比例，1 = 撑满格宽")]
        [Range(.4f, 1f)] public float iconFill = 1f;                  // 格子里的图标画多大；1 表示顶到格宽，调小四周更空
        [Tooltip("图标圆角半径")]
        [Range(0f, 40f)] public float iconRadius = 16f;               // App 图标的圆角；上限会被自动限制在图标边长的一半
        [Tooltip("是否显示图标下方的 App 名称")]
        public bool showLabels = true;                                // 关掉后图标在格子里居中，整体更干净
        [Tooltip("App 名称字号")]
        [Range(6, 20)] public int labelSize = 10;                     // 名称字号；同时占用图标下方的垂直空间
        [Tooltip("图标与名称之间的间隙，也决定名称区高度")]
        [Range(0f, 40f)] public float labelGap = 6f;                  // 图标底边到文字之间的空隙；调大图标会被压小

        [Header("机身装饰 Chrome")]
        [Tooltip("是否显示顶部刘海")]
        public bool showNotch = true;                                 // 顶部居中那块黑色圆角（假刘海）
        [Tooltip("是否显示状态栏（时间 / 电量）")]
        public bool showStatusBar = true;                             // 关掉后网格会往上占满顶部空间
        [Tooltip("状态栏高度，同时决定时间/电量字号")]
        public float statusBarHeight = 34f;                           // 状态栏占多高；字号按它的比例自动算
        [Header("主屏幕时间")]
        [Tooltip("读取这盏直射光的本地 Rotation Y。0° 为午夜，-180° 为中午，-360° 回到午夜。")]
        public Light clockSunlight;
        [Tooltip("主屏幕顶部时钟区域高度")]
        [Min(80f)] public float launcherClockHeight = 190f;
        [InspectorName("时间字号")]
        [Tooltip("主屏幕顶部大时钟的字体大小，调整后立即生效。")]
        [Min(1)] public int launcherTimeFontSize = 57;
        public Text launcherTime;
        [Tooltip("主屏幕时间下方的简短问候语。")]
        public Text launcherCaption;
        [Tooltip("主屏幕底部的手机快捷键提示。")]
        public Text launcherHint;
        [Tooltip("是否显示底部托盘")]
        public bool showDock = true;                                  // 底部半透明圆角托盘（目前只是装饰）
        [Tooltip("底部托盘高度")]
        public float dockHeight = 54f;                                // 托盘占多高；关掉托盘这项不生效
        [Tooltip("是否显示底部分页圆点")]
        public bool showPageDots = true;                              // 托盘上方的两个分页点（第一个为当前页）
        [Tooltip("在机身下方显示实时尺寸读数，方便调参")]
        public bool showDebugReadout = true;                          // 机身左下角外面的小字：当前尺寸×倍率+屏幕分辨率

        [Header("场景控件引用 Authored widgets")]
        [Tooltip("机身根节点，其余控件都按它的坐标系摆放")]
        public RectTransform device;                                  // 布局原点：所有位置都是相对它左下角算的，一般不用动
        public Image body;                                            // 机身外壳底图（圆角九宫格）
        public Image screen;                                          // 屏幕底色，比机身略亮
        public Image notch;                                           // 顶部刘海
        public Image dock;                                            // 底部托盘
        public Image homeBar;                                         // 托盘下方的横条（Home 指示条）
        public Text statusTime;                                       // 状态栏左侧游戏时间
        public Text statusBattery;                                    // 状态栏右侧电量文字
        public Text readout;                                          // 机身下方的调试读数
        public Image[] dots = new Image[0];                           // 分页圆点
        public Image[] tiles = new Image[0];                          // App 图标（每个就是一个可点的 Button）
        public Text[] glyphs = new Text[0];                           // 图标里的首字母
        public Text[] labels = new Text[0];                           // 图标下方的名称，和 tiles 一一对应
        [HideInInspector] public int launcherAppCount;               // 0 uses all authored slots.
        [HideInInspector] public int[] appDisplayOrder = new int[0];

        public event System.Action<int> AppTapped;    // 点某个 App 时回调，参数是图标序号
        readonly List<KeyValuePair<Button, UnityAction>> launcherBindings = new List<KeyValuePair<Button, UnityAction>>();
        internal bool LauncherVisible { get; set; } = true;
        internal System.Action LayoutTicketSkin { get; set; }

        public bool IsEnlarged { get; private set; }  // 当前是否处于放大状态（只读，用 SetEnlarged 改）

        // The generator writes a 32px border into the shared rounded sprite, so a 1 unit corner is
        // 32 / multiplier wide: one sprite asset serves every radius on screen.
        const float SpriteBorderUnits = 32f;

        [InspectorName("整体下移")]
        [Tooltip("下移主屏幕内的大时钟、应用图标和名称，单位为画布单位。")]
        public float verticalOffset;
        float scale = 1f;

        public static readonly Color32 ThemeInk = new Color32(73, 51, 40, 255);
        public static readonly Color32 ThemeMuted = new Color32(138, 113, 91, 255);
        public static readonly Color32 ThemeCream = new Color32(255, 246, 227, 255);
        public static readonly Color32 ThemePaper = new Color32(243, 228, 199, 255);
        public static readonly Color32 ThemeSun = new Color32(248, 191, 76, 255);
        public static readonly Color32 ThemeWood = new Color32(164, 103, 54, 255);
        public static readonly Color32 ThemeOlive = new Color32(109, 121, 81, 255);

        void OnEnable()
        {
            BindLauncherButtons();
            ResolveClockSunlight();
            ApplyTheme();
            ApplyLayout();
            RefreshClock();
        }

        void OnDisable() { UnbindLauncherButtons(); }

        void OnValidate() { ApplyTheme(); ApplyLayout(); RefreshClock(); }

        public void ApplyTheme()
        {
            if (body != null) body.color = ThemeSun;
            if (screen != null) screen.color = ThemeCream;
            if (notch != null) notch.color = ThemeInk;
            if (homeBar != null) homeBar.color = ThemeInk;
            if (dock != null) dock.color = ThemePaper;
            foreach (var label in new[] { statusTime, statusBattery, launcherTime })
                if (label != null) label.color = ThemeInk;
            if (launcherCaption != null) launcherCaption.color = ThemeOlive;
            if (launcherHint != null) launcherHint.color = ThemeMuted;
            if (readout != null) readout.color = ThemeMuted;
            if (dots != null) for (int i = 0; i < dots.Length; i++)
                if (dots[i] != null) dots[i].color = i == 0 ? ThemeOlive : ThemePaper;
            if (tiles != null) for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == null) continue;
                tiles[i].color = SunShiftPhoneApps.LauncherColor(i);
                var icon = tiles[i].GetComponentInChildren<SunShiftPhoneIcon>(true);
                if (icon != null) icon.color = ThemeInk;
                var button = tiles[i].GetComponent<Button>();
                if (button != null)
                {
                    var colors = button.colors;
                    colors.normalColor = Color.white;
                    colors.highlightedColor = new Color(1f, .94f, .79f);
                    colors.selectedColor = new Color(1f, .9f, .64f);
                    colors.pressedColor = new Color(.86f, .76f, .6f);
                    button.colors = colors;
                }
                if (labels != null && i < labels.Length && labels[i] != null) labels[i].color = ThemeInk;
                if (glyphs != null && i < glyphs.Length && glyphs[i] != null) glyphs[i].color = ThemeInk;
            }
            if (Application.isPlaying)
            {
                var apps = GetComponent<SunShiftPhoneApps>();
                if (apps != null) apps.RefreshLocks();
            }
        }

        void ResolveClockSunlight()
        {
            if (clockSunlight != null) return;
            var game = FindObjectOfType<SunShiftPrototype>();
            if (game != null && game.sunlight != null) clockSunlight = game.sunlight;
            else if (RenderSettings.sun != null) clockSunlight = RenderSettings.sun;
        }

        public System.TimeSpan GameTime
        {
            get
            {
                if (clockSunlight == null) return System.TimeSpan.Zero;
                // Euler angles wrap to 0..360, so negate before wrapping to follow negative Y.
                float degrees = Mathf.Repeat(-clockSunlight.transform.localEulerAngles.y, 360f);
                int seconds = Mathf.FloorToInt(degrees * 240f + .01f) % 86400;
                return System.TimeSpan.FromSeconds(seconds);
            }
        }

        void BindLauncherButtons()
        {
            // Runtime UnityEvent listeners are lost on script reload. OnEnable runs again;
            // Awake does not, and this ExecuteAlways component also awakens in edit mode.
            UnbindLauncherButtons();
            if (!Application.isPlaying || tiles == null) return;
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == null) continue;
                var button = tiles[i].GetComponent<Button>();
                if (button == null) continue;
                int index = i;
                UnityAction callback = () => Tap(index);
                button.onClick.AddListener(callback);
                launcherBindings.Add(new KeyValuePair<Button, UnityAction>(button, callback));
            }
        }

        void UnbindLauncherButtons()
        {
            // Remove only our callbacks; preserve any authored or external listeners.
            foreach (var binding in launcherBindings)
                if (binding.Key != null) binding.Key.onClick.RemoveListener(binding.Value);
            launcherBindings.Clear();
        }

        void Update()
        {
            if (!Application.isPlaying)
            {
                scale = 1f;
                ApplyLayout();
                return;
            }

            if (!SunShiftSceneTransition.IsRunning && !SunShiftPauseMenu.IsPaused && !SunShiftKeySettingsUI.IsOpen &&
                (SunShiftControls.Down(SunShiftAction.Phone) || (!SunShiftControls.Suppressed && Input.GetKeyDown(KeyCode.Home))))
                SetEnlarged(!IsEnlarged);

            float target = IsEnlarged ? Mathf.Max(1f, enlargedScale) : 1f;
            scale = toggleEase > 0f
                ? Mathf.Lerp(scale, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime / Mathf.Max(toggleEase, .001f) * 3f))
                : target;
            if (Mathf.Abs(scale - target) < .0005f) scale = target;

            ApplyLayout();
        }

        void LateUpdate() { RefreshClock(); }

        public void SetEnlarged(bool value) { IsEnlarged = value; }

        public void ApplyLayout()
        {
            if (device == null) return;

            float w = Mathf.Max(120f, phoneSize.x);
            float h = Mathf.Max(180f, phoneSize.y);
            device.sizeDelta = new Vector2(w, h);
            if (LayoutTicketSkin == null) device.anchoredPosition = screenMargin;
            device.localScale = Vector3.one * (Application.isPlaying ? scale : 1f);

            Corner(body, bodyRadius);

            float pad = Mathf.Clamp(bezel, 0f, Mathf.Min(w, h) * .25f);
            float screenW = Mathf.Max(10f, w - pad * 2f);
            float screenH = Mathf.Max(10f, h - pad * 2f);
            Place(screen, pad, pad, screenW, screenH);
            Corner(screen, Mathf.Max(0f, bodyRadius - pad * .6f));

            if (LayoutTicketSkin != null)
            {
                LayoutTicketSkin();
                return;
            }

            float screenTop = pad + screenH;
            float screenBottom = pad;

            // Notch and status bar ride the top edge of the screen.
            if (notch != null)
            {
                notch.gameObject.SetActive(showNotch);
                if (showNotch)
                {
                    float notchW = Mathf.Min(screenW * .21f, 66f);
                    float notchH = 5f;
                    Place(notch, pad + (screenW - notchW) * .5f, screenTop - 10f, notchW, notchH);
                    Corner(notch, notchH * .5f);
                }
            }

            if (statusTime != null && statusBattery != null)
            {
                statusTime.gameObject.SetActive(showStatusBar);
                statusBattery.gameObject.SetActive(showStatusBar);
                if (showStatusBar)
                {
                    float barY = screenTop - statusBarHeight;
                    Place(statusTime, pad + 18f, barY + 2f, screenW * .5f, statusBarHeight - 12f);
                    statusTime.fontSize = Mathf.RoundToInt(Mathf.Clamp(statusBarHeight * .3f, 8f, 16f));
                    Place(statusBattery, pad + screenW * .5f - 18f, barY + 2f, screenW * .5f, statusBarHeight - 12f);
                    statusBattery.fontSize = Mathf.RoundToInt(Mathf.Clamp(statusBarHeight * .3f, 8f, 16f));
                }
            }

            // Dock sits against the bottom edge of the screen.
            bool dockOn = showDock && dockHeight > 0f;
            if (dock != null)
            {
                dock.gameObject.SetActive(dockOn && LauncherVisible);
                if (dockOn)
                {
                    float inset = Mathf.Max(8f, pad * .5f);
                    Place(dock, pad + inset, screenBottom + 10f, screenW - inset * 2f, Mathf.Max(8f, dockHeight - 20f));
                    Corner(dock, Mathf.Min(dockHeight * .32f, 22f));
                }
            }

            if (homeBar != null)
            {
                homeBar.gameObject.SetActive(true);
                if (homeBar.gameObject.activeSelf)
                {
                    float barW = screenW * .34f;
                    Place(homeBar, pad + (screenW - barW) * .5f, screenBottom + 8f, barW, 4f);
                    Corner(homeBar, 2f);
                }
            }

            // Grid area between status bar and dock.
            float dockTop = screenBottom + (dockOn ? dockHeight : 0f);
            float gridLeft = pad + gridPadding;
            float gridRight = w - pad - gridPadding;
            float gridBottom = dockTop + gridPadding;
            float gridTop = screenTop - (showStatusBar ? statusBarHeight : 0f) - gridPadding;
            if (launcherTime != null)
            {
                float headerHeight = Mathf.Min(launcherClockHeight, Mathf.Max(0f, gridTop - gridBottom) * .5f);
                launcherTime.gameObject.SetActive(LauncherVisible);
                Place(launcherTime, gridLeft, gridTop - headerHeight * .72f - verticalOffset, gridRight - gridLeft, headerHeight * .55f);
                launcherTime.fontSize = Mathf.Max(1, launcherTimeFontSize);
                launcherTime.enableAutoSizing = true;
                launcherTime.fontSizeMax = Mathf.Max(1, launcherTimeFontSize);
                launcherTime.fontSizeMin = Mathf.Min(24, launcherTime.fontSizeMax);
                if (launcherCaption != null)
                {
                    launcherCaption.gameObject.SetActive(LauncherVisible);
                    Place(launcherCaption, gridLeft, gridTop - headerHeight + 9f - verticalOffset,
                        gridRight - gridLeft, 32f);
                    launcherCaption.fontSize = 13;
                }
                gridTop -= headerHeight;
            }
            if (launcherHint != null)
            {
                launcherHint.gameObject.SetActive(LauncherVisible);
                Place(launcherHint, gridLeft, screenBottom + 30f, gridRight - gridLeft, 22f);
                launcherHint.fontSize = 11;
            }
            float gridW = gridRight - gridLeft;
            float gridH = gridTop - gridBottom;

            if (gridW > 0f && gridH > 0f) LayoutGrid(gridLeft, gridRight, gridBottom, gridTop, gridW, gridH);

            // Page dots live between the grid and the dock.
            if (dots != null)
            {
                bool dotsOn = showPageDots && dockOn && LauncherVisible;
                float dotY = screenBottom + (dockOn ? dockHeight : 0f) + 2f;
                for (int i = 0; i < dots.Length; i++)
                {
                    if (dots[i] == null) continue;
                    dots[i].gameObject.SetActive(dotsOn);
                    if (!dotsOn) continue;
                    const float d = 6f;
                    const float gap = 10f;
                    float x = pad + screenW * .5f - (dots.Length * gap) * .5f + i * gap;
                    Place(dots[i], x, dotY, d, d);
                    Corner(dots[i], 3f);
                }
            }

            if (readout != null)
            {
                readout.enabled = showDebugReadout;
                if (showDebugReadout)
                {
                    Place(readout, 0f, -20f, Mathf.Max(w, 260f) * 1.2f, 18f);
                    readout.text = string.Format("phone {0:0}x{1:0}  x{2:0.00}  screen {3}x{4}",
                        w, h, Application.isPlaying ? scale : 1f, Screen.width, Screen.height);
                }
            }
        }

        void LayoutGrid(float gridLeft, float gridRight, float gridBottom, float gridTop, float gridW, float gridH)
        {
            if (tiles == null || tiles.Length == 0) return;

            float cellW = (gridW - iconSpacing.x * (columns - 1)) / columns;
            float cellH = (gridH - iconSpacing.y * (rows - 1)) / rows;
            float labelH = showLabels ? labelSize + labelGap : 0f;
            if (launcherAppCount > 8) cellH = Mathf.Min(cellH, cellW + labelH);
            float side = Mathf.Max(8f, Mathf.Min(cellW, Mathf.Max(8f, cellH - labelH)) * Mathf.Clamp(iconFill, .4f, 1f));
            int available = launcherAppCount > 0 ? Mathf.Min(launcherAppCount, tiles.Length) : tiles.Length;
            int visible = Mathf.Min(available, columns * rows);

            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == null) continue;
                bool on = LauncherVisible && i < visible;
                tiles[i].gameObject.SetActive(on);
                if (glyphs != null && i < glyphs.Length && glyphs[i] != null) glyphs[i].enabled = on;
                if (labels != null && i < labels.Length && labels[i] != null) labels[i].gameObject.SetActive(on && showLabels);
                if (!on) continue;

                int slot = appDisplayOrder != null ? System.Array.IndexOf(appDisplayOrder, i) : -1;
                if (slot < 0) slot = i;
                int col = slot % columns;
                int row = slot / columns;
                float cellX = gridLeft + col * (cellW + iconSpacing.x);
                float cellY = gridTop - cellH - row * (cellH + iconSpacing.y) - verticalOffset;
                float blockH = side + labelH;
                float blockY = cellY + Mathf.Max(0f, (cellH - blockH) * .5f);

                Place(tiles[i], cellX + (cellW - side) * .5f, blockY + labelH, side, side);
                Corner(tiles[i], Mathf.Clamp(iconRadius, 0f, side * .5f));

                if (glyphs != null && i < glyphs.Length && glyphs[i] != null)
                    glyphs[i].fontSize = Mathf.RoundToInt(Mathf.Clamp(side * .42f, 8f, 44f));

                if (labels != null && i < labels.Length && labels[i] != null && showLabels)
                {
                    labels[i].fontSize = labelSize;
                    Place(labels[i], cellX, blockY, cellW, labelH);
                }
            }
        }

        void RefreshClock()
        {
            string time = GameTime.ToString(@"hh\:mm");
            if (statusTime != null && statusTime.gameObject.activeSelf)
                statusTime.text = time;
            if (launcherTime != null) launcherTime.text = time;
        }

        void Tap(int index)
        {
            var handler = AppTapped;
            if (handler != null) handler(index);
        }

        static void Corner(Image image, float radius)
        {
            if (image == null) return;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = SpriteBorderUnits / Mathf.Max(1f, radius);
        }

        static void Place(Graphic graphic, float x, float y, float width, float height)
        {
            if (graphic == null) return;
            var rt = graphic.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }
    }
}

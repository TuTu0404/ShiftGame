using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SunShift
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SunShiftPhoneUI))]
    public sealed class SunShiftPhoneApps : MonoBehaviour
    {
        public static readonly string[] LauncherLabels =
            { "Clock", "Settings", "Weather", "WeChat", "Map", "Camera", "Meituan", "Photos", "Fitness", "Satellite" };

        static readonly string[] AppNames =
            { "时钟", "设置", "天气", "微信", "地图", "相机", "美团", "相册", "健身", "卫星电话" };

        static readonly Color32[] IconColors =
        {
            new Color32(49, 58, 81, 255), new Color32(101, 112, 137, 255),
            new Color32(40, 119, 224, 255), new Color32(19, 144, 84, 255),
            new Color32(58, 88, 216, 255), new Color32(62, 70, 90, 255),
            new Color32(240, 180, 25, 255), new Color32(177, 68, 133, 255),
            new Color32(224, 89, 56, 255), new Color32(65, 134, 151, 255)
        };

        static readonly string[] Districts = { "南城区", "河岸", "北城区" };
        static readonly string[] Temperatures = { "23°", "20°", "25°" };
        static readonly string[] Forecasts =
        {
            "多云  ·  最高 26°  最低 18°\n\n上午 22°    下午 26°    傍晚 20°",
            "小雨  ·  最高 22°  最低 16°\n\n上午 19°    下午 22°    傍晚 18°",
            "晴  ·  最高 28°  最低 19°\n\n上午 23°    下午 28°    傍晚 22°"
        };
        static readonly string[] Contacts = { "林小雨", "周晨" };
        static readonly string[] Messages =
            { "今天下班后去河岸走走？听说那边的步道开放了。", "我到街口的便利店了，需要我帮你带点什么吗？" };
        static readonly string[] Replies = { "好，待会儿见！", "我晚点回复你。" };
        static readonly string[] Articles = { "城市生活指南", "河岸步道公告", "公交换乘提示" };
        static readonly string[] Domains = { "city.local/guide", "city.local/river", "city.local/transit" };
        static readonly string[] ArticleBodies =
        {
            "从南城广场出发，沿主街向北可到公交站。河岸一带商铺较多，适合步行探索。",
            "河岸步道已经开放。傍晚照明开启后，入口在桥下与沿街广场两处。",
            "主街站点可换乘往北城区方向的公交。过街时请使用路口的人行横道。"
        };
        static readonly string[] Meals = { "街角食堂 · 照烧鸡饭", "河岸面馆 · 红烧牛肉面", "早班咖啡 · 拿铁套餐" };
        static readonly int[] Prices = { 26, 24, 22 };

        const float Width = 280;
        const float Height = 522;
        const float Inset = 18;
        const float ContentWidth = Width - Inset * 2;
        const int MaxPhotos = 8;
        const string Preferences = "SunShift.Phone.";

        readonly List<Texture2D> photos = new List<Texture2D>();
        readonly int[] replies = { -1, -1 };
        SunShiftPhoneUI phone;
        RectTransform page;
        Font font;
        Font ownedFont;
        Color launcherColor;
        SunShiftPhoneApp current;
        Action back;
        Text clock;
        Text stopwatch;
        Text cameraStatus;
        float stopwatchStart;
        float stopwatchTotal;
        bool stopwatchRunning;
        bool lightMode;
        int district;
        int mealOrder = -1;
        RenderTexture viewfinder;
        Camera previewCamera;
        float nextPreview;
        bool hasPreview;
        [Serializable]
        public class DeliveryTask
        {
            public string title = "配送订单";
            [InspectorName("取餐 Box")] public Transform pickup;
            [InspectorName("送达 Box")] public Transform destination;
            [Min(0)] public int reward = 20;
        }
        [Header("配送任务")]
        [InspectorName("玩家（留空自动寻找）")] public Transform deliveryPlayer;
        [InspectorName("订单列表")] public DeliveryTask[] deliveryTasks = new DeliveryTask[0];
        [Min(.1f)] public float interactionDistance = 3f;
        public UnityEngine.Events.UnityEvent<int> PaymentReceived;
        int taskIndex;
        int deliveryStage;
        Text mapInfo;
        SunShiftMapGraphic cityMap;
        Image notificationIconBackground;
        SunShiftPhoneIcon notificationIcon;
        readonly Dictionary<GameObject, bool> markerStates = new Dictionary<GameObject, bool>();
        Text notification;
        float notificationUntil;
        float notificationStarted;
        CanvasGroup notificationGroup;
        Image orderBadge;
        bool pendingOrderNotice;
        [Header("应用解锁")]
        [InspectorName("健身已解锁")] public bool fitnessUnlocked;
        [InspectorName("卫星电话已解锁")] public bool satelliteUnlocked;
        [InspectorName("天气已解锁")] public bool weatherUnlocked;
        [InspectorName("卫星电话快捷键")] public KeyCode satelliteKey = KeyCode.T;
        [InspectorName("显示解锁测试面板")] public bool showUnlockDebug = true;
        SunShiftPrototype abilityPlayer;

        public bool IsAppUnlocked(SunShiftPhoneApp app) => app == SunShiftPhoneApp.Fitness ? fitnessUnlocked
            : app == SunShiftPhoneApp.Satellite ? satelliteUnlocked
            : app != SunShiftPhoneApp.Weather || weatherUnlocked;

        public void UnlockApp(SunShiftPhoneApp app) => SetAppUnlocked(app, true);
        public void UnlockAppByIndex(int index) => UnlockApp((SunShiftPhoneApp)index);
        public void UnlockFitness() => UnlockApp(SunShiftPhoneApp.Fitness);
        public void UnlockSatellite() => UnlockApp(SunShiftPhoneApp.Satellite);
        public void UnlockWeather() => UnlockApp(SunShiftPhoneApp.Weather);

        public void SetAppUnlocked(SunShiftPhoneApp app, bool unlocked)
        {
            switch (app)
            {
                case SunShiftPhoneApp.Fitness: fitnessUnlocked = unlocked; break;
                case SunShiftPhoneApp.Satellite: satelliteUnlocked = unlocked; break;
                case SunShiftPhoneApp.Weather: weatherUnlocked = unlocked; break;
                default: return;
            }
            RefreshLocks();
        }

        void OnGUI()
        {
            if (!Application.isPlaying || !showUnlockDebug || !(Application.isEditor || Debug.isDebugBuild)) return;
            var style = new GUIStyle(GUI.skin.button) { font = font, fontSize = 16 };
            var title = new GUIStyle(GUI.skin.label) { font = font, fontSize = 16 };
            GUILayout.BeginArea(new Rect(Mathf.Max(0, Screen.width - 280), 20, 260, 245), GUI.skin.box);
            GUILayout.Label("应用解锁测试  ·  F8 隐藏", title);
            foreach (var app in new[] { SunShiftPhoneApp.Fitness, SunShiftPhoneApp.Weather, SunShiftPhoneApp.Satellite })
            {
                bool unlocked = IsAppUnlocked(app);
                if (GUILayout.Button(AppNames[(int)app] + (unlocked ? "  已解锁 → 上锁" : "  已上锁 → 解锁"), style, GUILayout.Height(38)))
                    SetAppUnlocked(app, !unlocked);
            }
            if (GUILayout.Button("全部恢复上锁", style, GUILayout.Height(34)))
            {
                SetAppUnlocked(SunShiftPhoneApp.Fitness, false);
                SetAppUnlocked(SunShiftPhoneApp.Weather, false);
                SetAppUnlocked(SunShiftPhoneApp.Satellite, false);
            }
            GUILayout.EndArea();
        }

        public void RefreshLocks()
        {
            if (phone == null) phone = GetComponent<SunShiftPhoneUI>();
            for (int i = 0; i < Mathf.Min(phone.tiles.Length, AppNames.Length); i++)
            {
                bool unlocked = IsAppUnlocked((SunShiftPhoneApp)i);
                if (phone.tiles[i] != null)
                {
                    phone.tiles[i].color = unlocked ? LauncherColor(i) : new Color32(77, 81, 91, 255);
                    var icon = phone.tiles[i].GetComponentInChildren<SunShiftPhoneIcon>(true);
                    if (icon != null)
                    {
                        icon.SetApp((SunShiftPhoneApp)i);
                        icon.SetLocked(!unlocked);
                        icon.color = unlocked ? (i == 6 ? new Color32(45, 36, 23, 255) : Color.white)
                            : new Color32(222, 225, 233, 255);
                    }
                }
                if (i < phone.labels.Length && phone.labels[i] != null)
                {
                    phone.labels[i].text = (Application.isPlaying ? AppNames[i] : LauncherLabels[i]) + (unlocked ? "" : " · 锁");
                    phone.labels[i].color = unlocked ? Color.white : new Color32(150, 154, 163, 255);
                }
            }
        }

        public bool UseSatellite()
        {
            if (!satelliteUnlocked || phone.clockSunlight == null) return false;
            var sun = phone.clockSunlight.transform;
            var angles = sun.localEulerAngles;
            sun.localRotation = Quaternion.Euler(angles.x, angles.y + 180, angles.z);
            if (abilityPlayer == null) abilityPlayer = FindObjectOfType<SunShiftPrototype>();
            if (abilityPlayer != null && abilityPlayer.sunlight == phone.clockSunlight)
            {
                Vector3 direction = sun.forward;
                abilityPlayer.sunAngle = Mathf.Repeat(Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg, 360);
            }
            return true;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8)) showUnlockDebug = !showUnlockDebug;
            RefreshLocks();
            if (abilityPlayer == null) abilityPlayer = FindObjectOfType<SunShiftPrototype>();
            if (fitnessUnlocked && abilityPlayer != null && Input.GetKeyDown(KeyCode.Space)) abilityPlayer.TryRoll();
            if (Input.GetKeyDown(satelliteKey)) UseSatellite();
        }


        bool HasAvailableOrder => deliveryStage == 0 && ActiveDelivery != null &&
            ActiveDelivery.pickup != null && ActiveDelivery.destination != null;

        void SetOrderBadge(bool visible)
        {
            if (orderBadge == null && visible && phone.tiles.Length > 6)
            {
                var rect = Rect(phone.tiles[6].transform, "New Order Dot", 0, 0, 12, 12);
                rect.anchorMin = rect.anchorMax = Vector2.one;
                rect.pivot = Vector2.one * .5f;
                rect.anchoredPosition = new Vector2(-2, -2);
                orderBadge = AddPanel(rect, new Color32(245, 60, 73, 255), false, 6);
            }
            if (orderBadge != null) orderBadge.gameObject.SetActive(visible);
        }
        DeliveryTask ActiveDelivery => deliveryTasks != null && deliveryTasks.Length > 0
            ? deliveryTasks[taskIndex % deliveryTasks.Length] : null;

        public void ShowNotification(string message) => ShowAppNotification(message, SunShiftPhoneApp.Food);

        public void ShowAppNotification(string message, SunShiftPhoneApp source)
        {
            if (phone == null) phone = GetComponent<SunShiftPhoneUI>();
            if (notification == null)
            {
                var rect = Rect(phone.device, "Notification", 20, 45, 280, 65);
                notificationGroup = rect.gameObject.AddComponent<CanvasGroup>();
                notificationGroup.blocksRaycasts = false;
                AddPanel(rect, new Color32(35, 49, 70, 255), false, 12);
                var iconRect = Rect(rect, "App Icon", 12, 15, 35, 35);
                notificationIconBackground = AddPanel(iconRect, Color.white, false, 9);
                var glyph = Rect(iconRect, "Glyph", 4, 4, 27, 27);
                notificationIcon = glyph.gameObject.AddComponent<SunShiftPhoneIcon>();
                notificationIcon.raycastTarget = false;
                notification = Rect(rect, "Message", 58, 5, 210, 55).gameObject.AddComponent<Text>();
                notification.font = font;
                notification.fontSize = 17;
                notification.color = Color.white;
                notification.alignment = TextAnchor.MiddleCenter;
                notification.raycastTarget = false;
            }
            notificationIcon.SetApp(source);
            notificationIcon.color = source == SunShiftPhoneApp.Food ? new Color32(45, 36, 23, 255) : Color.white;
            notificationIconBackground.color = LauncherColor((int)source);
            notification.text = message;
            notification.transform.parent.gameObject.SetActive(true);
            notification.transform.parent.SetAsLastSibling();
            notificationUntil = Time.unscaledTime + 4;
            notificationStarted = Time.unscaledTime;
            notificationGroup.alpha = 0;
            ((RectTransform)notification.transform.parent).anchoredPosition = new Vector2(20, 70);
        }

        public void ShowNewOrderNotification()
        {
            SetOrderBadge(true);
            ShowNotification("你有新的订单");
        }
        public void ShowPaymentNotification(int amount) => ShowAppNotification($"绿信收款到账 {amount} 元", SunShiftPhoneApp.Chat);

        void ShowDelivery()
        {
            BeginPage("配送任务");
            var task = ActiveDelivery;
            if (task == null)
            {
                Label("请在 Inspector 配置配送任务", Inset, 120, ContentWidth, 90, 17, Ink);
                return;
            }
            Label(task.title, Inset, 116, ContentWidth, 40, 21, Ink);
            Label($"取餐：{(task.pickup ? task.pickup.name : "待设置")}\n送达：{(task.destination ? task.destination.name : "待设置")}\n报酬：{task.reward} 元",
                Inset, 164, ContentWidth, 115, 17, Ink);
            if (deliveryStage == 0)
                Control("接单", Inset, 310, ContentWidth, 48, () =>
                {
                    if (task.pickup == null || task.destination == null)
                    { ShowNotification("请先设置取餐 Box 和送达 Box"); return; }
                    deliveryStage = 1;
                    UpdateDeliveryMarkers();
                    ShowNotification("已接单，请进入取餐 Box");
                    ShowDelivery();
                }, true);
            else
            {
                Label(deliveryStage == 1 ? "进入取餐 Box 自动取餐" : "进入送达 Box 自动完成", Inset, 290, ContentWidth, 42, 17, Ink);
                Control("查看地图", Inset, 345, ContentWidth, 44, () => OpenApp((int)SunShiftPhoneApp.Browser), true);
            }
        }

        Transform DeliveryTarget => deliveryStage == 0 || ActiveDelivery == null ? null
            : deliveryStage == 1 ? ActiveDelivery.pickup : ActiveDelivery.destination;

        void UpdateDeliveryMarkers()
        {
            if (deliveryTasks == null) return;
            foreach (var task in deliveryTasks)
            {
                if (task == null) continue;
                SetMarker(task.pickup);
                SetMarker(task.destination);
            }
        }

        void SetMarker(Transform marker)
        {
            if (marker == null || marker == transform || transform.IsChildOf(marker)) return;
            if (!markerStates.ContainsKey(marker.gameObject)) markerStates.Add(marker.gameObject, marker.gameObject.activeSelf);
            marker.gameObject.SetActive(marker == DeliveryTarget);
        }

        void UpdateDeliveryProgress()
        {
            if (deliveryPlayer == null)
            {
                var game = FindObjectOfType<SunShiftPrototype>();
                if (game != null) deliveryPlayer = game.actor;
            }
            var target = DeliveryTarget;
            if (target == null || deliveryPlayer == null) return;
            var box = target.GetComponent<BoxCollider>();
            bool arrived;
            if (box != null)
            {
                var bounds = box.bounds;
                bounds.Expand(.3f);
                arrived = target.gameObject.activeInHierarchy && bounds.Contains(deliveryPlayer.position);
            }
            else arrived = Vector3.Distance(deliveryPlayer.position, target.position) <= interactionDistance;
            if (!arrived) return;
            if (deliveryStage == 1)
            {
                deliveryStage = 2;
                ShowNotification("已取餐，请前往送达 Box");
            }
            else
            {
                int reward = ActiveDelivery.reward;
                deliveryStage = 0;
                taskIndex = (taskIndex + 1) % deliveryTasks.Length;
                PaymentReceived?.Invoke(reward);
                ShowPaymentNotification(reward);
            }
            UpdateDeliveryMarkers();
            pendingOrderNotice = HasAvailableOrder;
            if (page != null && current == SunShiftPhoneApp.Food) ShowDelivery();
        }

        void ShowMap()
        {
            BeginPage("城市地图");
            var viewport = Rect(page, "Map Viewport", Inset, 113, ContentWidth, 250);
            viewport.gameObject.AddComponent<RectMask2D>();
            var mapRect = Rect(viewport, "City Map", 0, 0, ContentWidth, 250);
            cityMap = mapRect.gameObject.AddComponent<SunShiftMapGraphic>();
            cityMap.raycastTarget = false;
            cityMap.ReadCity();
            Label("N ↑", 222, 121, 35, 28, 14, new Color32(45, 70, 89, 255), TextAnchor.MiddleCenter);
            mapInfo = Label("", Inset, 375, ContentWidth, 65, 16, Ink, TextAnchor.MiddleLeft);
            RefreshMap();
        }

        void RefreshMap()
        {
            if (mapInfo == null || cityMap == null) return;
            var target = DeliveryTarget;
            cityMap.SetLocation(deliveryPlayer, target);
            if (target == null || deliveryPlayer == null)
            {
                mapInfo.text = "我的位置 · 城市地图\n蓝色为当前位置  /  北向上";
                return;
            }
            Vector3 delta = target.position - deliveryPlayer.position;
            delta.y = 0;
            float bearing = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            string[] directions = { "北", "东北", "东", "东南", "南", "西南", "西", "西北" };
            int index = Mathf.RoundToInt(Mathf.Repeat(bearing, 360) / 45) % 8;
            mapInfo.text = $"{(deliveryStage == 1 ? "取餐" : "送达")} · {target.name}\n{directions[index]}  ·  直线 {delta.magnitude:0.0} 米";
        }

        Color Paper => lightMode ? new Color32(238, 244, 251, 255) : new Color32(18, 24, 38, 255);
        Color Card => lightMode ? Color.white : new Color32(30, 40, 59, 255);
        Color Ink => lightMode ? new Color32(25, 38, 59, 255) : new Color32(245, 248, 255, 255);
        Color Muted => lightMode ? new Color32(76, 94, 122, 255) : new Color32(169, 184, 211, 255);
        Color Accent => lightMode ? new Color32(38, 83, 194, 255) : new Color32(57, 99, 217, 255);

        public static Color LauncherColor(int index) => IconColors[index];

        void OnEnable()
        {
            phone = GetComponent<SunShiftPhoneUI>();
            launcherColor = phone.screen != null ? phone.screen.color : Color.clear;
            lightMode = PlayerPrefs.GetInt(Preferences + "Light", 0) != 0;
            ownedFont = Font.CreateDynamicFontFromOSFont(new[]
            {
                "Microsoft YaHei", "PingFang SC", "Noto Sans SC", "Noto Sans CJK SC", "Droid Sans Fallback"
            }, 28);
            font = ownedFont != null ? ownedFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < Mathf.Min(phone.labels.Length, AppNames.Length); i++)
            {
                var label = phone.labels[i];
                if (label == null) continue;
                label.font = font;
                label.text = AppNames[i];
            }
            ApplyPreferences();
            RefreshLocks();
            phone.AppTapped += OpenApp;
            UpdateDeliveryMarkers();
            pendingOrderNotice = HasAvailableOrder;
        }

        void OnDisable()
        {
            foreach (var marker in markerStates)
                if (marker.Key != null) marker.Key.SetActive(marker.Value);
            markerStates.Clear();
            if (notification != null) Destroy(notification.transform.parent.gameObject);
            if (orderBadge != null) Destroy(orderBadge.gameObject);
            phone.AppTapped -= OpenApp;
            if (phone.screen != null) phone.screen.color = launcherColor;
            ClosePage();
            for (int i = 0; i < Mathf.Min(phone.labels.Length, LauncherLabels.Length); i++)
            {
                var label = phone.labels[i];
                if (label == null) continue;
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.text = LauncherLabels[i];
            }
            if (ownedFont != null) Destroy(ownedFont);
        }

        void OnDestroy()
        {
            foreach (var photo in photos) Destroy(photo);
        }

        void LateUpdate()
        {
            UpdateDeliveryProgress();
            RefreshMap();
            if (pendingOrderNotice && page == null && Time.unscaledTime >= notificationUntil)
            {
                pendingOrderNotice = false;
                if (HasAvailableOrder) ShowNewOrderNotification();
            }
            if (notification != null)
            {
                notification.transform.parent.gameObject.SetActive(Time.unscaledTime < notificationUntil);
                notification.transform.parent.SetAsLastSibling();
                float enter = Mathf.Clamp01((Time.unscaledTime - notificationStarted) / .32f);
                float ease = 1 - Mathf.Pow(1 - enter, 3);
                float exit = Mathf.Clamp01((notificationUntil - Time.unscaledTime) / .22f);
                notificationGroup.alpha = ease * exit;
                ((RectTransform)notification.transform.parent).anchoredPosition =
                    new Vector2(20, Mathf.Lerp(70, -45, ease) + (1 - exit) * 25);
            }
            if (page == null) return;
            FitPage();
            if (clock != null)
            {
                clock.text = phone.GameTime.ToString(@"hh\:mm\:ss");
            }
            if (stopwatch != null)
            {
                float elapsed = stopwatchTotal + (stopwatchRunning ? Time.unscaledTime - stopwatchStart : 0);
                stopwatch.text = TimeSpan.FromSeconds(elapsed).ToString(elapsed < 3600 ? @"mm\:ss\.ff" : @"hh\:mm\:ss");
            }
            if (current == SunShiftPhoneApp.Camera && Time.unscaledTime >= nextPreview)
            {
                nextPreview = Time.unscaledTime + .2f;
                RefreshViewfinder();
            }
        }

        void ApplyPreferences()
        {
            if (phone.screen != null)
                phone.screen.color = lightMode ? new Color32(47, 69, 112, 255) : launcherColor;
        }

        void OpenApp(int index)
        {
            if (!isActiveAndEnabled || phone.device == null || index < 0 || index >= AppNames.Length) return;
            if (!IsAppUnlocked((SunShiftPhoneApp)index))
            { ShowAppNotification("应用尚未解锁", (SunShiftPhoneApp)index); return; }
            current = (SunShiftPhoneApp)index;
            switch (current)
            {
                case SunShiftPhoneApp.Fitness:
                    BeginPage("翻滚训练");
                    Label("按空格向当前朝向翻滚", Inset, 140, ContentWidth, 95, 20, Ink, TextAnchor.MiddleCenter);
                    break;
                case SunShiftPhoneApp.Satellite:
                    BeginPage("卫星连接");
                    Label($"按 {satelliteKey} 切换太阳方向", Inset, 140, ContentWidth, 95, 20, Ink, TextAnchor.MiddleCenter);
                    Control("切换太阳方向", Inset, 270, ContentWidth, 48, () => UseSatellite(), true);
                    break;
                case SunShiftPhoneApp.Clock: ShowClock(); break;
                case SunShiftPhoneApp.Settings: ShowSettings(); break;
                case SunShiftPhoneApp.Weather: ShowWeather(); break;
                case SunShiftPhoneApp.Chat: ShowChatList(); break;
                case SunShiftPhoneApp.Browser: ShowMap(); break;
                case SunShiftPhoneApp.Camera: ShowCamera(); break;
                case SunShiftPhoneApp.Food:
                    pendingOrderNotice = false;
                    SetOrderBadge(false);
                    ShowDelivery();
                    break;
                case SunShiftPhoneApp.Photos: ShowPhotos(photos.Count - 1); break;
            }
        }

        void ShowClock()
        {
            BeginPage("游戏时间");
            Panel(Inset, 118, ContentWidth, 107, Card);
            clock = Label("", Inset, 125, ContentWidth, 67, 35, Ink, TextAnchor.MiddleCenter);
            Label("24 小时制", Inset, 186, ContentWidth, 28, 15, Muted, TextAnchor.MiddleCenter);
            Label("秒表", Inset, 253, ContentWidth, 26, 18, Ink);
            stopwatch = Label("", Inset, 278, ContentWidth, 60, 35, Ink, TextAnchor.MiddleCenter);
            Control(stopwatchRunning ? "暂停" : "开始", Inset, 351, 116, 42, () =>
            {
                if (stopwatchRunning) stopwatchTotal += Time.unscaledTime - stopwatchStart;
                else stopwatchStart = Time.unscaledTime;
                stopwatchRunning = !stopwatchRunning;
                ShowClock();
            }, true);
            Control("重置", 146, 351, 116, 42, () =>
            {
                stopwatchTotal = 0;
                stopwatchStart = Time.unscaledTime;
                ShowClock();
            });
        }

        void ShowSettings()
        {
            BeginPage("显示与时间");
            Control(lightMode ? "主题  ·  浅色" : "主题  ·  深色", Inset, 118, ContentWidth, 48, () =>
            {
                lightMode = !lightMode;
                PlayerPrefs.SetInt(Preferences + "Light", lightMode ? 1 : 0);
                PlayerPrefs.Save();
                ApplyPreferences();
                ShowSettings();
            });
            Label("时间格式  ·  24 小时", Inset + 10, 178, ContentWidth - 20, 48, 16, Ink);
            Control("切换手机大小", Inset, 238, ContentWidth, 48, () => phone.SetEnlarged(!phone.IsEnlarged));
        }

        void ShowWeather()
        {
            BeginPage("城市预报  ·  模拟天气");
            Panel(Inset, 117, ContentWidth, 220,
                lightMode ? new Color32(31, 97, 186, 255) : new Color32(33, 76, 146, 255));
            Label(Districts[district], 34, 131, 212, 30, 20, Color.white);
            Label(Temperatures[district], 34, 161, 212, 73, 56, Color.white);
            Label(Forecasts[district], 34, 236, 212, 78, 14, Color.white, TextAnchor.UpperLeft);
            for (int i = 0; i < Districts.Length; i++)
            {
                int index = i;
                Control(Districts[i], Inset + i * 84, 353, 76, 40, () =>
                {
                    district = index;
                    ShowWeather();
                }, i == district);
            }
        }

        void ShowChatList()
        {
            BeginPage("游戏内会话");
            for (int i = 0; i < Contacts.Length; i++)
            {
                int contact = i;
                string preview = replies[i] < 0 ? Messages[i].Substring(0, 11) + "…" : Replies[replies[i]];
                Row(Contacts[i], preview, 118 + i * 70, () => ShowConversation(contact));
            }
        }

        void ShowConversation(int contact)
        {
            BeginPage(Contacts[contact], ShowChatList);
            Panel(Inset, 117, 222, 75, Card);
            Label(Messages[contact], 30, 124, 196, 60, 16, Ink);
            if (replies[contact] >= 0)
            {
                Panel(55, 206, 207, 48, Accent);
                Label(Replies[replies[contact]], 67, 206, 183, 48, 16, Color.white);
            }
            else
            {
                for (int i = 0; i < Replies.Length; i++)
                {
                    int reply = i;
                    Control(Replies[i], Inset, 340 + i * 52, ContentWidth, 42, () =>
                    {
                        replies[contact] = reply;
                        ShowConversation(contact);
                    }, i == 0);
                }
            }
        }

        void ShowBookmarks()
        {
            BeginPage("城市内网  ·  书签");
            for (int i = 0; i < Articles.Length; i++)
            {
                int index = i;
                Row(Articles[i], Domains[i], 118 + i * 70, () => ShowArticle(index));
            }
        }

        void ShowArticle(int index)
        {
            BeginPage(Domains[index], ShowBookmarks);
            Panel(Inset, 118, ContentWidth, 190, Card);
            Label(Articles[index], 32, 132, 216, 36, 21, Ink);
            Label(ArticleBodies[index], 32, 183, 216, 102, 16, Ink, TextAnchor.UpperLeft);
        }

        void ShowMeals()
        {
            BeginPage("附近商家  ·  模拟点餐");
            for (int i = 0; i < Meals.Length; i++)
            {
                int item = i;
                Row(Meals[i], $"¥{Prices[i]}  ·  查看菜单", 118 + i * 70, () => ShowMeal(item));
            }
            if (mealOrder >= 0)
                Row("本局订单", Meals[mealOrder], 347, ShowOrder);
        }

        void ShowMeal(int index)
        {
            BeginPage("确认模拟订单", ShowMeals);
            Panel(Inset, 118, ContentWidth, 120, Card);
            Label(Meals[index], 32, 130, 216, 40, 19, Ink);
            Label($"1 份   ¥{Prices[index]}", 32, 174, 216, 38, 16, Muted);
            Control("提交模拟订单", Inset, 255, ContentWidth, 44, () =>
            {
                mealOrder = index;
                ShowOrder();
            }, true);
        }

        void ShowOrder()
        {
            BeginPage("本局订单", ShowMeals);
            Panel(Inset, 118, ContentWidth, 127, Card);
            Label("模拟订单已提交", 32, 133, 216, 36, 20, Ink);
            Label(Meals[mealOrder] + $"\n¥{Prices[mealOrder]}", 32, 173, 216, 57, 16, Muted);
        }

        void ShowCamera()
        {
            BeginPage("游戏场景取景");
            viewfinder = new RenderTexture(512, 384, 24) { name = "Phone Viewfinder" };
            Preview(viewfinder, 122);
            cameraStatus = Label("", Inset, 315, ContentWidth, 30, 15, Muted, TextAnchor.MiddleCenter);
            Control("拍照", Inset, 350, ContentWidth, 46, TakePhoto, true);
            Control("查看相册", Inset, 408, ContentWidth, 38, () => OpenApp((int)SunShiftPhoneApp.Photos));
            nextPreview = 0;
        }

        void RefreshViewfinder()
        {
            var source = Camera.main;
            if (source == null)
            {
                hasPreview = false;
                cameraStatus.text = "找不到主摄像机";
                return;
            }
            if (previewCamera == null)
            {
                var go = new GameObject("Phone Capture Camera") { hideFlags = HideFlags.HideAndDontSave };
                previewCamera = go.AddComponent<Camera>();
                previewCamera.enabled = false;
            }
            previewCamera.CopyFrom(source);
            previewCamera.enabled = false;
            previewCamera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            previewCamera.rect = new Rect(0, 0, 1, 1);
            previewCamera.targetTexture = viewfinder;
            previewCamera.aspect = (float)viewfinder.width / viewfinder.height;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = viewfinder };
            if (RenderPipeline.SupportsRenderRequest(previewCamera, request))
                RenderPipeline.SubmitRenderRequest(previewCamera, request);
            else if (GraphicsSettings.currentRenderPipeline == null)
                previewCamera.Render();
            else
            {
                hasPreview = false;
                cameraStatus.text = "当前渲染管线无法取景";
                return;
            }
            hasPreview = true;
        }

        void TakePhoto()
        {
            if (!hasPreview) return;
            var previous = RenderTexture.active;
            var photo = new Texture2D(viewfinder.width, viewfinder.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = viewfinder;
                photo.ReadPixels(new Rect(0, 0, viewfinder.width, viewfinder.height), 0, 0);
                photo.Apply(false, true);
            }
            finally
            {
                RenderTexture.active = previous;
            }
            if (photos.Count == MaxPhotos)
            {
                Destroy(photos[0]);
                photos.RemoveAt(0);
            }
            photos.Add(photo);
            cameraStatus.text = $"已保存  ·  本局相册 {photos.Count}/{MaxPhotos}";
        }

        void ShowPhotos(int index)
        {
            BeginPage("本局照片");
            if (photos.Count == 0)
            {
                Label("相册是空的", Inset, 158, ContentWidth, 45, 21, Ink, TextAnchor.MiddleCenter);
                Control("打开相机", Inset, 220, ContentWidth, 44, () => OpenApp((int)SunShiftPhoneApp.Camera), true);
                return;
            }
            Preview(photos[index], 122);
            Label($"{index + 1} / {photos.Count}", Inset, 315, ContentWidth, 30, 15, Muted, TextAnchor.MiddleCenter);
            Control("上一张", Inset, 355, 116, 44, () => ShowPhotos(index - 1)).interactable = index > 0;
            Control("下一张", 146, 355, 116, 44, () => ShowPhotos(index + 1)).interactable = index < photos.Count - 1;
        }

        void BeginPage(string subtitle, Action previousPage = null)
        {
            ClosePage();
            back = previousPage;
            page = Rect(phone.device, "Phone App Page", 0, 0, Width, Height);
            page.anchorMin = page.anchorMax = Vector2.zero;
            page.SetAsLastSibling();
            phone.LauncherVisible = false;
            AddPanel(page, Paper, true, 15);
            if (back != null) Control("‹", 14, 18, 34, 37, () => back?.Invoke());
            float titleLeft = back != null ? 57 : Inset;
            Label(AppNames[(int)current], titleLeft, 17, 185, 42, 27, Ink);
            Label(subtitle, Inset, 68, ContentWidth, 29, 14, Muted);
            Control("主屏幕", 82, 466, 116, 40, ClosePage);
            FitPage();
        }

        void ClosePage()
        {
            if (page != null)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
                page = null;
            }
            back = null;
            clock = stopwatch = cameraStatus = mapInfo = null;
            cityMap = null;
            phone.LauncherVisible = true;
            ReleaseCamera();
        }

        void ReleaseCamera()
        {
            if (previewCamera != null) Destroy(previewCamera.gameObject);
            if (viewfinder != null) Destroy(viewfinder);
            previewCamera = null;
            viewfinder = null;
            hasPreview = false;
        }

        void FitPage()
        {
            if (phone.screen == null) return;
            var screen = phone.screen.rectTransform;
            float top = phone.showStatusBar ? phone.statusBarHeight + 3 :
                phone.showNotch && phone.notch != null ? phone.notch.rectTransform.rect.height * .5f + 6 : 8;
            float availableHeight = Mathf.Max(0, screen.rect.height - top - 13);
            float scale = Mathf.Max(0, Mathf.Min((screen.rect.width - 12) / Width, availableHeight / Height));
            float x = screen.anchoredPosition.x + (screen.rect.width - Width * scale) * .5f;
            float y = screen.anchoredPosition.y + screen.rect.height - top;
            page.anchoredPosition = new Vector2(x, y);
            page.localScale = Vector3.one * scale;
        }

        void Row(string title, string detail, float y, Action click)
        {
            Button button = Control("", Inset, y, ContentWidth, 60, click);
            Label(title, 31, y + 6, 200, 28, 16, Ink);
            Label(detail, 31, y + 32, 200, 19, 13, Muted);
            Label("›", 232, y, 22, 60, 23, Muted, TextAnchor.MiddleCenter);
            button.gameObject.name = title;
        }

        void Preview(Texture texture, float y)
        {
            var rect = Rect(page, "Preview", Inset, y, ContentWidth, ContentWidth * .75f);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }

        Button Control(string content, float x, float y, float width, float height, Action click, bool primary = false)
        {
            var rect = Rect(page, content, x, y, width, height);
            var image = AddPanel(rect, primary ? Accent : Card, true, 9);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(.86f, .9f, 1);
            colors.pressedColor = new Color(.73f, .8f, .94f);
            button.colors = colors;
            button.onClick.AddListener(() => click());
            if (content.Length > 0)
                Label(content, x + 5, y, width - 10, height, 16, primary ? Color.white : Ink, TextAnchor.MiddleCenter);
            return button;
        }

        void Panel(float x, float y, float width, float height, Color color)
        {
            AddPanel(Rect(page, "Card", x, y, width, height), color, false, 12);
        }

        Image AddPanel(RectTransform rect, Color color, bool raycast, float radius)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = phone.screen != null ? phone.screen.sprite : null;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 32 / radius;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        Text Label(string content, float x, float y, float width, float height, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var label = Rect(page, "Text", x, y, width, height).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = content;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}

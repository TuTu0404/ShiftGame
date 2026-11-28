using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TMP_Text;

namespace SunShift
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SunShiftPhoneUI))]
    [DefaultExecutionOrder(100)]
    public sealed partial class SunShiftPhoneApps : MonoBehaviour
    {
        public static readonly string[] LauncherLabels =
            { "Clock", "Settings", "Weather", "WeChat", "Map", "Camera", "Meituan", "Photos", "Fitness", "Satellite", "Store" };

        static readonly string[] AppNames =
            { "时钟", "设置", "天气", "微信", "地图", "相机", "美团", "相册", "健身", "卫星电话", "应用商城" };

        static readonly Color32[] IconColors =
        {
            new Color32(255, 246, 227, 255), new Color32(243, 228, 199, 255),
            new Color32(255, 227, 160, 255), new Color32(220, 226, 195, 255),
            new Color32(220, 226, 195, 255), new Color32(243, 228, 199, 255),
            new Color32(248, 191, 76, 255), new Color32(243, 228, 199, 255),
            new Color32(255, 227, 160, 255), new Color32(220, 226, 195, 255), new Color32(255, 227, 160, 255)
        };

        static readonly string[] Districts = { "南城区", "河岸", "北城区" };
        static readonly string[] Temperatures = { "23°", "20°", "25°" };
        static readonly string[] Forecasts =
        {
            "多云  ·  最高 26°  最低 18°\n\n上午 22°    下午 26°    傍晚 20°",
            "小雨  ·  最高 22°  最低 16°\n\n上午 19°    下午 22°    傍晚 18°",
            "晴  ·  最高 28°  最低 19°\n\n上午 23°    下午 28°    傍晚 22°"
        };
        static readonly string[] Contacts = { "母亲", "房东", "林小雨", "骑手交流群" };
        static readonly string[] Messages =
            { "今天吃饭了吗？送餐路上慢一点，别太累了。", "这个月房租记得月底前交，楼下门禁已经修好了。", "今天下班后去河岸走走？我等你忙完。", "老陈：午高峰订单多，大家注意路口，平安送达！" };
        static readonly string[] Replies = { "吃过了，您也照顾好自己。", "好的，月底前转给您。", "好，忙完联系你！", "收到，大家路上注意安全！" };
        static readonly string[] FollowUps = { "那就好，晚上有空给家里打个电话。", "好嘞，有什么问题随时联系我。", "好，我先去河岸那边等你。", "老陈：加油，送完这一单记得休息！" };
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
        readonly int[] replies = { -1, -1, -1, -1 };
        SunShiftPhoneUI phone;
        RectTransform page;
        TMP_FontAsset font;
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
            [HideInInspector] public string saveId;
            [InspectorName("订单名称"), Tooltip("美团订单页显示的标题。")]
            public string title = "配送订单";
            [InspectorName("取餐 Box"), Tooltip("拖入场景中的取餐点。接单后显示，玩家进入 Box 自动取餐。")]
            public Transform pickup;
            [InspectorName("送达 Box"), Tooltip("拖入场景中的送达点。取餐后显示，玩家进入 Box 自动完成订单。")]
            public Transform destination;
            [InspectorName("完成报酬（元）"), Min(0), Tooltip("送达后收款通知显示的金额，同时传给收款事件。")]
            public int reward = 20;
        }
        [Header("配送任务")]
        [InspectorName("玩家（留空自动寻找）"), Tooltip("判断玩家是否到达任务点。留空时使用 SunShiftPrototype 的 Actor。")]
        public Transform deliveryPlayer;
        [InspectorName("订单列表"), Tooltip("按列表顺序派单，最后一单完成后循环回第一单。")]
        public DeliveryTask[] deliveryTasks = new DeliveryTask[0];
        [InspectorName("无 Box 时的到达距离（米）"), Min(.1f), Tooltip("任务点没有 BoxCollider 时才使用。任务点有 BoxCollider 时，以玩家进入 Box 为准。")]
        public float interactionDistance = 3f;
        [InspectorName("订单收款事件"), Tooltip("送达后触发，并传出报酬金额。需要连接钱包等额外系统时再配置，普通配送可以留空。")]
        public UnityEngine.Events.UnityEvent<int> PaymentReceived;
        int taskIndex;
        int deliveryStage;
        public int Balance { get; private set; }
        public int DeliveryEarnings { get; private set; }
        public int CompletedOrders { get; private set; }

        [Serializable]
        sealed class Checkpoint
        {
            public int version = 2;
            public string scene;
            public int balance;
            public int earnings;
            public int completed;
            public string taskId;
            public int taskIndex;
            public int stage;
            public bool fitness, weather, satellite;
            public Vector3 position;
            public Quaternion playerRotation;
            public Quaternion sunRotation;
            public bool insideSewer;
            public string sewerId;
        }

        string SaveKey => "SunShift.Checkpoint." + gameObject.scene.path;
        Checkpoint initialCheckpoint;
        public bool HasCheckpoint => PlayerPrefs.HasKey(SaveKey);

        void Start() { initialCheckpoint = CaptureCheckpoint(); LoadCheckpoint(); }

        Checkpoint CaptureCheckpoint()
        {
            var game = FindObjectOfType<SunShiftPrototype>();
            if (game == null || game.actor == null || game.sunlight == null) return null;
            return new Checkpoint
            {
                scene = gameObject.scene.path, balance = Balance, earnings = DeliveryEarnings,
                completed = CompletedOrders, taskId = ActiveDelivery != null ? ActiveDelivery.saveId : "",
                taskIndex = taskIndex, stage = deliveryStage, fitness = fitnessUnlocked,
                weather = weatherUnlocked, satellite = satelliteUnlocked,
                position = game.playerPosition, playerRotation = game.actor.rotation,
                sunRotation = game.sunlight.transform.localRotation
            };
        }

        public bool SaveCheckpoint(SunShiftSewer sewer = null)
        {
            var data = CaptureCheckpoint();
            if (data == null) return false;
            if (sewer == null)
                sewer = Array.Find(FindObjectsOfType<SunShiftSewer>(), s => s.PlayerInside);
            data.insideSewer = sewer != null && sewer.PlayerInside;
            data.sewerId = data.insideSewer ? sewer.checkpointId : "";
            try
            {
                PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
                PlayerPrefs.Save();
                ShowAppNotification("井盖存档已保存", SunShiftPhoneApp.Checkpoint);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                ShowAppNotification("存档失败，请重试", SunShiftPhoneApp.Checkpoint);
                return false;
            }
        }

        public bool LoadCheckpoint()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return false;
            Checkpoint data;
            try { data = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveKey)); }
            catch (Exception error) { Debug.LogWarning("无法读取井盖存档：" + error.Message, this); return false; }
            return ApplyCheckpoint(data);
        }

        bool ApplyCheckpoint(Checkpoint data)
        {
            if (data == null || (data.version != 1 && data.version != 2) || data.scene != gameObject.scene.path ||
                data.balance < 0 || data.earnings < 0 || data.completed < 0 || data.stage < 0 || data.stage > 2)
                return false;
            var game = FindObjectOfType<SunShiftPrototype>();
            if (game == null || game.actor == null || !game.TryGround(data.position, out var ground))
                return false;
            var sewers = FindObjectsOfType<SunShiftSewer>();
            SunShiftSewer savedSewer = null;
            if (data.insideSewer && !string.IsNullOrEmpty(data.sewerId))
                savedSewer = Array.Find(sewers, s => s.checkpointId == data.sewerId);
            // Earlier checkpoints stored only the position beside the saved cover.
            if (savedSewer == null && (data.version == 1 || data.insideSewer))
            {
                float nearest = float.MaxValue;
                foreach (var sewer in sewers)
                {
                    var delta = sewer.transform.position - data.position;
                    delta.y = 0;
                    if (delta.magnitude <= sewer.enterRadius + .2f && delta.sqrMagnitude < nearest)
                    { savedSewer = sewer; nearest = delta.sqrMagnitude; }
                }
            }
            foreach (var sewer in sewers) sewer.ResetAfterCheckpoint();
            game.ResetAfterCheckpoint();
            Balance = data.balance;
            DeliveryEarnings = data.earnings;
            CompletedOrders = data.completed;
            fitnessUnlocked = data.fitness; weatherUnlocked = data.weather; satelliteUnlocked = data.satellite;
            int found = deliveryTasks == null ? -1 : Array.FindIndex(deliveryTasks,
                t => t != null && !string.IsNullOrEmpty(data.taskId) && t.saveId == data.taskId);
            taskIndex = found >= 0 ? found : 0;
            deliveryStage = found >= 0 ? data.stage : 0;
            if (ActiveDelivery == null || ActiveDelivery.pickup == null || ActiveDelivery.destination == null)
                deliveryStage = 0;
            if (game != null && game.actor != null)
            {
                game.playerPosition = ground.point;
                game.actor.position = ground.point;
                game.actor.rotation = data.playerRotation;
                if (game.sunlight != null)
                {
                    game.sunlight.transform.localRotation = data.sunRotation;
                    var forward = game.sunlight.transform.forward;
                    game.sunAngle = Mathf.Repeat(Mathf.Atan2(forward.z, forward.x) * Mathf.Rad2Deg, 360);
                }
            }
            UpdateDeliveryMarkers();
            RefreshLocks();
            pendingOrderNotice = HasAvailableOrder;
            if (savedSewer != null) savedSewer.RestoreInside();
            return true;
        }

        public bool RestoreLastCheckpoint()
        {
            if (!LoadCheckpoint() && !ApplyCheckpoint(initialCheckpoint)) return false;
            var game = FindObjectOfType<SunShiftPrototype>();
            if (game != null)
            {
                var target = game.actor != null ? game.actor.GetComponent<RatThreatTarget>() : null;
                if (target != null) target.ResumeAfterCheckpoint();
            }
            var settings = FindObjectOfType<SunShiftKeySettingsUI>();
            if (settings != null) settings.CloseForRespawn();
            ClosePage();
            phone.SetEnlarged(false);
            SunShiftControls.PhoneGamepadFocus = false;
            SunShiftControls.MenuOpen = false;
            SunShiftControls.SuppressFrame();
            if (notification != null) notification.transform.parent.gameObject.SetActive(false);
            notificationUntil = 0;
            return true;
        }

        public static int UnlockPrice(SunShiftPhoneApp app)
            => app == SunShiftPhoneApp.Fitness ? 100 : app == SunShiftPhoneApp.Weather ? 150 :
                app == SunShiftPhoneApp.Satellite ? 200 : 0;

        public bool PurchaseApp(SunShiftPhoneApp app)
        {
            int price = UnlockPrice(app);
            if (price == 0 || IsAppUnlocked(app)) return false;
            if (Balance < price) { ShowAppNotification("余额不足，完成配送可赚取报酬", SunShiftPhoneApp.Store); return false; }
            Balance -= price;
            UnlockApp(app);
            ShowAppNotification("购买成功，应用已解锁", SunShiftPhoneApp.Store);
            return true;
        }

        void ShowStore()
        {
            BeginTicketPage(storeArt, "应用商城");
            TicketLabel("配送钱包", 77, 198, 210, 31, 16, TicketCream, true);
            TicketLabel($"¥ {Balance}", 74, 222, 255, 66, 51, TicketCream, true);
            TicketLabel($"累计收入 ¥{DeliveryEarnings}  ·  已完成 {CompletedOrders} 单", 77, 285, 297, 33, 14, TicketCream);
            TicketLabel("给配送生活添点本事", 57, 351, 366, 48, 23, TicketInk, true);
            var products = new[] { SunShiftPhoneApp.Fitness, SunShiftPhoneApp.Weather, SunShiftPhoneApp.Satellite };
            for (int i = 0; i < products.Length; i++)
            {
                var app = products[i];
                int y = 415 + i * 118;
                int price = UnlockPrice(app);
                bool owned = IsAppUnlocked(app);
                bool afford = Balance >= price;
                TicketLabel(AppNames[(int)app], 158, y + 8, 146, 38, 20, TicketInk, true);
                TicketLabel($"¥{price}", 158, y + 40, 79, 42, 26, TicketInk, true);
                TicketLabel(owned ? "已拥有" : afford ? "可解锁" : "余额不足", 235, y + 43, 68, 39, 13, TicketOlive);
                StorePriceTag(y + 30, owned, afford, () => { PurchaseApp(app); ShowStore(); });
            }
            TicketLabel("完成配送，解锁更多应用。", 58, 786, 364, 45, 16, TicketMuted, false, TextAnchor.MiddleCenter);
        }
        Text mapInfo;
        SunShiftMapGraphic cityMap;
        Image notificationIconBackground;
        SunShiftPhoneIcon notificationIcon;
        readonly Dictionary<GameObject, bool> markerStates = new Dictionary<GameObject, bool>();
        Text notification;
        float notificationUntil;
        float notificationStarted;
        CanvasGroup notificationGroup;
        Button notificationButton;
        SunShiftPhoneApp notificationSource;
        Image orderBadge;
        Image storeBadge;
        int affordableApps;
        bool pendingStoreNotice;
        bool pendingOrderNotice;

        void RefreshStoreAvailability()
        {
            int mask = (!fitnessUnlocked && Balance >= 100 ? 1 : 0) |
                (!weatherUnlocked && Balance >= 150 ? 2 : 0) |
                (!satelliteUnlocked && Balance >= 200 ? 4 : 0);
            if ((mask & ~affordableApps) != 0) pendingStoreNotice = true;
            affordableApps = mask;
            if (mask == 0 || (page != null && current == SunShiftPhoneApp.Store)) pendingStoreNotice = false;
            if (storeBadge == null && mask != 0 && phone.tiles.Length > (int)SunShiftPhoneApp.Store)
            {
                var rect = Rect(phone.tiles[(int)SunShiftPhoneApp.Store].transform, "Store Unlock Dot", 0, 0, 12, 12);
                rect.anchorMin = rect.anchorMax = Vector2.one;
                rect.pivot = Vector2.one * .5f;
                rect.anchoredPosition = new Vector2(-2, -2);
                storeBadge = AddPanel(rect, new Color32(245, 60, 73, 255), false, 6);
            }
            if (storeBadge != null) storeBadge.gameObject.SetActive(mask != 0);
        }

        void OpenNotification()
        {
            if (Time.unscaledTime >= notificationUntil || SunShiftCaughtUI.IsCaught ||
                SunShiftKeySettingsUI.IsOpen || !IsAppUnlocked(notificationSource)) return;
            int index = (int)notificationSource;
            if (index < 0 || index >= AppNames.Length) return;
            notificationUntil = 0;
            notificationGroup.blocksRaycasts = false;
            notification.transform.parent.gameObject.SetActive(false);
            OpenApp(index);
        }
        [Header("应用解锁")]
        [InspectorName("健身已解锁"), Tooltip("勾选后可使用翻滚。初始按键为空格，可在按键设置中修改。")] public bool fitnessUnlocked;
        [InspectorName("卫星电话已解锁"), Tooltip("勾选后可将太阳方向切换 180 度。初始按键为 T。")] public bool satelliteUnlocked;
        [InspectorName("天气已解锁"), Tooltip("勾选后开放天气应用，同时解除 Q/E 的太阳旋转范围限制。")] public bool weatherUnlocked;
        [HideInInspector] public KeyCode satelliteKey = KeyCode.T;
        [InspectorName("显示解锁测试面板"), Tooltip("运行时显示右上角的解锁测试按钮。F8 可切换显示，正式发布版本不显示。")] public bool showUnlockDebug;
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
            if (SunShiftPauseMenu.IsPaused) return;
            if (!Application.isPlaying || !showUnlockDebug || !(Application.isEditor || Debug.isDebugBuild)) return;
            var style = new GUIStyle(GUI.skin.button) { font = font != null ? font.sourceFontFile : null, fontSize = 16 };
            var title = new GUIStyle(GUI.skin.label) { font = font != null ? font.sourceFontFile : null, fontSize = 16 };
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
                if (ticketBackground != null) { ApplyTicketLock(i, unlocked); continue; }
                if (phone.tiles[i] != null)
                {
                    phone.tiles[i].color = unlocked ? LauncherColor(i) : new Color32(226, 218, 199, 255);
                    var icon = phone.tiles[i].GetComponentInChildren<SunShiftPhoneIcon>(true);
                    if (icon != null)
                    {
                        icon.SetApp((SunShiftPhoneApp)i);
                        icon.SetLocked(!unlocked);
                        icon.color = unlocked ? SunShiftPhoneUI.ThemeInk : SunShiftPhoneUI.ThemeMuted;
                    }
                }
                if (i < phone.labels.Length && phone.labels[i] != null)
                {
                    phone.labels[i].color = unlocked ? SunShiftPhoneUI.ThemeInk : SunShiftPhoneUI.ThemeMuted;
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
            if (SunShiftSceneTransition.IsRunning) return;
            if (SunShiftPauseMenu.IsPaused || (SunShiftControls.Suppressed && Input.GetKeyDown(KeyCode.Escape))) return;
            if (SunShiftCaughtUI.IsCaught) return;
            if (SunShiftKeySettingsUI.IsOpen) return;
            if (SunShiftControls.PhoneGamepadFocus && page == null && Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                phone.SetEnlarged(false);
                SunShiftControls.SuppressFrame();
                return;
            }
            if (page != null && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)))
            {
                SunShiftControls.SuppressFrame();
                if (back != null) back(); else ClosePage();
                return;
            }
            if (Input.GetKeyDown(KeyCode.F8)) showUnlockDebug = !showUnlockDebug;
            RefreshLocks();
            if (abilityPlayer == null) abilityPlayer = FindObjectOfType<SunShiftPrototype>();
            if (!SunShiftControls.GameplayBlocked)
            {
                if (fitnessUnlocked && abilityPlayer != null && SunShiftControls.Down(SunShiftAction.Roll)) abilityPlayer.TryRoll();
                if (SunShiftControls.Down(SunShiftAction.Satellite)) UseSatellite();
            }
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
                var background = AddPanel(rect, SunShiftPhoneUI.ThemeCream, true, 12);
                var outline = rect.gameObject.AddComponent<Outline>();
                outline.effectColor = SunShiftPhoneUI.ThemeWood;
                outline.effectDistance = Vector2.one;
                notificationButton = rect.gameObject.AddComponent<Button>();
                notificationButton.targetGraphic = background;
                notificationButton.onClick.AddListener(OpenNotification);
                notificationButton.navigation = new Navigation { mode = Navigation.Mode.None };
                var iconRect = Rect(rect, "App Icon", 12, 15, 35, 35);
                notificationIconBackground = AddPanel(iconRect, Color.white, false, 9);
                var glyph = Rect(iconRect, "Glyph", 4, 4, 27, 27);
                notificationIcon = glyph.gameObject.AddComponent<SunShiftPhoneIcon>();
                notificationIcon.raycastTarget = false;
                notification = Rect(rect, "Message", 58, 5, 210, 55).gameObject.AddComponent<TextMeshProUGUI>();
                notification.font = font;
                notification.fontSize = 17;
                notification.color = SunShiftPhoneUI.ThemeInk;
                notification.alignment = TextAlignmentOptions.Center;
                notification.raycastTarget = false;
            }
            notificationIcon.SetApp(source);
            notificationSource = source;
            notificationButton.interactable = (int)source >= 0 && (int)source < AppNames.Length && IsAppUnlocked(source);
            notificationIcon.color = SunShiftPhoneUI.ThemeInk;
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
            if (ticketBackground == null || page != null) ShowNotification("你有新的订单");
        }
        public void ShowPaymentNotification(int amount) => ShowAppNotification($"绿信收款到账 {amount} 元", SunShiftPhoneApp.Chat);

        void ShowDelivery()
        {
            BeginTicketPage(orderArt, "美团配送");
            var task = ActiveDelivery;
            string state = DeliveryState;
            TicketLabel(state, 69, 190, 71, 36, 15, TicketCream, true, TextAnchor.MiddleCenter);
            TicketLabel(task == null ? "—" : $"订单 #{taskIndex + 1:00}", 305, 190, 93, 36, 15, TicketMuted, true);
            TicketLabel(task == null ? "暂无配送" : task.title, 77, 225, 315, 57, 35, TicketInk, true);
            TicketLabel(task == null ? "有新订单时，这里会收到提醒。" : "沿着街区的阴影，把外卖送到目的地。", 77, 266, 323, 46, 16, TicketMuted);
            TicketLabel("本单配送报酬", 76, 318, 230, 41, 17, TicketInk, true);
            TicketLabel(task == null ? "—" : $"¥ {task.reward}", 74, 345, 241, 83, 55, TicketInk, true);
            TicketLabel("01  取餐点", 91, 469, 299, 39, 16, TicketOlive, true);
            TicketLabel(task?.pickup != null ? task.pickup.name : "待派单", 91, 496, 305, 41, 19, TicketInk, true);
            TicketLabel("02  送达点", 91, 555, 299, 39, 16, TicketOlive, true);
            TicketLabel(task?.destination != null ? task.destination.name : "待派单", 91, 582, 305, 43, 21, TicketInk, true);
            var primary = TicketButton(deliveryStage == 0 ? "接下这单" : deliveryStage == 1 ? "前往取餐" : "前往送达",
                57, 635, 366, 57, () =>
                {
                    if (deliveryStage != 0) { OpenApp((int)SunShiftPhoneApp.Browser); return; }
                    if (task?.pickup == null || task.destination == null)
                    { ShowNotification("请先设置取餐 Box 和送达 Box"); return; }
                    deliveryStage = 1;
                    UpdateDeliveryMarkers();
                    ShowDelivery();
                    ShowNotification("已接单，请前往取餐点");
                });
            primary.interactable = task != null;
            TicketButton("查看地图", 57, 709, 366, 53, () => OpenApp((int)SunShiftPhoneApp.Browser));
            TicketLabel("靠近目标后自动取餐与送达", 57, 782, 366, 41, 15, TicketMuted, false, TextAnchor.MiddleCenter);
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
                ShowNotification("已取餐，请前往送达点");
            }
            else
            {
                int reward = ActiveDelivery.reward;
                int received = Mathf.Clamp(reward, 0, Mathf.Min(int.MaxValue - Balance, int.MaxValue - DeliveryEarnings));
                Balance += received;
                DeliveryEarnings += received;
                if (CompletedOrders < int.MaxValue) CompletedOrders++;
                deliveryStage = 0;
                taskIndex = (taskIndex + 1) % deliveryTasks.Length;
                PaymentReceived?.Invoke(received);
                ShowPaymentNotification(received);
            }
            UpdateDeliveryMarkers();
            pendingOrderNotice = HasAvailableOrder;
            if (page != null && current == SunShiftPhoneApp.Food) ShowDelivery();
        }

        void ShowMap()
        {
            BeginTicketPage(mapArt, "街区地图");
            TicketLabel("北向上 · 跟着目标标记走", 58, 172, 351, 38, 16, TicketMuted);
            var viewport = Rect(page, "Map Viewport", 61, 233, 358, 358);
            viewport.gameObject.AddComponent<RectMask2D>();
            var mapRect = Rect(viewport, "City Map", 0, 0, 358, 358);
            cityMap = mapRect.gameObject.AddComponent<SunShiftMapGraphic>();
            cityMap.raycastTarget = false;
            cityMap.ReadCity();
            var north = TicketLabel("N ↑", 357, 236, 44, 35, 17, TicketOlive, true, TextAnchor.MiddleCenter);
            north.color = TicketOlive;
            mapTargetLabel = TicketLabel("", 65, 617, 169, 38, 16, TicketCream, true);
            mapInfo = TicketLabel("", 72, 659, 334, 46, 21, TicketInk, true);
            TicketLabel("虚线仅表示目标方向", 73, 711, 332, 35, 15, TicketMuted);
            TicketButton("返回订单", 57, 773, 366, 54, () => OpenApp((int)SunShiftPhoneApp.Food));
            RefreshMap();
        }

        void RefreshMap()
        {
            if (mapInfo == null || cityMap == null) return;
            var target = DeliveryTarget;
            cityMap.SetLocation(deliveryPlayer, target);
            if (target == null || deliveryPlayer == null)
            {
                mapTargetLabel.text = "我的位置";
                mapInfo.text = "接单后显示目标方向";
                return;
            }
            Vector3 delta = target.position - deliveryPlayer.position;
            delta.y = 0;
            float bearing = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            int index = Mathf.RoundToInt(Mathf.Repeat(bearing, 360) / 45) % 8;
            mapTargetLabel.text = deliveryStage == 1 ? "当前目标 · 取餐点" : "当前目标 · 送达点";
            mapInfo.text = $"{Compass[index]}方向   /   直线距离 {delta.magnitude:0} m";
        }

        Color Paper => lightMode ? SunShiftPhoneUI.ThemeCream : new Color32(48, 40, 33, 255);
        Color Card => lightMode ? SunShiftPhoneUI.ThemePaper : new Color32(70, 58, 47, 255);
        Color Ink => lightMode ? SunShiftPhoneUI.ThemeInk : SunShiftPhoneUI.ThemeCream;
        Color Muted => lightMode ? SunShiftPhoneUI.ThemeMuted : new Color32(201, 181, 151, 255);
        Color Accent => SunShiftPhoneUI.ThemeSun;
        Color Highlight => lightMode ? new Color32(255, 227, 160, 255) : new Color32(88, 70, 44, 255);
        Color Olive => lightMode ? SunShiftPhoneUI.ThemeOlive : new Color32(190, 202, 157, 255);

        public static Color LauncherColor(int index) => index == (int)SunShiftPhoneApp.Checkpoint
            ? new Color32(220, 226, 195, 255) : IconColors[Mathf.Clamp(index, 0, IconColors.Length - 1)];

        void OnEnable()
        {
            phone = GetComponent<SunShiftPhoneUI>();
            launcherColor = SunShiftPhoneUI.ThemeCream;
            lightMode = PlayerPrefs.GetInt(Preferences + "Light", 1) != 0;
            font = SunShiftPhoneTypography.Font;
            for (int i = 0; i < Mathf.Min(phone.labels.Length, AppNames.Length); i++)
            {
                var label = phone.labels[i];
                if (label == null) continue;
                label.font = font;
            }
            InstallTicketSkin();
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
            if (storeBadge != null) Destroy(storeBadge.gameObject);
            affordableApps = 0;
            pendingStoreNotice = false;
            phone.AppTapped -= OpenApp;
            if (phone.screen != null) phone.screen.color = launcherColor;
            ClosePage();
            RemoveTicketSkin();
            SunShiftControls.MenuOpen = false;
        }

        void OnDestroy()
        {
            foreach (var photo in photos) Destroy(photo);
        }

        void LateUpdate()
        {
            if (SunShiftSceneTransition.IsRunning || SunShiftPauseMenu.IsPaused) return;
            RefreshTicketSummary();
            if (SunShiftCaughtUI.IsCaught) return;
            SunShiftControls.MenuOpen = SunShiftKeySettingsUI.IsOpen || page != null || phone.IsEnlarged;
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null && page == null && !SunShiftKeySettingsUI.IsOpen)
            {
                if (phone.IsEnlarged && events.currentSelectedGameObject == null && phone.tiles.Length > 0)
                    events.SetSelectedGameObject(phone.tiles[0].gameObject);
                else if (!phone.IsEnlarged && events.currentSelectedGameObject != null)
                    events.SetSelectedGameObject(null);
            }
            UpdateDeliveryProgress();
            RefreshMap();
            RefreshStoreAvailability();
            if (pendingStoreNotice && !SunShiftKeySettingsUI.IsOpen && Time.unscaledTime >= notificationUntil)
            {
                pendingStoreNotice = false;
                ShowAppNotification("有可解锁的新内容", SunShiftPhoneApp.Store);
            }
            else if (pendingOrderNotice && page == null && Time.unscaledTime >= notificationUntil)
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
                notificationGroup.blocksRaycasts = notificationButton.interactable &&
                    (page == null || current != notificationSource) && ease > .9f && exit > .5f;
                var toast = (RectTransform)notification.transform.parent;
                if (ticketBoard != null)
                {
                    Vector3 unit = ticketBoard.localScale;
                    // Keep the app's header, page buttons and home-screen app grid tappable.
                    float top = page == null ? 803 : ticketPage ? 839 : 26;
                    toast.localScale = new Vector3(unit.x * 1.2f, unit.y * .76f, 1);
                    toast.anchoredPosition = new Vector2(72 * unit.x, (-top + (1 - ease) * 20) * unit.y);
                }
                else toast.anchoredPosition = new Vector2(20, Mathf.Lerp(70, -45, ease) + (1 - exit) * 25);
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
                phone.screen.color = launcherColor;
        }

        void OpenApp(int index)
        {
            if (!isActiveAndEnabled || phone.device == null || index < 0 || index >= AppNames.Length) return;
            if (!IsAppUnlocked((SunShiftPhoneApp)index))
            { ShowAppNotification("应用尚未解锁", (SunShiftPhoneApp)index); return; }
            current = (SunShiftPhoneApp)index;
            switch (current)
            {
                case SunShiftPhoneApp.Store: ShowStore(); break;
                case SunShiftPhoneApp.Fitness:
                    BeginPage("翻滚训练");
                    Label($"按 {SunShiftControls.KeyLabel(SunShiftControls.Binding(SunShiftAction.Roll, false))} 向当前朝向翻滚", Inset, 140, ContentWidth, 95, 20, Ink, TextAnchor.MiddleCenter);
                    break;
                case SunShiftPhoneApp.Satellite:
                    BeginPage("卫星连接");
                    Label($"按 {SunShiftControls.KeyLabel(SunShiftControls.Binding(SunShiftAction.Satellite, false))} 切换太阳方向", Inset, 140, ContentWidth, 95, 20, Ink, TextAnchor.MiddleCenter);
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
            Control("按键设置 · 键盘 / 手柄", Inset, 300, ContentWidth, 48, () => ShowControls(0));
        }

        void ShowControls(int index)
        {
            ClosePage();
            SunShiftKeySettingsUI.Open(ShowSettings);
        }

        void ShowWeather()
        {
            BeginPage("城市预报  ·  模拟天气");
            Panel(Inset, 117, ContentWidth, 220, Highlight);
            Label(Districts[district], 34, 131, 212, 30, 20, Ink);
            Label(Temperatures[district], 34, 161, 212, 73, 56, Ink);
            Label(Forecasts[district], 34, 236, 212, 78, 14, Muted, TextAnchor.UpperLeft);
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
            BeginPage("聊天");
            for (int i = 0; i < Contacts.Length; i++)
            {
                int contact = i;
                float y = 110 + i * 78;
                string preview = replies[i] < 0 ? Messages[i] : FollowUps[i];
                Control("", Inset, y, ContentWidth, 72, () => ShowConversation(contact));
                Panel(26, y + 13, 42, 42, SunShiftPhoneUI.ThemeOlive);
                Label(Contacts[i].Substring(0, 1), 26, y + 13, 42, 42, 22, SunShiftPhoneUI.ThemeCream, TextAnchor.MiddleCenter);
                Label(Contacts[i], 78, y + 8, 130, 26, 18, Ink);
                Label("今天", 220, y + 10, 38, 22, 11, Muted);
                Label(preview.Substring(0, Mathf.Min(10, preview.Length)) + "…", 78, y + 38, 170, 24, 13, Muted);
                if (replies[i] < 0) Panel(62, y + 9, 8, 8, new Color32(240, 65, 65, 255));
            }
        }

        void ShowConversation(int contact)
        {
            BeginPage(Contacts[contact], ShowChatList);
            Panel(8, 98, Width - 16, 350, Paper);
            Label("今天", Inset, 102, ContentWidth, 25, 12, Muted, TextAnchor.MiddleCenter);
            Panel(15, 139, 30, 30, SunShiftPhoneUI.ThemeOlive);
            Label(Contacts[contact].Substring(0, 1), 15, 139, 30, 30, 18, SunShiftPhoneUI.ThemeCream, TextAnchor.MiddleCenter);
            Panel(53, 137, 210, 81, Card);
            Label(Messages[contact], 64, 145, 187, 65, 16, Ink);
            if (replies[contact] >= 0)
            {
                Panel(55, 237, 207, 60, Highlight);
                Label(Replies[contact], 67, 242, 183, 50, 16, Ink);
                Panel(15, 317, 30, 30, SunShiftPhoneUI.ThemeOlive);
                Label(Contacts[contact].Substring(0, 1), 15, 317, 30, 30, 18, SunShiftPhoneUI.ThemeCream, TextAnchor.MiddleCenter);
                Panel(53, 315, 210, 78, Card);
                Label(FollowUps[contact], 64, 321, 187, 66, 16, Ink);
            }
            else
            {
                    Control(Replies[contact], Inset, 383, ContentWidth, 57, () =>
                    {
                        replies[contact] = contact;
                        ShowConversation(contact);
                    }, true);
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
            EnterPage(previousPage);
            if (ticketBackground != null) ticketBackground.texture = shellArt;
            AddPanel(page, Paper, true, 15);
            if (back != null) Control("〈", 14, 18, 34, 37, () => back?.Invoke());
            float titleLeft = back != null ? 57 : Inset;
            int appIndex = (int)current;
            string appTitle = appIndex < phone.labels.Length && phone.labels[appIndex] != null
                ? phone.labels[appIndex].text : AppNames[appIndex];
            Label(appTitle, titleLeft, 17, 185, 42, 27, Ink);
            Label(subtitle, Inset, 68, ContentWidth, 29, 14, Muted);
            Control("主屏幕", 82, 482, 116, 30, ClosePage);
            FitPage();
        }

        void EnterPage(Action previousPage = null)
        {
            ClosePage();
            back = previousPage;
            page = Rect(phone.device, "Phone App Page", 0, 0, Width, Height);
            page.anchorMin = page.anchorMax = Vector2.zero;
            page.SetAsLastSibling();
            SunShiftControls.MenuOpen = true;
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null) events.SetSelectedGameObject(null);
            phone.LauncherVisible = false;
        }

        void ClosePage()
        {
            SunShiftControls.MenuOpen = phone != null && phone.IsEnlarged;
            if (SunShiftControls.Capturing) SunShiftControls.SuppressFrame();
            SunShiftControls.Capturing = false;
            if (page != null)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
                page = null;
            }
            back = null;
            clock = stopwatch = cameraStatus = mapInfo = null;
            cityMap = null;
            mapTargetLabel = null;
            ticketPage = false;
            if (ticketBackground != null)
            {
                ticketBackground.texture = homeArt;
                ticketBackground.color = Color.white;
            }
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
            if (ticketPage)
            {
                FitTicketBoard(page);
                return;
            }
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
            Label("〉", 232, y, 22, 60, 23, Muted, TextAnchor.MiddleCenter);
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
            var image = AddPanel(rect, primary ? Accent : Card, true, 12);
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(164, 103, 54, primary ? (byte)255 : (byte)130);
            shadow.effectDistance = new Vector2(0, -3);
            var button = rect.gameObject.AddComponent<Button>();
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null && events.currentSelectedGameObject == null)
                events.SetSelectedGameObject(button.gameObject);
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, .95f, .84f);
            colors.selectedColor = new Color(1f, .88f, .6f);
            colors.pressedColor = new Color(.87f, .76f, .6f);
            button.colors = colors;
            button.onClick.AddListener(() => click());
            if (content.Length > 0)
                Label(content, x + 5, y, width - 10, height, 16, primary ? SunShiftPhoneUI.ThemeInk : Ink, TextAnchor.MiddleCenter);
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
            var label = Rect(page, "Text", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = content;
            label.fontSize = size;
            label.color = color;
            label.alignment = SunShiftPhoneTypography.Alignment(alignment);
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

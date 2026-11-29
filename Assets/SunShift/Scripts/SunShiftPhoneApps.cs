using System;
using System.Collections;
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
            { "时钟", "设置", "天气", "绿信", "地图", "相机", "美团", "相册", "健身", "卫星电话", "应用商城" };

        static readonly Color32[] IconColors =
        {
            new Color32(255, 246, 227, 255), new Color32(243, 228, 199, 255),
            new Color32(255, 227, 160, 255), new Color32(220, 226, 195, 255),
            new Color32(220, 226, 195, 255), new Color32(243, 228, 199, 255),
            new Color32(248, 191, 76, 255), new Color32(243, 228, 199, 255),
            new Color32(255, 227, 160, 255), new Color32(220, 226, 195, 255), new Color32(255, 227, 160, 255)
        };

        const int ShadowLessonContact = 5;
        static readonly string[] Contacts = { "林老板", "母亲", "房东", "林小雨", "骑手交流群", "林雨霞" };
        static readonly string[] Messages =
            { "今天是你第一天上班，有件事一定要记住：外环的居民对我们敌意很深。只有藏身阴影，才能确保安全。", "今天吃饭了吗？送餐路上慢一点，别太累了。", "这个月房租记得月底前交，楼下门禁已经修好了。", "今天下班后去河岸走走？我等你忙完。", "老陈：午高峰订单多，大家注意路口，平安送达！", "看看你手里的秒表。按下 ← / →，就能改变阴影的方向。" };
        static readonly string[] Replies = { "放心吧，我已经能独当一面了。", "吃过了，您也照顾好自己。", "好的，月底前转给您。", "好，忙完联系你！", "收到，大家路上注意安全！", "明白。只要待在阴影里，就能确保安全。" };
        static readonly string[] FollowUps = { "别大意。井盖是暂时的避风港，路上多留意，遇到危险就先躲进去。订单已经发到你手机上了，一路小心。", "那就好，晚上有空给家里打个电话。", "好嘞，有什么问题随时联系我。", "好，我先去河岸那边等你。", "老陈：加油，送完这一单记得休息！", "目前阴影的旋转角度还有限制，记得看准时机。连这点任务都完不成，就别回来了。" };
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
        readonly int[] replies = { -1, -1, -1, -1, -1, -1 };
        readonly bool[] firstMessageShown = new bool[6];
        readonly bool[] followUpShown = new bool[6];
        readonly List<int> conversationOrder = new List<int> { 0, 1, 2, 3, 4, 5 };
        bool chatListVisible;
        bool shadowLessonReceived;
        bool shadowLessonUnread;
        const string EndingMessage = "还不赖。如今穿行外环，对你来说已像呼吸一样自然。是时候进入核心区了。通行文书我已经备好——带上你应有的觉悟，来见识真正的考验。";
        bool endingReceived;
        bool endingAccepted;
        bool endingShown;
        RectTransform demoPopup;
        float demoPreviousTimeScale;
        bool demoPreviousCapture;
        [SerializeField, Min(.01f), Tooltip("绿信收到的消息逐字显示时，每个字的间隔（秒）。")]
        private float chatCharacterInterval = .045f;
        bool bossUnread = true;
        bool pendingIntroNotice = true;
        float introNoticeDelayRemaining = 1f;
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
        bool satelliteFlipped;
        bool lightMode;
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
        [InspectorName("订单列表"), Tooltip("按列表顺序派单，全部完成后结束试玩任务。")]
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
            public int version = 3;
            public int[] chatReplies;
            public bool[] chatFirstShown, chatFollowUpShown;
            public bool bossUnread;
            public string scene;
            public int balance;
            public int earnings;
            public int completed;
            public string taskId;
            public int taskIndex;
            public int stage;
            public bool fitness, weather, satellite, map;
            public Vector3 position;
            public Quaternion playerRotation;
            public Quaternion sunRotation;
            public bool insideSewer;
            public string sewerId;
            public bool introductionCompleted;
            public bool shadowLessonReceived, shadowLessonReplied, shadowLessonUnread;
            public int[] conversationOrder;
            public bool endingReceived, endingAccepted, endingUnread;
        }

        string SaveKey => "SunShift.Checkpoint." + gameObject.scene.path;
        string ProgressKey => SaveKey + ".Progress";
        void SaveProgress()
        {
            var data = CaptureCheckpoint();
            if (data == null) return;
            var anchor = initialCheckpoint;
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try { anchor = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveKey)); }
                catch (Exception e) { Debug.LogWarning(e.Message, this); }
            }
            if (anchor == null) return;
            data.position = anchor.position;
            data.playerRotation = anchor.playerRotation;
            data.insideSewer = anchor.insideSewer;
            data.sewerId = anchor.sewerId;
            PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
        Checkpoint initialCheckpoint;
        public bool HasCheckpoint => PlayerPrefs.HasKey(SaveKey);

        void Start()
        {
            initialCheckpoint = CaptureCheckpoint();
            LoadCheckpoint();
        }

        Checkpoint CaptureCheckpoint()
        {
            var game = FindObjectOfType<SunShiftPrototype>();
            if (game == null || game.actor == null || game.sunlight == null) return null;
            return new Checkpoint
            {
                scene = gameObject.scene.path, balance = Balance, earnings = DeliveryEarnings,
                completed = CompletedOrders, taskId = ActiveDelivery != null ? ActiveDelivery.saveId : "",
                taskIndex = taskIndex, stage = deliveryStage, fitness = fitnessUnlocked,
                weather = weatherUnlocked, satellite = satelliteUnlocked, map = mapUnlocked,
                position = game.playerPosition, playerRotation = game.actor.rotation,
                sunRotation = game.sunlight.transform.localRotation,
                introductionCompleted = IntroductionOrderReady,
                chatReplies = (int[])replies.Clone(),
                chatFirstShown = (bool[])firstMessageShown.Clone(),
                chatFollowUpShown = (bool[])followUpShown.Clone(),
                bossUnread = bossUnread,
                shadowLessonReceived = shadowLessonReceived,
                shadowLessonReplied = replies[ShadowLessonContact] >= 0,
                shadowLessonUnread = shadowLessonUnread,
                conversationOrder = conversationOrder.ToArray(),
                endingReceived = endingReceived, endingAccepted = endingAccepted,
                endingUnread = endingReceived && bossUnread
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
                PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(data));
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
            var key = PlayerPrefs.HasKey(ProgressKey) ? ProgressKey : SaveKey;
            if (!PlayerPrefs.HasKey(key)) return false;
            Checkpoint data;
            try { data = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(key)); }
            catch (Exception error) { Debug.LogWarning("无法读取井盖存档：" + error.Message, this); return false; }
            return ApplyCheckpoint(data);
        }

        bool ApplyCheckpoint(Checkpoint data)
        {
            if (data == null || data.version < 1 || data.version > 3 || data.scene != gameObject.scene.path ||
                data.balance < 0 || data.earnings < 0 || data.completed < 0 || data.stage < 0 || data.stage > 2)
                return false;
            var game = FindObjectOfType<SunShiftPrototype>();
            if (game == null || game.actor == null || !game.TryGround(data.position, out var ground))
                return false;
            var sewers = FindObjectsOfType<SunShiftSewer>();
            SunShiftSewer savedSewer = null;
            if (data.insideSewer && !string.IsNullOrEmpty(data.sewerId))
            {
                // Duplicated scene covers can share an ID. The saved position identifies the cover.
                float nearest = float.MaxValue;
                foreach (var sewer in sewers)
                {
                    if (sewer.checkpointId != data.sewerId) continue;
                    var delta = sewer.transform.position - data.position;
                    delta.y = 0f;
                    if (delta.sqrMagnitude >= nearest) continue;
                    nearest = delta.sqrMagnitude;
                    savedSewer = sewer;
                }
            }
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
            StopAllCoroutines();
            game.ResetAfterCheckpoint();
            Balance = data.balance;
            DeliveryEarnings = data.earnings;
            CompletedOrders = data.completed;
            fitnessUnlocked = data.fitness; weatherUnlocked = data.weather; satelliteUnlocked = data.satellite;
            mapUnlocked = data.map;
            int found = deliveryTasks == null ? -1 : Array.FindIndex(deliveryTasks,
                t => t != null && !string.IsNullOrEmpty(data.taskId) && t.saveId == data.taskId);
            // Older scenes reused task IDs. Keep the saved slot when it identifies the same task.
            if (deliveryTasks != null && !string.IsNullOrEmpty(data.taskId) &&
                data.taskIndex >= 0 && data.taskIndex < deliveryTasks.Length &&
                deliveryTasks[data.taskIndex] != null &&
                deliveryTasks[data.taskIndex].saveId == data.taskId)
                found = data.taskIndex;
            if (found < 0 && deliveryTasks != null && data.taskIndex >= 0 && data.taskIndex < deliveryTasks.Length)
                found = data.taskIndex;
            taskIndex = found >= 0 ? found : 0;
            if (AllDeliveriesCompleted) taskIndex = deliveryTasks.Length;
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
            replies[0] = data.introductionCompleted ? 0 : -1;
            introductionOrderReleased = data.introductionCompleted || data.completed > 0 || data.stage > 0;
            shadowLessonReceived = data.shadowLessonReceived;
            shadowLessonUnread = data.shadowLessonReceived && data.shadowLessonUnread;
            replies[ShadowLessonContact] = data.shadowLessonReplied ? ShadowLessonContact : -1;
            for (int i = 0; i < Contacts.Length; i++)
            {
                if (data.chatReplies != null && i < data.chatReplies.Length) replies[i] = data.chatReplies[i];
                else if (i != 0 && i != ShadowLessonContact) replies[i] = -1;
                firstMessageShown[i] = data.chatFirstShown != null && i < data.chatFirstShown.Length && data.chatFirstShown[i];
                followUpShown[i] = data.chatFollowUpShown != null && i < data.chatFollowUpShown.Length && data.chatFollowUpShown[i];
            }
            // Resume an interrupted introduction instead of treating its unfinished text as completed.
            if (!introductionOrderReleased && replies[0] >= 0) followUpShown[0] = false;
            introNoticeDelayRemaining = 1f;
            conversationOrder.Clear();
            if (data.conversationOrder != null)
            {
                foreach (int contact in data.conversationOrder)
                    if (contact >= 0 && contact < Contacts.Length && !conversationOrder.Contains(contact))
                        conversationOrder.Add(contact);
            }
            for (int contact = 0; contact < Contacts.Length; contact++)
                if (!conversationOrder.Contains(contact)) conversationOrder.Add(contact);
            if (data.conversationOrder == null && shadowLessonReceived)
            {
                conversationOrder.Remove(ShadowLessonContact);
                conversationOrder.Insert(0, ShadowLessonContact);
            }
            bossUnread = data.version >= 3 ? data.bossUnread : !data.introductionCompleted;
            endingReceived = AllDeliveriesCompleted && data.endingReceived;
            endingAccepted = endingReceived && data.endingAccepted;
            endingShown = endingAccepted;
            if (endingReceived)
            {
                bossUnread = data.endingUnread;
                replies[0] = 0;
                firstMessageShown[0] = followUpShown[0] = true;
            }
            pendingIntroNotice = !data.introductionCompleted && !AllDeliveriesCompleted;
            if (AllDeliveriesCompleted) SetOrderBadge(false);
            pendingOrderNotice = data.introductionCompleted && HasAvailableOrder;
            enlargePhoneAt = float.PositiveInfinity;
            orderNoticeNotBefore = 0f;
            showOrderOverChat = false;
            if (savedSewer != null) savedSewer.RestoreInside();
            if (AllDeliveriesCompleted && !endingReceived) ReceiveEndingMessage();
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
            ClearNotifications();
            return true;
        }

        public static int UnlockPrice(SunShiftPhoneApp app)
            => app == SunShiftPhoneApp.Browser ? 50 : app == SunShiftPhoneApp.Fitness ? 100 : app == SunShiftPhoneApp.Weather ? 150 :
                app == SunShiftPhoneApp.Satellite ? 200 : 0;

        public bool PurchaseApp(SunShiftPhoneApp app)
        {
            int price = UnlockPrice(app);
            if (price == 0 || IsAppUnlocked(app)) return false;
            if (Balance < price) { ShowAppNotification("余额不足，完成配送可赚取报酬", SunShiftPhoneApp.Store); return false; }
            Balance -= price;
            UnlockApp(app);
            MarkPurchasedAppUnread(app);
            SaveProgress();
            ShowAppNotification("购买成功，应用已解锁", SunShiftPhoneApp.Store);
            return true;
        }

        readonly Dictionary<SunShiftPhoneApp, GameObject> purchasedAppBadges = new Dictionary<SunShiftPhoneApp, GameObject>();
        void MarkPurchasedAppUnread(SunShiftPhoneApp app)
        {
            int index = (int)app;
            if (phone == null) phone = GetComponent<SunShiftPhoneUI>();
            if (index < 0 || index >= phone.tiles.Length || phone.tiles[index] == null) return;
            if (!purchasedAppBadges.TryGetValue(app, out var badge) || badge == null)
            {
                var rect = Rect(phone.tiles[index].transform, "Unlocked App Dot", 0, 0, 13, 13);
                rect.anchorMin = rect.anchorMax = Vector2.one;
                rect.pivot = Vector2.one * .5f;
                rect.anchoredPosition = new Vector2(-2, -2);
                AddPanel(rect, new Color32(245, 60, 73, 255), false, 7);
                rect.gameObject.AddComponent<SunShiftUnreadBadge>();
                badge = rect.gameObject;
                purchasedAppBadges[app] = badge;
            }
            badge.SetActive(true);
        }

        Text mapInfo;
        SunShiftMapGraphic cityMap;
        readonly Dictionary<GameObject, bool> markerStates = new Dictionary<GameObject, bool>();
        sealed class PhoneNotification
        {
            public bool payment;
            public string message;
            public SunShiftPhoneApp source;
            public int chatContact;
            public RectTransform root;
            public CanvasGroup group;
            public Button button;
            public float startedAt;
            public float until;
        }
        readonly Queue<PhoneNotification> queuedNotifications = new Queue<PhoneNotification>();
        readonly List<PhoneNotification> visibleNotifications = new List<PhoneNotification>();
        float nextNotificationAt;
        Image orderBadge;
        Image storeBadge;
        Image chatBadge;
        Button homeButton;
        Image foodHomeBadge;
        bool foodHomeUnread;
        bool chatHomeUnread;
        int affordableApps;
        bool pendingStoreNotice;
        bool pendingOrderNotice;
        float enlargePhoneAt = float.PositiveInfinity;
        float orderNoticeNotBefore;
        bool showOrderOverChat;

        void RefreshFoodHomeBadge()
        {
            if (page == null || homeButton == null) return;
            bool unread = (current == SunShiftPhoneApp.Food && foodHomeUnread) ||
                          (current == SunShiftPhoneApp.Chat && chatHomeUnread);
            if (foodHomeBadge == null && unread)
            {
                var dot = Rect(homeButton.transform, "Store Notice Home Dot", 0, 0, 12, 12);
                dot.anchorMin = dot.anchorMax = Vector2.one;
                dot.pivot = Vector2.one * .5f;
                dot.anchoredPosition = new Vector2(-2, -2);
                foodHomeBadge = AddPanel(dot, new Color32(245, 60, 73, 255), false, 6);
            }
            if (foodHomeBadge != null) foodHomeBadge.gameObject.SetActive(unread);
        }

        void RefreshChatBadge()
        {
            int index = (int)SunShiftPhoneApp.Chat;
            if (phone.tiles.Length <= index || phone.tiles[index] == null) return;
            Transform tile = phone.tiles[index].transform;
            if (chatBadge == null)
            {
                var dot = Rect(tile, "Chat Unread Dot", 0, 0, 13, 13);
                dot.anchorMin = dot.anchorMax = Vector2.one;
                dot.pivot = Vector2.one * .5f;
                dot.anchoredPosition = new Vector2(-2, -2);
                chatBadge = AddPanel(dot, new Color32(245, 60, 73, 255), false, 7);
                dot.gameObject.AddComponent<SunShiftUnreadBadge>();
            }

            chatBadge.gameObject.SetActive(bossUnread || shadowLessonUnread);
        }

        void RefreshStoreAvailability()
        {
            int mask = (!fitnessUnlocked && Balance >= 100 ? 1 : 0) |
                (!weatherUnlocked && Balance >= 150 ? 2 : 0) |
                (!satelliteUnlocked && Balance >= 200 ? 4 : 0) |
                (!mapUnlocked && Balance >= 50 ? 8 : 0);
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
                rect.gameObject.AddComponent<SunShiftUnreadBadge>();
            }
            if (storeBadge != null) storeBadge.gameObject.SetActive(mask != 0);
        }

        void OpenNotification(PhoneNotification notification)
        {
            if (!visibleNotifications.Contains(notification) || Time.unscaledTime >= notification.until ||
                SunShiftCaughtUI.IsCaught || SunShiftKeySettingsUI.IsOpen || !IsAppUnlocked(notification.source)) return;
            int index = (int)notification.source;
            if (index < 0 || index >= AppNames.Length) return;
            visibleNotifications.Remove(notification);
            notification.root.gameObject.SetActive(false);
            Destroy(notification.root.gameObject);
            OpenApp(index);
            if (notification.source == SunShiftPhoneApp.Chat && notification.chatContact >= 0)
                ShowConversation(notification.chatContact);
        }
        [Header("应用解锁")]
        [InspectorName("企鹅地图已解锁"), Tooltip("在应用商城支付 50 元解锁，解锁后可从企鹅外卖查看地图。")] public bool mapUnlocked;
        [InspectorName("健身已解锁"), Tooltip("勾选后可使用翻滚。初始按键为空格，可在按键设置中修改。")] public bool fitnessUnlocked;
        [InspectorName("卫星电话已解锁"), Tooltip("勾选后可将太阳方向切换 180 度。初始按键为 T。")] public bool satelliteUnlocked;
        [InspectorName("天气已解锁"), Tooltip("勾选后开放天气应用，同时解除太阳旋转范围限制，默认使用左右方向键。")] public bool weatherUnlocked;
        [HideInInspector] public KeyCode satelliteKey = KeyCode.T;
        [InspectorName("显示解锁测试面板"), Tooltip("运行时显示右上角的解锁测试按钮。F8 可切换显示，正式发布版本不显示。")] public bool showUnlockDebug = true;
        SunShiftPrototype abilityPlayer;

        public bool IsAppUnlocked(SunShiftPhoneApp app) => app == SunShiftPhoneApp.Fitness ? fitnessUnlocked
            : app == SunShiftPhoneApp.Satellite ? satelliteUnlocked
            : app == SunShiftPhoneApp.Browser ? mapUnlocked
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
                case SunShiftPhoneApp.Browser:
                    bool wasLocked = !mapUnlocked;
                    mapUnlocked = unlocked;
                    if (unlocked)
                    {
                        foodHomeUnread = false;
                        if (wasLocked && CompletedOrders >= 1)
                        {
                            pendingOrderNotice = replies[0] >= 0 && HasAvailableOrder;
                            showOrderOverChat = pendingOrderNotice;
                            orderNoticeNotBefore = Time.unscaledTime;
                        }
                    }
                    break;
                default: return;
            }
            RefreshLocks();
        }

        void OnGUI()
        {
            if (SunShiftPauseMenu.IsPaused || SunShiftCaughtUI.IsCaught) return;
            if (!Application.isPlaying || !showUnlockDebug || !(Application.isEditor || Debug.isDebugBuild)) return;
            var style = new GUIStyle(GUI.skin.button) { font = font != null ? font.sourceFontFile : null, fontSize = 16 };
            var title = new GUIStyle(GUI.skin.label) { font = font != null ? font.sourceFontFile : null, fontSize = 16 };
            GUILayout.BeginArea(new Rect(Mathf.Max(0, Screen.width - 280), 20, 260, 335), GUI.skin.box);
            GUILayout.Label("应用解锁测试  ·  F8 隐藏", title);
            foreach (var app in new[] { SunShiftPhoneApp.Browser, SunShiftPhoneApp.Fitness, SunShiftPhoneApp.Weather, SunShiftPhoneApp.Satellite })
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
                SetAppUnlocked(SunShiftPhoneApp.Browser, false);
            }
            GUI.enabled = !SunShiftSceneTransition.IsRunning;
            if (GUILayout.Button("切换到新游戏", style, GUILayout.Height(38)))
                SwitchToNewGame();
            GUI.enabled = true;
            GUILayout.EndArea();
        }

        void SwitchToNewGame()
        {
            if (!Application.isPlaying || !(Application.isEditor || Debug.isDebugBuild) ||
                SunShiftSceneTransition.IsRunning) return;

            string scenePath = gameObject.scene.path;
            if (string.IsNullOrEmpty(scenePath) || !Application.CanStreamedLevelBeLoaded(scenePath))
            {
                Debug.LogError("无法开始新游戏：当前游戏场景未加入构建列表。", this);
                return;
            }

            float previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            if (!SunShiftSceneTransition.LoadScene(scenePath, .35f, .6f))
            {
                Time.timeScale = previousTimeScale;
                return;
            }

            // Clear before the transition loads the scene and its Start methods read player data.
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            SunShiftControls.MenuOpen = false;
            SunShiftControls.Capturing = false;
            SunShiftControls.PhoneGamepadFocus = false;
            SunShiftControls.SuppressFrame();
        }

        public void RefreshLocks()
        {
            if (phone == null) phone = GetComponent<SunShiftPhoneUI>();
            for (int i = 0; i < Mathf.Min(phone.tiles.Length, AppNames.Length); i++)
            {
                bool unlocked = IsAppUnlocked((SunShiftPhoneApp)i);
                if (ticketBoard != null)
                {
                    ApplyTicketLock(i, unlocked);
                    continue;
                }
                if (!phone.useScriptLayout)
                {
                    if (authoredLockStates.TryGetValue(i, out bool previous) && previous == unlocked) continue;
                    if (phone.tiles[i] != null)
                    {
                        var glyph = phone.tiles[i].GetComponentInChildren<SunShiftPhoneIcon>(true);
                        if (glyph != null) glyph.SetLocked(!unlocked);
                        ApplyAuthoredLockColor(phone.tiles[i], unlocked);
                        ApplyAuthoredLockColor(glyph, unlocked);
                    }
                    if (i < phone.labels.Length) ApplyAuthoredLockColor(phone.labels[i], unlocked);
                    authoredLockStates[i] = unlocked;
                    continue;
                }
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
                    phone.labels[i].color = unlocked ? Color.white : new Color32(150, 154, 163, 255);
                }
            }
        }

        readonly Dictionary<Graphic, Color> authoredColors = new Dictionary<Graphic, Color>();
        readonly Dictionary<int, bool> authoredLockStates = new Dictionary<int, bool>();

        void ApplyAuthoredLockColor(Graphic graphic, bool unlocked)
        {
            if (graphic == null) return;
            if (!authoredColors.TryGetValue(graphic, out Color original))
            {
                original = graphic.color;
                authoredColors.Add(graphic, original);
            }
            graphic.color = unlocked ? original : Color.Lerp(original, new Color(.3f, .32f, .36f, original.a), .65f);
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
            satelliteFlipped = !satelliteFlipped;
            if (current == SunShiftPhoneApp.Satellite && page != null) ShowSatellite();
            return true;
        }

        [Header("手机音效")]
        public AudioClip phoneClickClip, phoneNotificationClip, phonePaymentClip;
        AudioSource phoneAudio;
        readonly HashSet<Button> soundButtons = new HashSet<Button>();
        int clickSoundFrame = -1;
        void PlayPhoneSound(AudioClip clip)
        {
            if(clip==null) return;
            if(phoneAudio==null)
            {
                phoneAudio=gameObject.AddComponent<AudioSource>();
                phoneAudio.playOnAwake=false;
                phoneAudio.spatialBlend=0f;
            }
            phoneAudio.PlayOneShot(clip);
        }
        void PlayPhoneClick()
        {
            if(clickSoundFrame==Time.frameCount) return;
            clickSoundFrame=Time.frameCount;
            PlayPhoneSound(phoneClickClip);
        }
        void Update()
        {
            soundButtons.RemoveWhere(b=>b==null);
            foreach(var button in GetComponentsInChildren<Button>(true))
                if(soundButtons.Add(button)) button.onClick.AddListener(PlayPhoneClick);
            if (demoPopup != null) return;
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


        bool WaitingForMapUnlock => CompletedOrders >= 1 && !mapUnlocked;
        bool AllDeliveriesCompleted => deliveryTasks != null && deliveryTasks.Length > 0 &&
                                       CompletedOrders >= deliveryTasks.Length;
        bool introductionOrderReleased;
        bool IntroductionOrderReady => introductionOrderReleased;
        bool HasAvailableOrder => IntroductionOrderReady && deliveryStage == 0 && !WaitingForMapUnlock && ActiveDelivery != null &&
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
                rect.gameObject.AddComponent<SunShiftUnreadBadge>();
            }
            if (orderBadge != null) orderBadge.gameObject.SetActive(visible);
        }
        DeliveryTask ActiveDelivery => !AllDeliveriesCompleted && deliveryTasks != null &&
            taskIndex >= 0 && taskIndex < deliveryTasks.Length ? deliveryTasks[taskIndex] : null;

        public void ShowNotification(string message) => ShowAppNotification(message, SunShiftPhoneApp.Food);

        public void ShowAppNotification(string message, SunShiftPhoneApp source, int chatContact = -1, bool payment = false)
        {
            if (source == SunShiftPhoneApp.Chat && chatContact >= 0 && chatContact < Contacts.Length)
                PromoteConversation(chatContact);
            if (source == SunShiftPhoneApp.Store && WaitingForMapUnlock)
            {
                foodHomeUnread = true;
                RefreshFoodHomeBadge();
            }
            if (phone == null) phone = GetComponent<SunShiftPhoneUI>();
            queuedNotifications.Enqueue(new PhoneNotification
            {
                message = message, source = source, chatContact = chatContact, payment = payment
            });
            UpdateNotifications();
        }

        void UpdateNotifications()
        {
            float now = Time.unscaledTime;
            for (int i = visibleNotifications.Count - 1; i >= 0; i--)
            {
                var item = visibleNotifications[i];
                if (now < item.until) continue;
                item.root.gameObject.SetActive(false);
                Destroy(item.root.gameObject);
                visibleNotifications.RemoveAt(i);
            }

            if (queuedNotifications.Count > 0 && now >= nextNotificationAt)
            {
                if (visibleNotifications.Count == 2)
                {
                    var oldest = visibleNotifications[0];
                    oldest.root.gameObject.SetActive(false);
                    Destroy(oldest.root.gameObject);
                    visibleNotifications.RemoveAt(0);
                }
                var item = queuedNotifications.Dequeue();
                PlayPhoneSound(item.payment ? phonePaymentClip : phoneNotificationClip);
                item.startedAt = now;
                item.until = now + 4f;
                item.root = Rect(phone.device, "Notification", 20, 45, 280, 65);
                item.group = item.root.gameObject.AddComponent<CanvasGroup>();
                item.group.blocksRaycasts = false;
                var background = AddPanel(item.root, new Color32(255, 250, 235, 255), true, 12);
                var shadow = background.gameObject.AddComponent<UnityEngine.UI.Shadow>();
                shadow.effectColor = new Color32(38, 25, 17, 145);
                shadow.effectDistance = new Vector2(0, -4);
                shadow.useGraphicAlpha = true;
                var outline = background.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = new Color32(107, 70, 39, 255);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                outline.useGraphicAlpha = true;
                item.button = item.root.gameObject.AddComponent<Button>();
                item.button.targetGraphic = background;
                item.button.onClick.AddListener(() => OpenNotification(item));
                item.button.navigation = new Navigation { mode = Navigation.Mode.None };
                var iconRect = Rect(item.root, "App Icon", 12, 15, 35, 35);
                AddPanel(iconRect, LauncherColor((int)item.source), false, 9);
                var glyph = Rect(iconRect, "Glyph", 4, 4, 27, 27);
                var icon = glyph.gameObject.AddComponent<SunShiftPhoneIcon>();
                icon.SetApp(item.source);
                icon.raycastTarget = false;
                icon.color = TicketInk;
                var text = Rect(item.root, "Message", 58, 5, 210, 55).gameObject.AddComponent<TextMeshProUGUI>();
                text.font = font;
                text.fontSize = 17;
                text.color = new Color32(58, 39, 29, 255);
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                text.text = item.message;
                visibleNotifications.Add(item);
                nextNotificationAt = now + .5f;
            }

            for (int i = 0; i < visibleNotifications.Count; i++)
            {
                var item = visibleNotifications[i];
                item.root.SetAsLastSibling();
                float enter = Mathf.Clamp01((now - item.startedAt) / .32f);
                float ease = 1f - Mathf.Pow(1f - enter, 3);
                float exit = Mathf.Clamp01((item.until - now) / .22f);
                item.group.alpha = ease * exit;
                item.button.interactable = IsAppUnlocked(item.source);
                item.group.blocksRaycasts = item.button.interactable && ease > .9f && exit > .5f;
                // Keep app navigation reachable while a purchase or delivery receipt is showing.
                item.root.anchorMin = item.root.anchorMax = item.root.pivot = new Vector2(0, 1);
                float top = 18f;
                float restingY = -top - i * (item.root.rect.height + 4f);
                float enterY = item.root.rect.height + 8f;
                item.root.anchoredPosition = new Vector2(20, Mathf.Lerp(enterY, restingY, ease) + (1f - exit) * 12f);
            }
        }

        void ClearNotifications()
        {
            queuedNotifications.Clear();
            foreach (var item in visibleNotifications)
            {
                if (item.root == null) continue;
                item.root.gameObject.SetActive(false);
                Destroy(item.root.gameObject);
            }
            visibleNotifications.Clear();
            nextNotificationAt = 0f;
        }

        public void ShowNewOrderNotification()
        {
            chatHomeUnread = true;
            RefreshFoodHomeBadge();
            SetOrderBadge(true);
            ShowNotification("你有新的订单");
        }
        public void ShowPaymentNotification(int amount) => ShowAppNotification($"绿信收款到账 {amount} 元", SunShiftPhoneApp.Chat, payment: true);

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
                if (taskIndex == 1 && !shadowLessonReceived)
                {
                    shadowLessonReceived = true;
                    StartCoroutine(ShowShadowLessonAfterDelay());
                }
                else ShowNotification("已取餐，请前往送达 Box");
            }
            else
            {
                int reward = ActiveDelivery.reward;
                int received = Mathf.Clamp(reward, 0, Mathf.Min(int.MaxValue - Balance, int.MaxValue - DeliveryEarnings));
                Balance += received;
                DeliveryEarnings += received;
                if (CompletedOrders < int.MaxValue) CompletedOrders++;
                deliveryStage = 0;
                taskIndex++;
                PaymentReceived?.Invoke(received);
                ShowPaymentNotification(received);
                if (AllDeliveriesCompleted) ReceiveEndingMessage();
            }
            UpdateDeliveryMarkers();
            pendingOrderNotice = replies[0] >= 0 && HasAvailableOrder;
            if (page != null && current == SunShiftPhoneApp.Food) ShowDelivery();
            SaveProgress();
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

        Color Paper => lightMode ? TicketCream : new Color32(48, 40, 33, 255);
        Color Card => lightMode ? new Color32(243, 228, 199, 255) : new Color32(70, 58, 47, 255);
        Color Ink => lightMode ? TicketInk : TicketCream;
        Color Muted => lightMode ? TicketMuted : new Color32(201, 181, 151, 255);
        Color Accent => new Color32(248, 191, 76, 255);

        public static Color LauncherColor(int index) => index == (int)SunShiftPhoneApp.Checkpoint
            ? new Color32(20, 168, 151, 255) : IconColors[index];

        void OnEnable()
        {
            phone = GetComponent<SunShiftPhoneUI>();
            launcherColor = phone.screen != null ? phone.screen.color : Color.clear;
            lightMode = PlayerPrefs.GetInt(Preferences + "Light", 1) != 0;
            font = SunShiftPhoneTypography.Font;
            InstallTicketSkin();
            HideTicketPages();
            RefreshLocks();
            phone.AppTapped += OpenApp;
            UpdateDeliveryMarkers();
            pendingIntroNotice = bossUnread && replies[0] < 0;
            introNoticeDelayRemaining = 1f;
            pendingOrderNotice = replies[0] >= 0 && HasAvailableOrder;
        }

        void OnDisable()
        {
            CloseDemoCompletion();
            StopAllCoroutines();
            foreach (var marker in markerStates)
                if (marker.Key != null) marker.Key.SetActive(marker.Value);
            markerStates.Clear();
            ClearNotifications();
            if (orderBadge != null) Destroy(orderBadge.gameObject);
            if (storeBadge != null) Destroy(storeBadge.gameObject);
            if (chatBadge != null) Destroy(chatBadge.gameObject);
            affordableApps = 0;
            pendingStoreNotice = false;
            enlargePhoneAt = float.PositiveInfinity;
            orderNoticeNotBefore = 0f;
            showOrderOverChat = false;
            phone.AppTapped -= OpenApp;
            foreach (var item in authoredColors)
                if (item.Key != null) item.Key.color = item.Value;
            authoredColors.Clear();
            authoredLockStates.Clear();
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
            if (demoPopup != null) return;
            if (SunShiftSceneTransition.IsRunning || SunShiftPauseMenu.IsPaused) return;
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
            RefreshTicketSummary();
            RefreshMap();
            RefreshStoreAvailability();
            RefreshChatBadge();
            if (Time.unscaledTime >= enlargePhoneAt)
            {
                enlargePhoneAt = float.PositiveInfinity;
                phone.SetEnlarged(true);
            }
            if (pendingIntroNotice) introNoticeDelayRemaining -= Time.unscaledDeltaTime;
            if (pendingIntroNotice && introNoticeDelayRemaining <= 0f && page == null && !SunShiftKeySettingsUI.IsOpen)
            {
                pendingIntroNotice = false;
                ShowAppNotification("你收到一条绿信信息", SunShiftPhoneApp.Chat, 0);
                enlargePhoneAt = Time.unscaledTime + .65f;
            }
            else if (replies[0] >= 0 && pendingOrderNotice &&
                     Time.unscaledTime >= orderNoticeNotBefore &&
                     (page == null || showOrderOverChat))
            {
                pendingOrderNotice = false;
                showOrderOverChat = false;
                orderNoticeNotBefore = 0f;
                if (HasAvailableOrder) ShowNewOrderNotification();
            }
            else if (replies[0] >= 0 && pendingStoreNotice && !SunShiftKeySettingsUI.IsOpen)
            {
                pendingStoreNotice = false;
                ShowAppNotification("有可解锁的新内容", SunShiftPhoneApp.Store);
            }
            RefreshFoodHomeBadge();
            UpdateNotifications();
            if (page == null) return;
            FitPage();
            if (clock != null) RefreshClockReadout();
            if (current == SunShiftPhoneApp.Camera && Time.unscaledTime >= nextPreview)
            {
                nextPreview = Time.unscaledTime + .2f;
                RefreshViewfinder();
            }
        }

        void ApplyPreferences()
        {
            if (phone.screen != null && ticketBoard == null)
                phone.screen.color = lightMode ? Paper : launcherColor;
        }

        void OpenApp(int index)
        {
            if (!isActiveAndEnabled || phone.device == null || index < 0 || index >= AppNames.Length) return;
            if (!IsAppUnlocked((SunShiftPhoneApp)index))
            { ShowAppNotification("应用尚未解锁", (SunShiftPhoneApp)index); return; }
            current = (SunShiftPhoneApp)index;
            if (purchasedAppBadges.TryGetValue(current, out var purchasedBadge) && purchasedBadge != null)
                purchasedBadge.SetActive(false);
            switch (current)
            {
                case SunShiftPhoneApp.Store: ShowStore(); break;
                case SunShiftPhoneApp.Fitness: ShowFitness(); break;
                case SunShiftPhoneApp.Satellite: ShowSatellite(); break;
                case SunShiftPhoneApp.Clock: ShowClock(); break;
                case SunShiftPhoneApp.Settings: ShowSettings(); break;
                case SunShiftPhoneApp.Weather: ShowWeather(); break;
                case SunShiftPhoneApp.Chat: ShowChatList(); break;
                case SunShiftPhoneApp.Browser: ShowMap(); break;
                case SunShiftPhoneApp.Camera: ShowCamera(); break;
                case SunShiftPhoneApp.Food:
                    pendingOrderNotice = false;
                    showOrderOverChat = false;
                    orderNoticeNotBefore = 0f;
                    SetOrderBadge(false);
                    ShowDelivery();
                    break;
                case SunShiftPhoneApp.Photos: ShowPhotos(photos.Count - 1); break;
            }
        }

        void ShowClock()
        {
            string state = stopwatchRunning ? "clockRun" : stopwatchTotal > 0 ? "clockPause" : "clock";
            var view = OpenDesignedState(SunShiftPhoneApp.Clock, state);
            clock = view.Text("当前游戏时间");
            stopwatch = view.Text("秒表显示");
            RefreshClockReadout();
            view.Bind(stopwatchRunning ? "暂停" : "开始", () =>
            {
                if (stopwatchRunning) stopwatchTotal += Time.unscaledTime - stopwatchStart;
                else stopwatchStart = Time.unscaledTime;
                stopwatchRunning = !stopwatchRunning;
                ShowClock();
            });
            view.Bind("重置", () =>
            {
                stopwatchTotal = 0;
                stopwatchStart = Time.unscaledTime;
                ShowClock();
            });
        }

        void RefreshClockReadout()
        {
            clock.text = phone.GameTime.ToString(@"hh\:mm\:ss");
            float elapsed = stopwatchTotal + (stopwatchRunning ? Time.unscaledTime - stopwatchStart : 0);
            stopwatch.text = TimeSpan.FromSeconds(elapsed).ToString(elapsed < 3600 ? @"mm\:ss\.ff" : @"hh\:mm\:ss");
        }

        void ShowSettings()
        {
            var view = OpenDesignedState(SunShiftPhoneApp.Settings, lightMode ? "settings" : "settingsDark");
            view.Bind("切换主题", () =>
            {
                lightMode = !lightMode;
                PlayerPrefs.SetInt(Preferences + "Light", lightMode ? 1 : 0);
                PlayerPrefs.Save();
                ApplyPreferences();
                ShowSettings();
            });
            view.Bind("切换手机大小", () => phone.SetEnlarged(!phone.IsEnlarged));
            view.Bind("按键设置", () =>
            {
                ClosePage();
                SunShiftKeySettingsUI.Open(ShowSettings);
            });
        }

        void ShowWeather()
        {
            var view = OpenDesignedState(SunShiftPhoneApp.Weather, "weather");
            SetShortcutLabel(view.Text("旋转操作按键"), Shortcut(SunShiftAction.SunLeft) + "  " + Shortcut(SunShiftAction.SunRight));
        }

        void ShowFitness()
        {
            var view = OpenDesignedState(SunShiftPhoneApp.Fitness, "fitness");
            SetShortcutLabel(view.Text("翻滚操作按键"), Shortcut(SunShiftAction.Roll));
        }

        void ShowSatellite()
        {
            var view = OpenDesignedState(SunShiftPhoneApp.Satellite, satelliteFlipped ? "satelliteFlip" : "satellite");
            SetShortcutLabel(view.Text("快捷键"), "快捷键  " + Shortcut(SunShiftAction.Satellite));
            view.Bind("切换太阳方向", () => UseSatellite());
        }

        static string Shortcut(SunShiftAction action)
        {
            var key = SunShiftControls.Binding(action, SunShiftControls.GamepadActive);
            return key == KeyCode.Space ? "空格" : SunShiftControls.KeyLabel(key);
        }

        static void SetShortcutLabel(Text label, string value)
        {
            if (!label.enableAutoSizing)
            {
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = label.fontSizeMax * .45f;
                label.enableAutoSizing = true;
            }
            label.text = value;
        }

        void PromoteConversation(int contact)
        {
            conversationOrder.Remove(contact);
            conversationOrder.Insert(0, contact);
            if (chatListVisible) ShowChatList();
        }

        static readonly string[] ChatStates = { "bossIntro", "mom", "landlord", "xiaoyu", "riders", "yuxia" };
        int chatVisit;

        bool IsChatUnread(int contact) =>
            (contact == 0 && bossUnread) || (contact == ShadowLessonContact && shadowLessonUnread);

        void ShowChatList()
        {
            ++chatVisit;
            var layout = OpenDesignedState(SunShiftPhoneApp.Chat, shadowLessonReceived ? "chatEnd" : "chat");
            chatListVisible = true;

            // Use the slots positioned on the authored Canvas, even after the inbox has been reordered.
            var slots = new List<float>(Contacts.Length);
            foreach (int contact in conversationOrder)
            {
                if (contact == ShadowLessonContact && !shadowLessonReceived) continue;
                var row = (RectTransform)layout.Button(Contacts[contact]).transform;
                slots.Add(row.anchoredPosition.y);
            }
            slots.Sort((a, b) => b.CompareTo(a));

            int index = 0, unread = 0;
            foreach (int contact in conversationOrder)
            {
                if (contact == ShadowLessonContact && !shadowLessonReceived) continue;
                string name = Contacts[contact];
                var row = (RectTransform)layout.Button(name).transform;
                row.anchoredPosition = new Vector2(row.anchoredPosition.x, slots[index++]);
                string preview = contact == 0 && endingReceived ? EndingMessage :
                    replies[contact] < 0 ? Messages[contact] : FollowUps[contact];
                row.Find("内容").GetComponent<Text>().text = preview.Length > 13 ? preview.Substring(0, 13) + "…" : preview;
                bool isUnread = IsChatUnread(contact);
                if (isUnread) unread++;
                row.Find("未读点").gameObject.SetActive(isUnread);
                layout.Bind(name, () => ShowConversation(contact));
            }
            string readStatus = unread > 0 ? $"{unread} 条未读" : "全部已读";
            layout.Text("收件摘要").text = $"{slots.Count} 个会话  ·  {readStatus}";
        }

        void ShowConversation(int contact)
        {
            if (contact < 0 || contact >= Contacts.Length || (contact == ShadowLessonContact && !shadowLessonReceived)) return;
            if (contact == ShadowLessonContact) shadowLessonUnread = false;
            if (contact == 0)
            {
                bossUnread = false;
                pendingIntroNotice = false;
            }

            int visit = ++chatVisit;
            bool ending = contact == 0 && endingReceived;
            bool answered = replies[contact] >= 0;
            string key = ending ? "boss" : ChatStates[contact] + (answered ? "Reply" : "");
            var layout = OpenDesignedState(SunShiftPhoneApp.Chat, key, ShowChatList);
            var first = layout.Text("对方发来的文字");
            first.maxVisibleCharacters = int.MaxValue;
            first.text = ending ? EndingMessage : Messages[contact];

            if (ending)
            {
                layout.Text("我发出的文字").text = Replies[contact];
                var enter = layout.Button("进入核心区");
                layout.Bind("进入核心区", () =>
                {
                    if (endingAccepted || visit != chatVisit) return;
                    if (!ShowDemoCompletion()) return;
                    endingAccepted = true;
                    SaveProgress();
                    enter.interactable = false;
                });
                enter.interactable = !endingAccepted && endingShown;
                if (!endingShown)
                {
                    endingShown = true;
                    StartCoroutine(RevealChatMessage(first, visit, () =>
                    {
                        if (visit == chatVisit && enter != null) enter.interactable = !endingAccepted;
                    }));
                }
                return;
            }

            if (!answered)
            {
                layout.Text("预设回复").text = Replies[contact];
                var send = layout.Button("点此发送预设回复");
                layout.Bind("点此发送预设回复", () =>
                {
                    if (!send.interactable || visit != chatVisit || replies[contact] >= 0) return;
                    replies[contact] = contact;
                    SaveProgress();
                    ShowConversation(contact);
                });
                send.interactable = firstMessageShown[contact];
                if (!firstMessageShown[contact])
                {
                    firstMessageShown[contact] = true;
                    StartCoroutine(RevealChatMessage(first, visit, () =>
                    {
                        if (visit == chatVisit && send != null) send.interactable = true;
                    }));
                }
                return;
            }

            layout.Text("我发出的文字").text = Replies[contact];
            var followUp = layout.Text("对方发来的文字", 1);
            followUp.text = FollowUps[contact];
            followUp.maxVisibleCharacters = int.MaxValue;
            if (followUpShown[contact])
            {
                if (contact == ShadowLessonContact) ShowShadowLessonMapReply(layout);
                return;
            }
            followUpShown[contact] = true;
            PromoteConversation(contact);
            StartCoroutine(RevealChatMessage(followUp, visit, () =>
            {
                if (contact == ShadowLessonContact && visit == chatVisit) ShowShadowLessonMapReply(layout);
                if (contact != 0 || endingReceived) { SaveProgress(); return; }
                introductionOrderReleased = true;
                pendingOrderNotice = HasAvailableOrder;
                orderNoticeNotBefore = Time.unscaledTime;
                showOrderOverChat = true;
                SaveProgress();
            }));
        }

        void ShowShadowLessonMapReply(SunShiftPhoneAppLayout layout)
        {
            var existing = layout.ActiveState.Find("Map Reply Shortcut");
            if (existing != null) return;
            var state = Array.Find(layout.states, s => s.key == "yuxia");
            foreach (var elementName in new[] { "回复区分隔", "回复区说明", "回复便签底影", "回复便签", "寄出回复" })
            {
                var original = state.root.Find(elementName);
                if (original == null) continue;
                var decoration = Instantiate(original.gameObject, layout.ActiveState, false);
                decoration.name = "Map Reply " + elementName;
                decoration.SetActive(true);
                foreach (var graphic in decoration.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
            }
            var template = Array.Find(state.root.GetComponentsInChildren<Button>(true),
                b => b.name == "点此发送预设回复");
            var button = Instantiate(template, layout.ActiveState, false);
            button.name = "Map Reply Shortcut";
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => OpenApp((int)SunShiftPhoneApp.Browser));
            button.interactable = true;
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
                label.text = "[前往地图软件]";
            button.gameObject.SetActive(true);
            var textTemplate = Array.Find(state.root.GetComponentsInChildren<TMP_Text>(true),
                t => t.name == "预设回复");
            if (textTemplate != null)
            {
                var replyText = Instantiate(textTemplate, layout.ActiveState, false);
                replyText.name = "Map Reply Text";
                replyText.text = "[前往地图软件]";
                replyText.maxVisibleCharacters = int.MaxValue;
                replyText.raycastTarget = false;
                replyText.gameObject.SetActive(true);
                replyText.transform.SetAsLastSibling();
            }
        }

        IEnumerator ShowShadowLessonAfterDelay()
        {
            yield return new WaitForSeconds(2f);
            shadowLessonUnread = true;
            RefreshChatBadge();
            ShowAppNotification("林雨霞发来一条绿信信息", SunShiftPhoneApp.Chat, ShadowLessonContact);
            SaveProgress();
        }

        void ReceiveEndingMessage()
        {
            if (endingReceived) return;
            endingReceived = true;
            endingAccepted = endingShown = false;
            bossUnread = true;
            pendingIntroNotice = pendingOrderNotice = false;
            replies[0] = 0;
            firstMessageShown[0] = followUpShown[0] = true;
            SetOrderBadge(false);
            ShowAppNotification("林老板发来一条绿信信息", SunShiftPhoneApp.Chat, 0);
        }

        bool ownsDemoPopup;
        Button demoConfirm;
        RectTransform demoBackdrop;

        bool ShowDemoCompletion()
        {
            if (demoPopup != null) return true;
            var canvas = phone.GetComponentInParent<Canvas>().rootCanvas;
            demoPopup = canvas.transform.Find("DemoEnding") as RectTransform;
            ownsDemoPopup = demoPopup == null;
            if (ownsDemoPopup)
            {
                var prefab = Resources.Load<GameObject>("SunShift/PhoneArt/DemoEnding");
                if (prefab == null)
                {
                    Debug.LogError("找不到终章回执预制体 DemoEnding。", this);
                    return false;
                }
                demoPopup = (RectTransform)Instantiate(prefab, canvas.transform, false).transform;
            }
            demoConfirm = Array.Find(demoPopup.GetComponentsInChildren<Button>(true), b => b.name == "确定");
            if (demoConfirm == null)
            {
                Debug.LogError("终章回执缺少「确定」按钮。", demoPopup);
                if (ownsDemoPopup) Destroy(demoPopup.gameObject);
                demoPopup = null;
                return false;
            }
            demoPreviousTimeScale = Time.timeScale;
            demoPreviousCapture = SunShiftControls.Capturing;
            Time.timeScale = 0f;
            SunShiftControls.Capturing = true;
            demoBackdrop = Rect(canvas.transform, "终章背景", 0, 0, 0, 0);
            demoBackdrop.anchorMin = Vector2.zero;
            demoBackdrop.anchorMax = Vector2.one;
            demoBackdrop.offsetMin = demoBackdrop.offsetMax = Vector2.zero;
            var background = demoBackdrop.gameObject.AddComponent<Image>();
            background.color = new Color32(64, 76, 64, 255);
            background.raycastTarget = true;
            demoPopup.SetAsLastSibling();
            demoPopup.gameObject.SetActive(true);
            FitDemoCompletion();
            demoConfirm.navigation = new Navigation { mode = Navigation.Mode.None };
            demoConfirm.onClick.AddListener(ReturnToMainMenuAfterDemo);
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null) events.SetSelectedGameObject(demoConfirm.gameObject);
            return true;
        }

        void OnRectTransformDimensionsChange()
        {
            if (demoPopup != null) FitDemoCompletion();
        }

        void FitDemoCompletion()
        {
            var size = ((RectTransform)demoPopup.parent).rect.size;
            var design = new Vector2(1920, 1080);
            demoPopup.anchorMin = demoPopup.anchorMax = demoPopup.pivot = Vector2.one * .5f;
            demoPopup.anchoredPosition = Vector2.zero;
            demoPopup.sizeDelta = design;
            demoPopup.localScale = Vector3.one * Mathf.Min(size.x / design.x, size.y / design.y);
        }

        void ReturnToMainMenuAfterDemo()
        {
            if (demoPopup == null || SunShiftSceneTransition.IsRunning) return;
            float previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            if (!SunShiftSceneTransition.LoadScene("Assets/SunShift/Scenes/SunShiftMainMenu.unity", .35f, .6f))
            {
                Time.timeScale = previousTimeScale;
                Debug.LogError("无法返回开始界面，请检查 SunShiftMainMenu 是否已加入构建列表。", this);
                return;
            }

            CloseDemoCompletion();
            SunShiftControls.Capturing = false;
            SunShiftControls.MenuOpen = false;
            SunShiftControls.PhoneGamepadFocus = false;
            // The transition owns the clock until the menu finishes loading.
            Time.timeScale = 0f;
        }

        void CloseDemoCompletion()
        {
            if (demoPopup == null) return;
            if (demoConfirm != null) demoConfirm.onClick.RemoveListener(ReturnToMainMenuAfterDemo);
            demoConfirm = null;
            demoPopup.gameObject.SetActive(false);
            if (ownsDemoPopup) Destroy(demoPopup.gameObject);
            demoPopup = null;
            if (demoBackdrop != null)
            {
                demoBackdrop.gameObject.SetActive(false);
                Destroy(demoBackdrop.gameObject);
                demoBackdrop = null;
            }
            Time.timeScale = demoPreviousTimeScale;
            SunShiftControls.Capturing = demoPreviousCapture;
            SunShiftControls.SuppressFrame();
        }

        IEnumerator RevealChatMessage(Text message, int visit, Action completed)
        {
            message.ForceMeshUpdate();
            int characterCount = message.textInfo.characterCount;
            message.maxVisibleCharacters = 0;
            float elapsed = 0f;
            // Authored text survives page changes. An old reveal must never overwrite a reopened conversation.
            while (message != null && message.isActiveAndEnabled && visit == chatVisit &&
                   message.maxVisibleCharacters < characterCount)
            {
                if (!SunShiftPauseMenu.IsPaused && !SunShiftCaughtUI.IsCaught && !SunShiftSceneTransition.IsRunning)
                {
                    elapsed += Time.unscaledDeltaTime;
                    message.maxVisibleCharacters = Mathf.Min(characterCount,
                        Mathf.FloorToInt(elapsed / Mathf.Max(.01f, chatCharacterInterval)));
                }
                yield return null;
            }
            completed?.Invoke();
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
            string state = photos.Count == 0 ? "camera" : photos.Count == 1 ? "captured" : "captured2";
            var layout = OpenDesignedState(SunShiftPhoneApp.Camera, state);
            viewfinder = new RenderTexture(512, 384, 24) { name = "Phone Viewfinder" };
            DisplayGamePhoto(layout.Picture("本局街景照片"), viewfinder);
            cameraStatus = layout.Text(photos.Count == 0 ? "取景器标题" : "保存反馈");
            cameraStatus.text = CameraCaption();
            layout.Bind("拍照", TakePhoto);
            layout.Bind("查看相册", () => OpenApp((int)SunShiftPhoneApp.Photos));
            nextPreview = 0;
        }

        string CameraCaption() =>
            photos.Count == 0 ? "游戏场景取景" : $"已保存 · 本局相册 {photos.Count}/{MaxPhotos}";

        static void DisplayGamePhoto(RawImage picture, Texture texture)
        {
            // The viewfinder and the saved image share the same full 4:3 capture.
            picture.uvRect = new Rect(0, 0, 1, 1);
            picture.texture = texture;
        }

        void RefreshViewfinder()
        {
            if (viewfinder == null) return;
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
            if (!hasPreview) cameraStatus.text = CameraCaption();
            hasPreview = true;
        }

        void TakePhoto()
        {
            RefreshViewfinder();
            if (!hasPreview) return;
            var previous = RenderTexture.active;
            var photo = new Texture2D(viewfinder.width, viewfinder.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = viewfinder;
                photo.ReadPixels(new Rect(0, 0, viewfinder.width, viewfinder.height), 0, 0);
                photo.Apply(false, true);
            }
            catch
            {
                Destroy(photo);
                throw;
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
            if (photos.Count <= 2) ShowCamera();
            else cameraStatus.text = CameraCaption();
        }

        void ShowPhotos(int index)
        {
            if (photos.Count == 0)
            {
                var empty = OpenDesignedState(SunShiftPhoneApp.Photos, "albumEmpty");
                empty.Bind("打开相机", () => OpenApp((int)SunShiftPhoneApp.Camera));
                return;
            }
            index = Mathf.Clamp(index, 0, photos.Count - 1);
            string state = photos.Count == 1 ? "albumOnly" : index == 0 ? "albumPhoto"
                : index == photos.Count - 1 ? "albumLast" : "albumMiddle";
            var layout = OpenDesignedState(SunShiftPhoneApp.Photos, state);
            DisplayGamePhoto(layout.Picture("本局街景照片"), photos[index]);
            layout.Text("照片序号").text = $"{index + 1} / {photos.Count}";
            if (index > 0) layout.Bind("上一张", () => ShowPhotos(index - 1));
            if (index + 1 < photos.Count) layout.Bind("下一张", () => ShowPhotos(index + 1));
        }

        void EnterPage(Action previousPage = null, RectTransform existingPage = null)
        {
            ClosePage();
            back = previousPage;
            page = existingPage;
            if (page == null)
            {
                page = Rect(phone.device, "Phone App Page", 0, 0, Width, Height);
                page.anchorMin = page.anchorMax = Vector2.zero;
            }
            page.SetAsLastSibling();
            SunShiftControls.MenuOpen = true;
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null) events.SetSelectedGameObject(null);
            phone.LauncherVisible = false;
            phone.ApplyLayout();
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
            homeButton = Control("主屏幕", 82, 466, 116, 40, ReturnHome);
            FitPage();
        }

        void ReturnHome()
        {
            if (current == SunShiftPhoneApp.Food) foodHomeUnread = false;
            if (current == SunShiftPhoneApp.Chat) chatHomeUnread = false;
            ClosePage();
        }

        void ClosePage()
        {
            chatListVisible = false;
            homeButton = null;
            if (foodHomeBadge != null && openTicketView != null) Destroy(foodHomeBadge.gameObject);
            foodHomeBadge = null;
            SunShiftControls.MenuOpen = phone != null && phone.IsEnlarged;
            if (SunShiftControls.Capturing) SunShiftControls.SuppressFrame();
            SunShiftControls.Capturing = false;
            if (page != null)
            {
                page.gameObject.SetActive(false);
                if (openTicketView == null) Destroy(page.gameObject);
                else
                {
                    openTicketView.Unbind();
                    openTicketView = null;
                    if (ticketBoard != null) ticketBoard.gameObject.SetActive(true);
                }
                page = null;
            }
            back = null;
            clock = stopwatch = cameraStatus = mapInfo = null;
            cityMap = null;
            mapTargetLabel = null;
            if (ticketBackground != null)
            {
                ticketBackground.texture = homeArt;
                ticketBackground.color = Color.white;
            }
            phone.LauncherVisible = true;
            if (phone.isActiveAndEnabled) phone.ApplyLayout();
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
            if (openTicketView != null)
            {
                SyncPageStatus(openTicketView);
                return;
            }
            if (ticketBoard != null)
            {
                // Frame regular apps inside the same printed screen as the four illustrated pages.
                page.anchorMin = page.anchorMax = page.pivot = new Vector2(0, 1);
                var artScale = ticketBoard.localScale;
                page.anchoredPosition = new Vector2(44 * artScale.x, -110 * artScale.y);
                page.localScale = new Vector3(392f / Width * artScale.x, 392f / Width * artScale.y, 1);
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

        Button Control(string content, float x, float y, float width, float height, Action click, bool primary = false)
        {
            var rect = Rect(page, content, x, y, width, height);
            var image = AddPanel(rect, primary ? Accent : Card, true, 9);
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
                Label(content, x + 5, y, width - 10, height, 16, primary ? (Color)TicketInk : Ink, TextAnchor.MiddleCenter);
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

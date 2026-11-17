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
            { "Clock", "Settings", "Weather", "WeChat", "Browser", "Camera", "Meituan", "Photos" };

        static readonly string[] AppNames =
            { "时钟", "设置", "天气", "微信", "浏览器", "相机", "美团", "相册" };

        static readonly Color32[] IconColors =
        {
            new Color32(49, 58, 81, 255), new Color32(101, 112, 137, 255),
            new Color32(40, 119, 224, 255), new Color32(19, 144, 84, 255),
            new Color32(58, 88, 216, 255), new Color32(62, 70, 90, 255),
            new Color32(240, 180, 25, 255), new Color32(177, 68, 133, 255)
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
        Text clockDate;
        Text stopwatch;
        Text cameraStatus;
        float stopwatchStart;
        float stopwatchTotal;
        bool stopwatchRunning;
        bool use24Hours;
        bool lightMode;
        int district;
        int mealOrder = -1;
        RenderTexture viewfinder;
        Camera previewCamera;
        float nextPreview;
        bool hasPreview;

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
            use24Hours = PlayerPrefs.GetInt(Preferences + "24Hour", 1) != 0;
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
            phone.AppTapped += OpenApp;
        }

        void OnDisable()
        {
            phone.AppTapped -= OpenApp;
            phone.ClockFormat = "HH:mm";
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
            if (page == null) return;
            FitPage();
            if (clock != null)
            {
                var now = DateTime.Now;
                clock.text = now.ToString(use24Hours ? "HH:mm:ss" : "hh:mm:ss tt");
                clockDate.text = now.ToString("yyyy年M月d日");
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
            phone.ClockFormat = use24Hours ? "HH:mm" : "hh:mm tt";
            if (phone.screen != null)
                phone.screen.color = lightMode ? new Color32(47, 69, 112, 255) : launcherColor;
        }

        void OpenApp(int index)
        {
            if (!isActiveAndEnabled || phone.device == null || index < 0 || index >= AppNames.Length) return;
            current = (SunShiftPhoneApp)index;
            switch (current)
            {
                case SunShiftPhoneApp.Clock: ShowClock(); break;
                case SunShiftPhoneApp.Settings: ShowSettings(); break;
                case SunShiftPhoneApp.Weather: ShowWeather(); break;
                case SunShiftPhoneApp.Chat: ShowChatList(); break;
                case SunShiftPhoneApp.Browser: ShowBookmarks(); break;
                case SunShiftPhoneApp.Camera: ShowCamera(); break;
                case SunShiftPhoneApp.Food: ShowMeals(); break;
                case SunShiftPhoneApp.Photos: ShowPhotos(photos.Count - 1); break;
            }
        }

        void ShowClock()
        {
            BeginPage("本地时间");
            Panel(Inset, 118, ContentWidth, 107, Card);
            clock = Label("", Inset, 125, ContentWidth, 67, 35, Ink, TextAnchor.MiddleCenter);
            clockDate = Label("", Inset, 186, ContentWidth, 28, 15, Muted, TextAnchor.MiddleCenter);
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
            Control(use24Hours ? "时间格式  ·  24 小时" : "时间格式  ·  12 小时", Inset, 178, ContentWidth, 48, () =>
            {
                use24Hours = !use24Hours;
                PlayerPrefs.SetInt(Preferences + "24Hour", use24Hours ? 1 : 0);
                PlayerPrefs.Save();
                ApplyPreferences();
                ShowSettings();
            });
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
            clock = clockDate = stopwatch = cameraStatus = null;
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

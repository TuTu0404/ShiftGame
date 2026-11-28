using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SunShift.Editor
{
    public static class SunShiftMainMenuBuilder
    {
        public const string ScenePath = "Assets/SunShift/Scenes/SunShiftMainMenu.unity";
        static readonly Color Ink = new Color32(73, 51, 40, 255);
        static readonly Color Cream = new Color32(255, 246, 227, 255);
        static readonly Color Muted = new Color32(138, 113, 91, 255);

        public static void Build(string gameplayScene)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new System.InvalidOperationException("主菜单场景已存在，请直接编辑。");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            new GameObject("Directional Light", typeof(Light)).GetComponent<Light>().type = LightType.Directional;
            var host = new GameObject("Main Menu UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(SunShiftMainMenu));
            host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var controller = host.GetComponent<SunShiftMainMenu>();
            controller.gameplayScene = gameplayScene;
            ApplyWarmTheme(controller);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene(gameplayScene, true)
            };
            foreach (var existing in EditorBuildSettings.scenes)
                if (existing.path != ScenePath && existing.path != gameplayScene) scenes.Add(existing);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // Edits only the authored UI hierarchy, preserving scene references and transition settings.
        public static void ApplyWarmTheme(SunShiftMainMenu controller)
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("请先退出运行模式。");
            var poster = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SunShift/UI/Posters/shift.png");
            var settingsSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/SunShift/UI/UI_Rounded.png");
            var ticket = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SunShift/UI/StartTicket.png");
            var courier = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SunShift/UI/StartCourier.png");
            if (poster == null || ticket == null || courier == null || settingsSprite == null)
                throw new System.InvalidOperationException("开始菜单的海报、派送票、骑手贴纸或设置面板素材缺失。");
            Undo.RegisterFullObjectHierarchyUndo(controller.gameObject, "应用 SunShift 暖阳菜单");
            foreach (string name in new[] { "Background", "Menu Layout" })
            {
                var old = controller.transform.Find(name);
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            }
            var scaler = controller.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            controller.roundedSprite = settingsSprite;
            var bg = Rect(controller.transform, "Background", 0, 0, 1920, 1080);
            bg.anchorMin = bg.anchorMax = bg.pivot = Vector2.one * .5f;
            Art(bg, poster);
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = (float)poster.width / poster.height;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var layout = Rect(controller.transform, "Menu Layout", 0, 0, 0, 0);
            controller.menuLayout = layout.gameObject;
            layout.anchorMin = Vector2.zero; layout.anchorMax = Vector2.one;
            layout.offsetMin = layout.offsetMax = Vector2.zero;
            Label(layout, "SUNSHIFT", 64, 48, 125, 30, 22, Cream, true);
            Label(layout, "鼠鼠配送 · 今日营业", 192, 53.5f, 205, 20, 16, Cream, true);
            var tagline = Label(layout, "阳光会转弯。送餐不能迟到。", 64, 0, 368, 31, 26, Cream, true);
            tagline.rectTransform.anchorMin = tagline.rectTransform.anchorMax = new Vector2(0, 0);
            tagline.rectTransform.anchoredPosition = new Vector2(64, 110);
            var card = Rect(layout, "Menu Card", 0, 0, 440, 374);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(1, 0);
            card.anchoredPosition = new Vector2(-56, 131);
            Art(card, ticket);
            Art(Rect(card, "骑手贴纸", 284, -38, 154, 143), courier);
            Label(card, "鼠鼠派送单", 58, 13, 91, 18, 15, new Color32(255, 247, 222, 255), true);
            var heading = Label(card, "准时送达！", 29, 50, 230, 49, 41, Ink, true);
            heading.rectTransform.localRotation = Quaternion.Euler(0, 0, 2);
            Label(card, "穿过街区，借着阴影出发。", 32, 103, 235, 20, 17, Muted);
            controller.startButton = TicketButton(card, "开始游戏", 25, 143, 389, 72, 30, 0);
            controller.settingsButton = TicketButton(card, "按键设置", 28, 238, 182, 48, 19, 10);
            controller.quitButton = TicketButton(card, "退出游戏", 225, 237, 183, 48, 19, 10);
            Label(card, "ENTER 确认   ·   ↑ ↓ 选择", 35, 321, 235, 20, 14, Muted);
            controller.status = Label(layout, "", 0, 0, 620, 40, 20, Cream);
            controller.status.rectTransform.anchorMin = controller.status.rectTransform.anchorMax = controller.status.rectTransform.pivot = new Vector2(1, 0);
            controller.status.rectTransform.anchoredPosition = new Vector2(-56, 54);
            controller.status.alignment = TextAlignmentOptions.Right;
            var nav = new Navigation { mode = Navigation.Mode.Explicit };
            var buttons = new[] { controller.startButton, controller.settingsButton, controller.quitButton };
            for (int i = 0; i < buttons.Length; i++)
            {
                nav.selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length];
                nav.selectOnDown = buttons[(i + 1) % buttons.Length];
                nav.selectOnLeft = i == 0 ? null : buttons[i == 1 ? 2 : 1];
                nav.selectOnRight = nav.selectOnLeft;
                buttons[i].navigation = nav;
            }
            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        static void Art(RectTransform rect, Texture2D texture)
        {
            var art = rect.gameObject.AddComponent<RawImage>();
            art.texture = texture;
            art.raycastTarget = false;
        }
        static TMP_Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color color, bool bold = false)
        {
            var t = Rect(parent, value, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = SunShiftPhoneTypography.Font; t.text = value; t.fontSize = size; t.color = color;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.enableWordWrapping = false;
            t.alignment = TextAlignmentOptions.Left; t.raycastTarget = false; return t;
        }
        static Button TicketButton(Transform parent, string value, float x, float y, float width, float height, int size, float labelOffset)
        {
            var r = Rect(parent, value, x, y, width, height);
            var hit = r.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = false;
            var label = Label(r, value, labelOffset, 0, width, height, size, Ink, true);
            label.alignment = TextAlignmentOptions.Center;
            float lineWidth = size * value.Length;
            var line = Rect(r, "选中下划线", (width - lineWidth) / 2 + labelOffset, (height + size) / 2 + 2, lineWidth, 2);
            var focus = line.gameObject.AddComponent<Image>();
            focus.raycastTarget = false;
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = focus;
            var colors = button.colors;
            colors.normalColor = colors.disabledColor = Color.clear;
            colors.selectedColor = colors.highlightedColor = Ink;
            colors.pressedColor = new Color32(176, 83, 39, 255);
            colors.fadeDuration = .08f;
            button.colors = colors;
            return button;
        }
    }
}

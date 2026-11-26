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

        public static void Build(string gameplayScene)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new System.InvalidOperationException("主菜单场景已存在，请直接编辑。");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 25, 39, 255);
            var lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.GetComponent<Light>().type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(45, -30, 0);
            var host = new GameObject("Main Menu UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(SunShiftMainMenu));
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var controller = host.GetComponent<SunShiftMainMenu>();
            controller.gameplayScene = gameplayScene;
            var background = Rect(host.transform, "Background", 0, 0, 0, 0);
            background.anchorMin = Vector2.zero; background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            background.gameObject.AddComponent<Image>().color = new Color32(16, 25, 39, 255);
            var stage = Rect(host.transform, "Menu Layout", 0, 0, 1920, 1080);
            stage.anchorMin = stage.anchorMax = stage.pivot = Vector2.one * .5f;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/SunShift/UI/UI_Rounded.png");
            var sun = Rect(stage, "Sun", 1110, 170, 580, 580).gameObject.AddComponent<SunShiftMenuSunGraphic>();
            sun.color = new Color32(238, 177, 71, 255);
            sun.raycastTarget = false;
            Image(stage, "Horizon", 880, 800, 1040, 280, new Color32(26, 41, 56, 255), null, 0);
            int[] heights = { 190, 310, 250, 400, 230, 330 };
            for (int i = 0; i < heights.Length; i++)
            {
                float x = 910 + i * 168;
                Image(stage, "City Building", x, 800 - heights[i], 132, heights[i],
                    i % 2 == 0 ? new Color32(32, 52, 68, 255) : new Color32(23, 39, 57, 255), null, 0);
                for (int row = 0; row < heights[i] / 55 - 1; row++)
                    for (int col = 0; col < 3; col++)
                        Image(stage, "Window", x + 20 + col * 34, 824 - heights[i] + row * 48, 12, 20,
                            new Color32(72, 93, 104, 255), null, 0);
            }
            Image(stage, "Street", 880, 820, 1040, 80, new Color32(41, 58, 72, 255), null, 0);
            Image(stage, "Sunlit Street", 880, 852, 1040, 3, new Color32(238, 177, 71, 255), null, 0);
            Image(stage, "Title Accent", 180, 231, 64, 5, new Color32(238, 177, 71, 255), null, 0);
            Label(stage, "SUN SHIFT", 176, 270, 780, 125, 88, Color.white);
            Label(stage, "穿行城市，追随光影。", 183, 405, 620, 50, 29, new Color32(170, 190, 202, 255));
            controller.startButton = Button(stage, "开始游戏", 520, new Color32(32, 141, 132, 255), sprite);
            controller.settingsButton = Button(stage, "按键设置", 630, new Color32(37, 55, 73, 255), sprite);
            controller.quitButton = Button(stage, "退出游戏", 740, new Color32(37, 55, 73, 255), sprite);
            controller.status = Label(stage, "", 184, 859, 650, 45, 20, new Color32(238, 177, 71, 255));
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene(gameplayScene, true)
            };
            foreach (var existing in EditorBuildSettings.scenes)
                if (existing.path != ScenePath && existing.path != gameplayScene) list.Add(existing);
            EditorBuildSettings.scenes = list.ToArray();
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }
        static void Image(Transform parent, string name, float x, float y, float w, float h, Color color, Sprite sprite, float radius)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = radius > 0 ? 32 / radius : 1;
            image.color = color;
            image.raycastTarget = false;
        }
        static TMP_Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color color)
        {
            var text = Rect(parent, value, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = SunShiftPhoneTypography.Font;
            text.text = value; text.fontSize = size; text.color = color;
            text.alignment = TextAlignmentOptions.Left;
            text.raycastTarget = false;
            return text;
        }
        static Button Button(Transform parent, string title, float y, Color color, Sprite sprite)
        {
            Image(parent, title, 180, y, 500, 84, color, sprite, 14);
            var rect = parent.GetChild(parent.childCount - 1).GetComponent<RectTransform>();
            var image = rect.GetComponent<Image>(); image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.selectedColor = new Color(1.3f, 1.3f, 1.3f);
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
            button.colors = colors;
            Label(rect, title, 30, 0, 440, 84, 28, Color.white);
            return button;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunShift
{
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    [DefaultExecutionOrder(-900)]
    public sealed class SunShiftPauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }
        GameObject overlay;
        RectTransform panel;
        CanvasGroup group;
        Button resume;
        TMP_Text checkpointStatus;
        float openedAt;
        float previousTimeScale;
        bool previousCursorVisible;
        CursorLockMode previousCursorLock;
        GameObject previousSelection;
        bool previousNavigation;
        bool navigationCaptured;
        Sprite rounded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() { IsPaused = false; }

        void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
        }

        void Update()
        {
            if (SunShiftSceneTransition.IsRunning || SunShiftCaughtUI.IsCaught || SunShiftControls.Capturing || SunShiftKeySettingsUI.IsOpen) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsPaused) ContinueGame(); else Open();
            }
            else if (IsPaused && Input.GetKeyDown(KeyCode.JoystickButton1)) ContinueGame();
            if (!IsPaused) return;
            // Other phone UI may release its own navigation ownership during this frame.
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = true;
                if (EventSystem.current.currentSelectedGameObject == null)
                    EventSystem.current.SetSelectedGameObject(resume.gameObject);
            }
            float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / .18f);
            float ease = 1 - Mathf.Pow(1 - t, 3);
            group.alpha = ease;
            panel.anchoredPosition = new Vector2(0, Mathf.Lerp(-18, 0, ease));
        }

        public void Open()
        {
            if (SunShiftSceneTransition.IsRunning || IsPaused || SunShiftCaughtUI.IsCaught || SunShiftControls.Capturing) return;
            if (overlay == null) Build();
            previousTimeScale = Time.timeScale;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            var events = EventSystem.current;
            navigationCaptured = events != null;
            if (events != null)
            {
                previousSelection = events.currentSelectedGameObject;
                previousNavigation = SunShiftControls.PhoneGamepadFocus || events.sendNavigationEvents;
                events.sendNavigationEvents = true;
            }
            IsPaused = true;
            Time.timeScale = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SunShiftControls.SuppressFrame();
            overlay.SetActive(true);
            openedAt = Time.unscaledTime;
            group.alpha = 0;
            var phone = FindObjectOfType<SunShiftPhoneApps>();
            checkpointStatus.text = phone != null && phone.HasCheckpoint ? "将从最近一次井盖存档恢复进度" : "尚无井盖存档，将从本次游戏起点开始";
            if (events != null) events.SetSelectedGameObject(resume.gameObject);
        }

        public void ContinueGame() { Hide(true); }

        public void RestartCheckpoint()
        {
            if (!IsPaused) return;
            var phone = FindObjectOfType<SunShiftPhoneApps>();
            if (phone != null && phone.RestoreLastCheckpoint())
            {
                Physics.SyncTransforms();
                Hide(false);
            }
            else checkpointStatus.text = "读取失败，请检查存档后重试";
        }

        public void QuitGame()
        {
            Hide(false);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Hide(bool restoreSelection)
        {
            if (!IsPaused || overlay == null || !overlay.activeSelf) return;
            overlay.SetActive(false);
            IsPaused = false;
            Time.timeScale = previousTimeScale;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            if (EventSystem.current != null)
            {
                if (navigationCaptured) EventSystem.current.sendNavigationEvents = previousNavigation;
                EventSystem.current.SetSelectedGameObject(restoreSelection && previousSelection != null &&
                    previousSelection.activeInHierarchy ? previousSelection : null);
            }
            SunShiftControls.SuppressFrame();
        }

        void OnDisable() { Hide(false); }

        void Build()
        {
            var phone = FindObjectOfType<SunShiftPhoneUI>();
            if (phone != null && phone.screen != null) rounded = phone.screen.sprite;
            var root = Rect(transform, "Pause Overlay", 0, 0, 0, 0);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            Image(root, new Color(.015f, .025f, .045f, .76f), 0);
            overlay = root.gameObject;
            group = overlay.AddComponent<CanvasGroup>();
            var shadow = Rect(root, "Panel Shadow", 0, 0, 640, 584);
            Center(shadow);
            shadow.anchoredPosition = new Vector2(0, -10);
            Image(shadow, new Color(0, 0, 0, .28f), 26).raycastTarget = false;
            panel = Rect(root, "Pause Panel", 0, 0, 620, 560);
            Center(panel);
            Image(panel, new Color32(22, 32, 47, 255), 24);
            Image(Rect(panel, "Accent", 46, 38, 44, 4), new Color32(247, 185, 67, 255), 2).raycastTarget = false;
            Label(panel, "游戏已暂停", 46, 63, 528, 58, 38, Color.white);
            checkpointStatus = Label(panel, "", 46, 130, 528, 34, 17, new Color32(160, 178, 197, 255));
            resume = Button(panel, "继续游戏", 194, new Color32(38, 139, 132, 255), ContinueGame);
            Button(panel, "从存档点开始", 288, new Color32(61, 70, 82, 255), RestartCheckpoint);
            Button(panel, "退出游戏", 382, new Color32(65, 43, 51, 255), QuitGame);
            Label(panel, "Esc / B 返回   ·   A 确认", 46, 491, 528, 30, 16, new Color32(150, 168, 188, 255));
            overlay.SetActive(false);
        }

        static void Center(RectTransform rect) { rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; }
        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }
        Image Image(RectTransform rect, Color color, float radius)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = rounded;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = radius > 0 ? 32 / radius : 32;
            image.color = color;
            return image;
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
        Button Button(Transform parent, string title, float y, Color color, UnityEngine.Events.UnityAction action)
        {
            var rect = Rect(parent, title, 46, y, 528, 74);
            var image = Image(rect, color, 12);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.selectedColor = new Color(1.3f, 1.3f, 1.3f);
            colors.pressedColor = new Color(.8f, .9f, .95f);
            colors.colorMultiplier = 1;
            button.colors = colors;
            button.onClick.AddListener(action);
            Label(rect, title, 24, 0, 480, 74, 24, Color.white);
            return button;
        }
    }
}

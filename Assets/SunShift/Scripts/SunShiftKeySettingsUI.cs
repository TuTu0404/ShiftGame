using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TMP_Text;

namespace SunShift
{
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    [DefaultExecutionOrder(-500)]
    public sealed class SunShiftKeySettingsUI : MonoBehaviour
    {
        static SunShiftKeySettingsUI instance;
        public static bool IsOpen => instance != null && instance.visible;
        bool visible;
        TMP_FontAsset font;
        GameObject content;
        Action closed;
        Text prompt;
        Button[,] bindings;
        SunShiftAction captureAction;
        bool capturePad;
        int captureFrame;
        bool navigationBeforeCapture;
        static readonly Color Background = new Color32(255, 246, 227, 255);
        static readonly Color Surface = new Color32(243, 228, 199, 255);

        public static void Open(Action onClose)
        {
            if (instance == null) instance = FindObjectOfType<SunShiftKeySettingsUI>();
            if (instance == null)
                instance = new GameObject("Key Settings UI", typeof(RectTransform)).AddComponent<SunShiftKeySettingsUI>();
            instance.Show(onClose);
        }

        void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvas.enabled = false;
        }

        void Show(Action onClose)
        {
            closed = onClose;
            if (font == null)
                font = SunShiftPhoneTypography.Font;
            if (content == null) Build();
            content.SetActive(true);
            visible = true;
            GetComponent<Canvas>().enabled = true;
            SunShiftControls.MenuOpen = true;
            SunShiftControls.SuppressFrame();
            Refresh();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(bindings[0, 0].gameObject);
        }

        void Build()
        {
            var overlay = Rect(transform, "Overlay", 0, 0, 0, 0);
            overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            Image(overlay, new Color(0, 0, 0, .7f));
            content = overlay.gameObject;
            var panel = Rect(overlay, "Key Settings Panel", 0, 0, 1000, 820);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            Image(panel, Background);
            Label(panel, "按键设置", 42, 28, 700, 48, 32);
            Label(panel, "点击键位后按下新按键 · 自动保存 · 重复键位自动交换", 42, 81, 900, 32, 18);
            Label(panel, "操作", 42, 126, 400, 32, 20);
            Label(panel, "键盘", 462, 126, 210, 32, 20);
            Label(panel, "手柄按钮", 704, 126, 250, 32, 20);
            bindings = new Button[SunShiftControls.Names.Length, 2];
            for (int i = 0; i < SunShiftControls.Names.Length; i++)
            {
                var action = (SunShiftAction)i;
                float y = 167 + i * 39;
                Label(panel, SunShiftControls.Names[i], 42, y, 400, 34, 19);
                bindings[i, 0] = Button(panel, "", 462, y, 210, 33, () => BeginCapture(action, false));
                bindings[i, 1] = Button(panel, "", 704, y, 250, 33, () => BeginCapture(action, true));
            }
            prompt = Label(panel, "左摇杆移动 / 菜单导航，确认键选择，返回键返回", 42, 684, 912, 45, 18);
            Button(panel, "恢复默认", 42, 749, 210, 42, () => { CancelCapture(); SunShiftControls.ResetBindings(); Refresh(); });
            Button(panel, "取消改键", 284, 749, 210, 42, CancelCapture);
            Button(panel, "清除手柄绑定", 526, 749, 210, 42, () =>
            {
                if (SunShiftControls.Capturing && capturePad) Complete(KeyCode.None);
            });
            Button(panel, "完成 / 返回", 768, 749, 186, 42, Close);
        }

        void BeginCapture(SunShiftAction action, bool pad)
        {
            CancelCapture();
            captureAction = action; capturePad = pad; captureFrame = Time.frameCount;
            if (EventSystem.current != null)
            {
                navigationBeforeCapture = EventSystem.current.sendNavigationEvents;
                EventSystem.current.sendNavigationEvents = false;
            }
            SunShiftControls.Capturing = true;
            prompt.text = SunShiftControls.Names[(int)action] + (pad ? " · 请按手柄按钮" : " · 请按键盘按键") + " · Esc 取消";
        }

        void Update()
        {
            if (SunShiftSceneTransition.IsRunning) return;
            if (SunShiftPauseMenu.IsPaused || (SunShiftControls.Suppressed && Input.GetKeyDown(KeyCode.Escape))) return;
            if (!visible) return;
            if (!SunShiftControls.Capturing)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) Close();
                return;
            }
            if (Time.frameCount <= captureFrame + 1) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { CancelCapture(); return; }
            foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
            {
                bool pad = key >= KeyCode.JoystickButton0 && key <= KeyCode.JoystickButton19;
                if (pad != capturePad || key == KeyCode.None || key == KeyCode.Escape ||
                    (!pad && (int)key >= (int)KeyCode.Mouse0) || !Input.GetKeyDown(key)) continue;
                Complete(key);
                return;
            }
        }

        void Complete(KeyCode key)
        {
            SunShiftControls.Bind(captureAction, capturePad, key);
            CancelCapture();
            Refresh();
        }

        void CancelCapture()
        {
            if (SunShiftControls.Capturing && EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = navigationBeforeCapture;
            SunShiftControls.Capturing = false;
            SunShiftControls.SuppressFrame();
            if (prompt != null) prompt.text = "左摇杆移动 / 菜单导航，确认键选择，返回键返回";
        }

        void Refresh()
        {
            for (int i = 0; i < SunShiftControls.Names.Length; i++)
                for (int pad = 0; pad < 2; pad++)
                {
                    var key = SunShiftControls.Binding((SunShiftAction)i, pad == 1);
                    bindings[i, pad].GetComponentInChildren<Text>().text =
                        i < 4 && pad == 1 && key == KeyCode.None ? "左摇杆" : SunShiftControls.KeyLabel(key);
                }
        }

        void Close()
        {
            CancelCapture();
            visible = false;
            content.SetActive(false);
            GetComponent<Canvas>().enabled = false;
            SunShiftControls.MenuOpen = false;
            var callback = closed; closed = null;
            callback?.Invoke();
        }

        public void CloseForRespawn()
        {
            closed = null;
            if (visible) Close();
        }

        void OnDisable()
        {
            if (!visible) return;
            CancelCapture();
            visible = false;
            SunShiftControls.MenuOpen = false;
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

        static void Image(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>(); image.color = color;
            if (rect.name == "Overlay") return;
            var phone = FindObjectOfType<SunShiftPhoneUI>();
            var menu = FindObjectOfType<SunShiftMainMenu>();
            image.sprite = phone != null && phone.screen != null ? phone.screen.sprite : menu != null ? menu.roundedSprite : null;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = rect.name == "Key Settings Panel" ? 1 : 4;
        }

        Text Label(Transform parent, string text, float x, float y, float w, float h, int size)
        {
            var label = Rect(parent, text, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text; label.fontSize = size; label.color = new Color32(73, 51, 40, 255);
            label.alignment = TextAlignmentOptions.Left; label.raycastTarget = false;
            return label;
        }

        Button Button(Transform parent, string text, float x, float y, float w, float h, Action clicked)
        {
            var rect = Rect(parent, text, x, y, w, h);
            Image(rect, Surface);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.selectedColor = new Color(1, .83f, .45f);
            colors.highlightedColor = new Color(1, .92f, .72f);
            colors.pressedColor = new Color(.88f, .72f, .43f);
            button.colors = colors;
            button.onClick.AddListener(() => clicked());
            Label(rect, text, 12, 0, w - 24, h, 18).alignment = TextAlignmentOptions.Center;
            return button;
        }
    }
}

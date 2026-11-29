using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunShift
{
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    [DefaultExecutionOrder(-500)]
    public sealed class SunShiftKeySettingsUI : MonoBehaviour
    {
        static SunShiftKeySettingsUI instance;
        public static bool IsOpen => instance != null && instance.visible;
        bool visible;
        const string PanelResource = "SunShift/PhoneArt/ControlsPanel";
        SunShiftPhoneAppLayout layout;
        Action closed;
        SunShiftAction captureAction;
        bool capturePad;
        int captureFrame;
        bool navigationBeforeCapture;
        static readonly string[] Footer = { "恢复默认", "取消改键", "清除手柄绑定", "完成 / 返回" };

        public static void Open(Action onClose)
        {
            if (IsOpen) return;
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
            var backdrop = GetComponent<Image>();
            if (backdrop == null) backdrop = gameObject.AddComponent<Image>();
            backdrop.color = new Color32(87, 99, 77, 255);
            GetComponent<GraphicRaycaster>().enabled = false;
            canvas.enabled = false;
        }

        void Show(Action onClose)
        {
            if (layout == null)
            {
                layout = GetComponentInChildren<SunShiftPhoneAppLayout>(true);
                if (layout == null)
                {
                    var prefab = Resources.Load<GameObject>(PanelResource);
                    if (prefab == null || !prefab.TryGetComponent<SunShiftPhoneAppLayout>(out var panel))
                    {
                        Debug.LogError("无法加载按键设置面板 " + PanelResource, this);
                        onClose?.Invoke();
                        return;
                    }
                    layout = Instantiate(panel, transform, false);
                }
            }
            closed = onClose;
            layout.gameObject.SetActive(true);
            visible = true;
            GetComponent<Canvas>().enabled = true;
            GetComponent<GraphicRaycaster>().enabled = true;
            FitPanel();
            SunShiftControls.MenuOpen = true;
            SunShiftControls.SuppressFrame();
            Refresh(SunShiftAction.Forward, false);
        }

        void OnRectTransformDimensionsChange()
        {
            if (visible && layout != null) FitPanel();
        }

        void FitPanel()
        {
            var rect = (RectTransform)layout.transform;
            var size = ((RectTransform)transform).rect.size;
            var design = new Vector2(1920, 1080);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = design;
            rect.localScale = Vector3.one * Mathf.Min(size.x / design.x, size.y / design.y);
        }

        void BeginCapture(SunShiftAction action, bool pad)
        {
            captureAction = action; capturePad = pad; captureFrame = Time.frameCount;
            if (!SunShiftControls.Capturing && EventSystem.current != null)
            {
                navigationBeforeCapture = EventSystem.current.sendNavigationEvents;
                EventSystem.current.sendNavigationEvents = false;
            }
            SunShiftControls.Capturing = true;
            Refresh(action, pad);
        }

        void Update()
        {
            if (!visible || SunShiftSceneTransition.IsRunning || SunShiftPauseMenu.IsPaused) return;
            if (!SunShiftControls.Capturing)
            {
                if (!SunShiftControls.Suppressed && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1))) Close();
                return;
            }
            if (Time.frameCount <= captureFrame + 1) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { CancelEdit(); return; }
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
            CancelEdit();
        }

        void CancelCapture()
        {
            if (SunShiftControls.Capturing && EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = navigationBeforeCapture;
            SunShiftControls.Capturing = false;
            SunShiftControls.SuppressFrame();
        }

        void CancelEdit()
        {
            CancelCapture();
            Refresh(captureAction, capturePad);
        }

        void Refresh(SunShiftAction selected, bool selectPad)
        {
            bool capturing = SunShiftControls.Capturing;
            layout.Show(capturing ? "controlsCapture" : "controls");
            var cells = new Button[SunShiftControls.Names.Length, 2];
            for (int i = 0; i < SunShiftControls.Names.Length; i++)
                for (int pad = 0; pad < 2; pad++)
                {
                    var action = (SunShiftAction)i;
                    bool gamepad = pad == 1;
                    string hit = "Key_" + i + (gamepad ? "_Gamepad" : "_Keyboard");
                    bool active = capturing && action == captureAction && gamepad == capturePad;
                    var key = SunShiftControls.Binding(action, gamepad);
                    string text = gamepad && i < 4 && key == KeyCode.None ? "左摇杆" : SunShiftControls.KeyLabel(key);
                    layout.Text((gamepad ? "手柄 · " : "键盘 · ") + SunShiftControls.Names[i]).text =
                        active ? "按下新按键…" : text;
                    var button = cells[i, pad] = layout.Button(hit);
                    var colors = button.colors;
                    colors.normalColor = active ? new Color32(248, 191, 76, 115) : Color.clear;
                    colors.highlightedColor = colors.selectedColor = new Color32(248, 191, 76, active ? (byte)115 : (byte)65);
                    colors.pressedColor = new Color32(248, 191, 76, 130);
                    colors.fadeDuration = 0;
                    button.targetGraphic.color = Color.white;
                    button.transition = Selectable.Transition.ColorTint;
                    button.colors = colors;
                    layout.Bind(hit, () => BeginCapture(action, gamepad));
                }
            layout.Text("改键提示").text = capturing
                ? SunShiftControls.Names[(int)captureAction] + (capturePad ? " · 请按手柄按钮" : " · 请按键盘按键") + " · Esc 取消"
                : "左摇杆移动 / 菜单导航，确认键选择，返回键返回";
            layout.Bind(Footer[0], () => { SunShiftControls.ResetBindings(); CancelEdit(); });
            layout.Bind(Footer[1], CancelEdit);
            layout.Bind(Footer[2], () => { if (SunShiftControls.Capturing && capturePad) Complete(KeyCode.None); });
            layout.Bind(Footer[3], Close);

            // Keep directional input inside the book even when the launcher is visible underneath.
            int last = cells.GetLength(0) - 1;
            for (int row = 0; row <= last; row++)
                for (int col = 0; col < 2; col++)
                    cells[row, col].navigation = new Navigation {
                        mode = Navigation.Mode.Explicit,
                        selectOnLeft = cells[row, 0], selectOnRight = cells[row, 1],
                        selectOnUp = cells[Mathf.Max(0, row - 1), col],
                        selectOnDown = row < last ? cells[row + 1, col] : layout.Button(Footer[col * 2 + 1])
                    };
            for (int i = 0; i < Footer.Length; i++)
                layout.Button(Footer[i]).navigation = new Navigation {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = layout.Button(Footer[Mathf.Max(0, i - 1)]),
                    selectOnRight = layout.Button(Footer[Mathf.Min(Footer.Length - 1, i + 1)]),
                    selectOnUp = cells[last, i / 2]
                };
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(cells[(int)selected, selectPad ? 1 : 0].gameObject);
        }

        void Close()
        {
            CancelCapture();
            visible = false;
            layout.gameObject.SetActive(false);
            GetComponent<GraphicRaycaster>().enabled = false;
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
            if (visible) CloseForRespawn();
        }
    }
}

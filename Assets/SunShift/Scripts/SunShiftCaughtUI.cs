using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunShift
{
    public sealed class SunShiftCaughtUI : MonoBehaviour
    {
        public static bool IsCaught { get; private set; }
        GameObject overlay;
        float previousTimeScale;
        CursorLockMode previousCursorLock;
        bool previousCursorVisible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() { IsCaught = false; }

        public void Show()
        {
            if (IsCaught) return;
            IsCaught = true;
            previousTimeScale = Time.timeScale;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            overlay = new GameObject("CaughtPopup", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            var shade = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            shade.transform.SetParent(overlay.transform, false);
            var rect = shade.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            shade.GetComponent<Image>().color = new Color(0f, 0f, 0f, .8f);
            Label(overlay.transform, "被抓住了", new Vector2(0, 50), new Vector2(500, 80), 42);
            var buttonObject = new GameObject("Restart", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(overlay.transform, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(260, 64);
            buttonRect.anchoredPosition = new Vector2(0, -50);
            buttonObject.GetComponent<Image>().color = new Color(.18f, .35f, .5f);
            var button = buttonObject.GetComponent<Button>();
            button.onClick.AddListener(Restart);
            var phone = FindObjectOfType<SunShiftPhoneApps>();
            Label(buttonObject.transform, phone != null && phone.HasCheckpoint ? "读取井盖存档" : "返回起点",
                Vector2.zero, buttonRect.sizeDelta, 26);
            if (UnityEngine.EventSystems.EventSystem.current == null)
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(buttonObject);
        }

        static void Label(Transform parent, string text, Vector2 position, Vector2 size, float fontSize)
        {
            var obj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var label = obj.GetComponent<TextMeshProUGUI>();
            label.font = SunShiftPhoneTypography.Font;
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
        }

        public void Restart()
        {
            var phone = FindObjectOfType<SunShiftPhoneApps>();
            if (phone != null && phone.RestoreLastCheckpoint())
            {
                Physics.SyncTransforms();
                Restore();
                return;
            }
            Debug.LogWarning("无法恢复井盖存档，请检查玩家和手机引用。", this);
        }

        void Restore()
        {
            if (overlay == null) return;
            Destroy(overlay);
            Time.timeScale = previousTimeScale;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            IsCaught = false;
        }

        void OnDestroy() { Restore(); }
    }
}

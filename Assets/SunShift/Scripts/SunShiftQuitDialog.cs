using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunShift
{
    /// <summary>Shared confirmation for the title screen and paused game.</summary>
    [DefaultExecutionOrder(-800)]
    public sealed class SunShiftQuitDialog : MonoBehaviour
    {
        static SunShiftQuitDialog instance;
        public static bool IsOpen => instance != null && instance.open;
        UnityAction confirmed, cancelled;
        GameObject previousSelection;
        bool previousNavigation, previousCursorVisible, open;
        CursorLockMode previousCursorLock;
        Button cancelButton;
        int openedFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() { instance = null; }

        public static void Open(UnityAction confirm, UnityAction cancel = null)
        {
            if (IsOpen) return;
            var root = new GameObject("SunShift Quit Confirmation", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            instance = root.AddComponent<SunShiftQuitDialog>();
            instance.Show(confirm, cancel);
        }

        void Show(UnityAction confirm, UnityAction cancel)
        {
            confirmed = confirm;
            cancelled = cancel;
            openedFrame = Time.frameCount;
            previousCursorVisible = Cursor.visible;
            previousCursorLock = Cursor.lockState;
            var events = EventSystem.current;
            if (events != null)
            {
                previousSelection = events.currentSelectedGameObject;
                previousNavigation = events.sendNavigationEvents;
                events.sendNavigationEvents = true;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32500;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            var backdrop = SunShiftMenuTicket.Backdrop(transform, "Quit Backdrop", .84f);
            var panel = SunShiftMenuTicket.Paper(backdrop, "Quit Confirmation", "QuitPaper", 540, 354);
            SunShiftMenuTicket.Artwork(panel, "夕阳包裹", "SunsetParcel", 384, 9, 127, 109);
            SunShiftMenuTicket.Label(panel, "骑手收工回执", 58, 10, 105, 19, 15, SunShiftMenuTicket.Cream, true);
            SunShiftMenuTicket.Label(panel, "准备收工了吗？", 34, 45, 341, 52, 40, SunShiftMenuTicket.Ink, true);
            SunShiftMenuTicket.Label(panel, "退出游戏后，本次游玩将结束。", 35, 129, 471, 26, 20, SunShiftMenuTicket.Ink, true);
            SunShiftMenuTicket.Label(panel, "要再送一单，还是今天就到这里？", 35, 162, 471, 21, 16, SunShiftMenuTicket.Muted);
            cancelButton = SunShiftMenuTicket.Action(panel, "再跑一单", new Rect(25, 197, 246, 66), 24, 6, Cancel);
            var confirmButton = SunShiftMenuTicket.Action(panel, "退出游戏", new Rect(287, 197, 225, 65), 23, 5.5f, Confirm);
            SunShiftMenuTicket.Navigation(cancelButton, right: confirmButton);
            SunShiftMenuTicket.Navigation(confirmButton, left: cancelButton);
            SunShiftMenuTicket.Label(panel, "ESC / 手柄 B 取消", 35, 305, 460, 19, 15, SunShiftMenuTicket.Muted);
            open = true;
            SunShiftControls.SuppressFrame();
            if (events != null) events.SetSelectedGameObject(cancelButton.gameObject);
        }

        void Update()
        {
            if (!open || Time.frameCount <= openedFrame) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                Cancel();
                return;
            }
            var events = EventSystem.current;
            if (events == null) return;
            events.sendNavigationEvents = true;
            var selected = events.currentSelectedGameObject;
            if (selected == null || !selected.transform.IsChildOf(transform))
                events.SetSelectedGameObject(cancelButton.gameObject);
        }

        public void Cancel()
        {
            if (!open) return;
            var callback = cancelled;
            Close();
            callback?.Invoke();
        }

        public void Confirm()
        {
            if (!open) return;
            var callback = confirmed;
            Close();
            callback?.Invoke();
        }

        void Close()
        {
            Restore();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void Restore()
        {
            if (!open) return;
            open = false;
            if (instance == this) instance = null;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            var events = EventSystem.current;
            if (events != null)
            {
                events.sendNavigationEvents = previousNavigation;
                events.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
            }
            SunShiftControls.SuppressFrame();
        }

        void OnDestroy() { Restore(); }
    }
}

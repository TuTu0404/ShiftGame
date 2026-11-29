using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunShift
{
    public sealed class SunShiftCaughtUI : MonoBehaviour
    {
        static SunShiftCaughtUI owner;
        public static bool IsCaught => owner != null;

        GameObject overlay;
        Button retryButton;
        TMP_Text checkpointStatus;
        EventSystem events;
        float previousTimeScale;
        CursorLockMode previousCursorLock;
        bool previousCursorVisible, previousNavigation;
        int openedFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() { owner = null; }

        public void Show()
        {
            if (IsCaught) return;
            var artwork = Resources.Load<GameObject>("SunShift/Tickets/CaughtTicket");
            if (artwork == null)
            {
                Debug.LogError("缺少被抓回执 CaughtTicket。", this);
                return;
            }

            var phone = FindObjectOfType<SunShiftPhoneApps>();
            bool hasSave = phone != null && phone.HasCheckpoint;
            overlay = new GameObject("CaughtPopup", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var failureAudio = overlay.AddComponent<AudioSource>();
            failureAudio.playOnAwake = false;
            failureAudio.spatialBlend = 0f;
            failureAudio.ignoreListenerPause = true;
            var failureClip = Resources.Load<AudioClip>("SunShift/Audio/01_失败低沉下坠");
            if (failureClip != null) failureAudio.PlayOneShot(failureClip);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;

            var backdrop = SunShiftMenuTicket.Backdrop(overlay.transform, "Caught Backdrop", .76f);
            var paper = Instantiate(artwork, backdrop, false).transform;
            SunShiftMenuTicket.Label(paper, "骑手回执", 57, 6, 93, 27, 15, SunShiftMenuTicket.Cream, true);
            SunShiftMenuTicket.Label(paper, "被抓住了！", 28, 41, 251, 60, 42, new Color32(120, 59, 40, 255), true);
            SunShiftMenuTicket.Label(paper, "躲进阴影，就能甩开路人。", 30, 100, 247, 29, 17, SunShiftMenuTicket.Ink);
            retryButton = SunShiftMenuTicket.Action(paper, hasSave ? "从井盖继续" : "返回起点",
                new Rect(25, 145, 388, 66), 26, 0, Restart);
            SunShiftMenuTicket.Navigation(retryButton);
            checkpointStatus = SunShiftMenuTicket.Label(paper,
                hasSave ? "将恢复最近一次井盖存档。" : "尚无井盖存档，将从本次起点出发。",
                30, 246, 269, 26, 14, SunShiftMenuTicket.Muted);
            SunShiftMenuTicket.Label(paper, "回车 / A 确认", 297, 246, 108, 26, 13,
                SunShiftMenuTicket.Muted, false, TextAlignmentOptions.MidlineRight);

            events = EventSystem.current;
            if (events == null)
                events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)).GetComponent<EventSystem>();
            previousNavigation = events.sendNavigationEvents || SunShiftControls.PhoneGamepadFocus;
            previousTimeScale = Time.timeScale;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            owner = this;
            openedFrame = Time.frameCount;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SunShiftControls.SuppressFrame();
            FocusRetry();
        }

        void Update()
        {
            if (owner == this) FocusRetry();
        }

        void FocusRetry()
        {
            if (events == null) return;
            events.sendNavigationEvents = true;
            if (events.currentSelectedGameObject != retryButton.gameObject)
                events.SetSelectedGameObject(retryButton.gameObject);
        }

        public void Restart()
        {
            if (owner != this || Time.frameCount == openedFrame) return;
            var phone = FindObjectOfType<SunShiftPhoneApps>();
            if (phone == null || !phone.RestoreLastCheckpoint())
            {
                checkpointStatus.text = "恢复失败，请重试。";
                return;
            }
            Physics.SyncTransforms();
            Restore();
        }

        void Restore()
        {
            if (owner != this) return;
            owner = null;
            if (events != null)
            {
                events.SetSelectedGameObject(null);
                events.sendNavigationEvents = previousNavigation;
            }
            if (overlay != null)
            {
                overlay.SetActive(false);
                Destroy(overlay);
            }
            Time.timeScale = previousTimeScale;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            SunShiftControls.SuppressFrame();
        }

        void OnDisable() { Restore(); }
    }
}

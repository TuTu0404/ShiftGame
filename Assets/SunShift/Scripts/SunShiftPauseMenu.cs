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
        TMP_Text checkpointTitle;
        TMP_Text checkpointStatus;
        float openedAt;
        float previousTimeScale;
        bool previousCursorVisible;
        CursorLockMode previousCursorLock;
        GameObject previousSelection;
        bool previousNavigation;
        bool navigationCaptured;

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
            if (SunShiftQuitDialog.IsOpen || SunShiftControls.Suppressed) return;
            if (SunShiftSceneTransition.IsRunning || SunShiftCaughtUI.IsCaught || SunShiftControls.Capturing) return;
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
            bool saved = phone != null && phone.HasCheckpoint;
            checkpointTitle.text = saved ? "最近存档 · 井盖" : "本次游戏起点";
            checkpointStatus.text = saved ? "重新开始时回到最近的井盖存档点。" : "尚无井盖存档，将从本次起点重新开始。";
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
            if (!IsPaused || SunShiftQuitDialog.IsOpen) return;
            group.alpha = 0;
            group.interactable = group.blocksRaycasts = false;
            SunShiftQuitDialog.Open(ConfirmQuit, () =>
            {
                if (group == null) return;
                group.alpha = 1;
                group.interactable = group.blocksRaycasts = true;
            });
        }

        void ConfirmQuit()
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
            group.interactable = group.blocksRaycasts = true;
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
            var root = SunShiftMenuTicket.Backdrop(transform, "Pause Overlay", .78f);
            overlay = root.gameObject;
            group = overlay.AddComponent<CanvasGroup>();
            panel = SunShiftMenuTicket.Paper(root, "Pause Panel", "PausePaper", 500, 463);
            SunShiftMenuTicket.Artwork(panel, "暖阳搪瓷杯", "BreakMug", 361, 9, 118, 106);
            SunShiftMenuTicket.Label(panel, "骑手休息票", 59, 12, 94, 19, 15, SunShiftMenuTicket.Cream, true);
            SunShiftMenuTicket.Label(panel, "歇一小会儿", 32, 45, 314, 53, 41, SunShiftMenuTicket.Ink, true);
            SunShiftMenuTicket.Label(panel, "喘口气，外卖还热着。", 34, 102, 300, 23, 18, SunShiftMenuTicket.Muted);
            resume = SunShiftMenuTicket.Action(panel, "继续游戏", new Rect(23, 151, 453, 72), 29, 0, ContinueGame);
            var restart = SunShiftMenuTicket.Action(panel, "从存档点开始", new Rect(25, 248, 220, 57), 19, 9, RestartCheckpoint);
            var quit = SunShiftMenuTicket.Action(panel, "退出游戏", new Rect(255, 246, 217, 57), 20, 6.5f, QuitGame);
            SunShiftMenuTicket.Navigation(resume, down: restart);
            SunShiftMenuTicket.Navigation(restart, up: resume, right: quit);
            SunShiftMenuTicket.Navigation(quit, up: resume, left: restart);
            checkpointTitle = SunShiftMenuTicket.Label(panel, "最近存档 · 井盖", 84, 322, 382, 23, 18, SunShiftMenuTicket.Ink, true);
            checkpointStatus = SunShiftMenuTicket.Label(panel, "重新开始时回到最近的井盖存档点。", 84, 353, 392, 21, 16, SunShiftMenuTicket.Muted);
            SunShiftMenuTicket.Label(panel, "ESC / 手柄 B 返回     A 确认", 34, 416, 425, 19, 15, SunShiftMenuTicket.Muted);
            overlay.SetActive(false);
        }
    }
}

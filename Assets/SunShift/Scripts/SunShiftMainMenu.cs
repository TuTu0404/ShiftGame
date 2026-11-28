using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SunShift
{
    public sealed class SunShiftMainMenu : MonoBehaviour
    {
        [Tooltip("开始游戏按钮进入的场景路径。")]
        public string gameplayScene;
        public Button startButton;
        public Button settingsButton;
        public Button quitButton;
        public TMP_Text status;
        public Sprite roundedSprite;
        [InspectorName("海报上的开始菜单")] public GameObject menuLayout;
        [Header("圆形转场")]
        [Min(.05f), Tooltip("圆形收缩到全黑的时间（秒）。")] public float closeDuration = .65f;
        [Min(.05f), Tooltip("进入游戏后，圆形向外展开的时间（秒）。")] public float openDuration = .8f;
        [InspectorName("展开曲线")]
        [Tooltip("横轴为展开时间进度（0~1），纵轴为圆形视野大小（0 全黑，1 完全展开）。曲线下降会产生回缩。")]
        public AnimationCurve openCurve = new AnimationCurve(
            new Keyframe(0, 0, 0, 0),
            new Keyframe(.38f, .42f, 0, 0),
            new Keyframe(.58f, .32f, 0, 0),
            new Keyframe(1, 1, 0, 0));
        bool loading;

        void Start()
        {
            startButton.onClick.AddListener(StartGame);
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(QuitGame);
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SunShiftControls.MenuOpen = false;
            SunShiftControls.PhoneGamepadFocus = false;
            SelectStart();
        }

        public void StartGame()
        {
            if (loading || SunShiftQuitDialog.IsOpen) return;
            if (string.IsNullOrEmpty(gameplayScene) || !Application.CanStreamedLevelBeLoaded(gameplayScene))
            {
                status.text = "游戏场景未加入构建列表";
                return;
            }
            loading = true;
            startButton.interactable = false;
            status.text = "正在进入城市…";
            Time.timeScale = 1;
            if (!SunShiftSceneTransition.LoadScene(gameplayScene, closeDuration, openDuration, openCurve))
            {
                loading = false;
                startButton.interactable = true;
                status.text = "场景切换失败，请重试";
            }
        }

        public void OpenSettings()
        {
            if (loading || SunShiftQuitDialog.IsOpen) return;
            SunShiftKeySettingsUI.Open(SelectStart);
        }

        void SelectStart()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = true;
                EventSystem.current.SetSelectedGameObject(startButton.gameObject);
            }
        }

        public void QuitGame()
        {
            if (loading || SunShiftQuitDialog.IsOpen) return;
            SunShiftQuitDialog.Open(ConfirmQuit, RestoreMenu);
            if (menuLayout != null) menuLayout.SetActive(false);
        }

        void RestoreMenu()
        {
            if (menuLayout != null) menuLayout.SetActive(true);
            SelectStart();
        }

        void ConfirmQuit()
        {
            RestoreMenu();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

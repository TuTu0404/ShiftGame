using System;
using UnityEngine;

namespace SunShift
{
    public enum SunShiftAction
    {
        Forward, Backward, Left, Right, SunLeft, SunRight, Phone, Satellite,
        Roll, Overview, Interact, ZoomIn, ZoomOut
    }

    public static class SunShiftControls
    {
        public static readonly string[] Names =
        {
            "向前移动", "向后移动", "向左移动", "向右移动", "太阳向左旋转", "太阳向右旋转",
            "放大 / 缩小手机", "切换太阳方位", "翻滚", "切换俯视视角", "进入井盖", "镜头拉近", "镜头拉远"
        };
        static readonly KeyCode[] KeyboardDefaults =
        {
            KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.B,
            KeyCode.T, KeyCode.Space, KeyCode.Tab, KeyCode.F, KeyCode.Equals, KeyCode.Minus
        };
        static readonly KeyCode[] PadDefaults =
        {
            KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None,
            KeyCode.JoystickButton4, KeyCode.JoystickButton5, KeyCode.JoystickButton7,
            KeyCode.JoystickButton3, KeyCode.JoystickButton1, KeyCode.JoystickButton6,
            KeyCode.JoystickButton2, KeyCode.JoystickButton9, KeyCode.JoystickButton8
        };
        public static bool MenuOpen;
        public static bool Capturing;
        public static bool PhoneGamepadFocus;
        static bool gamepadActive;
        static int deviceFrame = -1;
        public static bool GamepadActive
        {
            get
            {
                if (deviceFrame == Time.frameCount) return gamepadActive;
                deviceFrame = Time.frameCount;
                bool padPressed = false;
                for (int i = 0; i < 20; i++)
                    padPressed |= Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + i));
                if (padPressed || Mathf.Abs(Input.GetAxisRaw("GamepadHorizontal")) > .25f ||
                    Mathf.Abs(Input.GetAxisRaw("GamepadVertical")) > .25f ||
                    Mathf.Abs(Input.GetAxisRaw("GamepadDpadHorizontal")) > .25f ||
                    Mathf.Abs(Input.GetAxisRaw("GamepadDpadVertical")) > .25f) gamepadActive = true;
                else if (Input.anyKeyDown || Input.GetAxisRaw("Mouse X") != 0 || Input.GetAxisRaw("Mouse Y") != 0)
                    gamepadActive = false;
                return gamepadActive;
            }
        }
        static int suppressedFrame = -1;
        public static bool Suppressed => Capturing || Time.frameCount <= suppressedFrame;
        public static bool GameplayBlocked => SunShiftSceneTransition.IsRunning || SunShiftPauseMenu.IsPaused || SunShiftCaughtUI.IsCaught || Suppressed || SunShiftKeySettingsUI.IsOpen || PhoneGamepadFocus;
        const string Prefix = "SunShift.Controls.";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRuntime()
        {
            MenuOpen = Capturing = PhoneGamepadFocus = gamepadActive = false;
            deviceFrame = suppressedFrame = -1;
        }

        public static KeyCode Binding(SunShiftAction action, bool gamepad)
        {
            var defaults = gamepad ? PadDefaults : KeyboardDefaults;
            int value = PlayerPrefs.GetInt(Prefix + gamepad + "." + action, (int)defaults[(int)action]);
            return Enum.IsDefined(typeof(KeyCode), value) ? (KeyCode)value : defaults[(int)action];
        }

        public static void Bind(SunShiftAction action, bool gamepad, KeyCode key)
        {
            // Swap an existing assignment to preserve a usable one-to-one layout.
            var previous = Binding(action, gamepad);
            foreach (SunShiftAction other in Enum.GetValues(typeof(SunShiftAction)))
                if (other != action && key != KeyCode.None && Binding(other, gamepad) == key)
                    PlayerPrefs.SetInt(Prefix + gamepad + "." + other, (int)previous);
            PlayerPrefs.SetInt(Prefix + gamepad + "." + action, (int)key);
            PlayerPrefs.Save();
            SuppressFrame();
        }

        public static void ResetBindings()
        {
            foreach (SunShiftAction action in Enum.GetValues(typeof(SunShiftAction)))
                foreach (bool pad in new[] { false, true })
                    PlayerPrefs.DeleteKey(Prefix + pad + "." + action);
            PlayerPrefs.Save();
            SuppressFrame();
        }

        public static void SuppressFrame() { suppressedFrame = Time.frameCount + 1; }

        public static bool Held(SunShiftAction action)
            => !Suppressed && (Read(action, false, false) || Read(action, true, false));
        public static bool Down(SunShiftAction action)
            => !Suppressed && (Read(action, false, true) || Read(action, true, true));
        static bool Read(SunShiftAction action, bool pad, bool down)
        {
            var key = Binding(action, pad);
            return key != KeyCode.None && (down ? Input.GetKeyDown(key) : Input.GetKey(key));
        }

        public static Vector2 Movement
        {
            get
            {
                if (GameplayBlocked) return Vector2.zero;
                var keyboard = new Vector2((Held(SunShiftAction.Right) ? 1 : 0) - (Held(SunShiftAction.Left) ? 1 : 0),
                    (Held(SunShiftAction.Forward) ? 1 : 0) - (Held(SunShiftAction.Backward) ? 1 : 0));
                var stick = new Vector2(Input.GetAxisRaw("GamepadHorizontal"), Input.GetAxisRaw("GamepadVertical"));
                return Vector2.ClampMagnitude(keyboard + stick, 1);
            }
        }

        public static string KeyLabel(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.None: return "未绑定";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.Equals: return "=";
                case KeyCode.Minus: return "−";
            }
            if (key >= KeyCode.JoystickButton0 && key <= KeyCode.JoystickButton19)
            {
                string[] buttons = { "A", "B", "X", "Y", "LB", "RB", "Back / View", "Start / Menu", "LS", "RS" };
                int index = (int)key - (int)KeyCode.JoystickButton0;
                return index < buttons.Length ? buttons[index] : "按钮 " + index;
            }
            return key.ToString();
        }
    }
}

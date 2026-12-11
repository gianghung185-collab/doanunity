using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace CoinKnight
{
    /// <summary>
    /// Đọc phím bằng Input cũ (Input Manager). Nếu dự án chỉ bật Input System mới thì tự chuyển
    /// sang đọc bằng reflection để không phụ thuộc vào package -> chạy được ở mọi phiên bản Unity.
    /// </summary>
    public static class GameInput
    {
        public static float Horizontal;
        public static bool JumpDown, JumpHeld, RunHeld, AttackDown, PauseDown;
        public static bool UpDown, DownDown, LeftDown, RightDown, ConfirmDown, BackDown;

        static bool useNew;
        static bool legacyBroken;

        public static void Poll()
        {
            if (!useNew)
            {
                try { PollLegacy(); return; }
                catch (InvalidOperationException) { legacyBroken = true; useNew = true; }
            }
            PollNew();
        }

        /// <summary>Gọi sau bước mô phỏng đầu tiên của mỗi khung hình để tín hiệu "vừa bấm" chỉ dùng 1 lần.</summary>
        public static void ConsumeEdges()
        {
            JumpDown = false; AttackDown = false; PauseDown = false;
            UpDown = false; DownDown = false; LeftDown = false; RightDown = false; ConfirmDown = false; BackDown = false;
        }

        public static bool Working { get { return !legacyBroken || newReady; } }

        // ------------------------------------------------------------ Input cũ
        static void PollLegacy()
        {
            float h = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            float ax = 0f;
            try { ax = Input.GetAxisRaw("Horizontal"); } catch (ArgumentException) { }
            if (Mathf.Abs(ax) > 0.3f && Mathf.Abs(h) < 0.1f) h = Mathf.Sign(ax);
            Horizontal = h;

            JumpDown = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)
                       || Input.GetKeyDown(KeyCode.JoystickButton0);
            JumpHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)
                       || Input.GetKey(KeyCode.JoystickButton0);
            RunHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.JoystickButton2);
            AttackDown = Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.JoystickButton1);
            PauseDown = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7);

            UpDown = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            DownDown = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
            LeftDown = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
            RightDown = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
            ConfirmDown = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)
                          || Input.GetKeyDown(KeyCode.JoystickButton0);
            BackDown = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton1);
        }

        // ------------------------------------------------------------ Input System (reflection)
        static bool newInit, newReady;
        static object keyboard, gamepad;
        static Type tKeyboard, tGamepad;
        static readonly Dictionary<string, object> ctrlCache = new Dictionary<string, object>();
        static readonly Dictionary<Type, PropertyInfo[]> propCache = new Dictionary<Type, PropertyInfo[]>();

        static void InitNew()
        {
            newInit = true;
            tKeyboard = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
            tGamepad = Type.GetType("UnityEngine.InputSystem.Gamepad, Unity.InputSystem");
            newReady = tKeyboard != null;
            if (!newReady)
                Debug.LogError("Coin Knight: không đọc được phím. Vào Edit > Project Settings > Player > Other Settings > " +
                               "Active Input Handling và chọn 'Input Manager (Old)' hoặc 'Both'.");
        }

        static object Current(Type t)
        {
            if (t == null) return null;
            PropertyInfo p = t.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
            return p == null ? null : p.GetValue(null, null);
        }

        static object Ctrl(object device, string name)
        {
            if (device == null) return null;
            string key = device.GetType().Name + "." + name;
            object c;
            if (ctrlCache.TryGetValue(key, out c) && c != null) return c;
            PropertyInfo p = device.GetType().GetProperty(name);
            if (p == null) return null;
            c = p.GetValue(device, null);
            ctrlCache[key] = c;
            return c;
        }

        static bool Bool(object ctrl, string prop)
        {
            if (ctrl == null) return false;
            PropertyInfo p = ctrl.GetType().GetProperty(prop);
            return p != null && (bool)p.GetValue(ctrl, null);
        }

        static bool Held(string k) { return Bool(Ctrl(keyboard, k), "isPressed"); }
        static bool Down(string k) { return Bool(Ctrl(keyboard, k), "wasPressedThisFrame"); }
        static bool PadHeld(string b) { return gamepad != null && Bool(Ctrl(gamepad, b), "isPressed"); }
        static bool PadDown(string b) { return gamepad != null && Bool(Ctrl(gamepad, b), "wasPressedThisFrame"); }

        static float PadX()
        {
            if (gamepad == null) return 0f;
            object stick = Ctrl(gamepad, "leftStick");
            if (stick == null) return 0f;
            object x = stick.GetType().GetProperty("x").GetValue(stick, null);
            MethodInfo m = x.GetType().GetMethod("ReadValue", Type.EmptyTypes);
            return m == null ? 0f : (float)m.Invoke(x, null);
        }

        static void PollNew()
        {
            if (!newInit) InitNew();
            if (!newReady) return;
            keyboard = Current(tKeyboard);
            gamepad = Current(tGamepad);
            if (keyboard == null && gamepad == null) return;

            float h = 0f;
            if (Held("aKey") || Held("leftArrowKey")) h -= 1f;
            if (Held("dKey") || Held("rightArrowKey")) h += 1f;
            float ax = PadX();
            if (Mathf.Abs(ax) > 0.3f && Mathf.Abs(h) < 0.1f) h = Mathf.Sign(ax);
            Horizontal = h;

            JumpDown = Down("spaceKey") || Down("wKey") || Down("upArrowKey") || PadDown("buttonSouth");
            JumpHeld = Held("spaceKey") || Held("wKey") || Held("upArrowKey") || PadHeld("buttonSouth");
            RunHeld = Held("leftShiftKey") || Held("rightShiftKey") || PadHeld("buttonWest");
            AttackDown = Down("jKey") || PadDown("buttonEast");
            PauseDown = Down("escapeKey") || PadDown("startButton");

            UpDown = Down("wKey") || Down("upArrowKey");
            DownDown = Down("sKey") || Down("downArrowKey");
            LeftDown = Down("aKey") || Down("leftArrowKey");
            RightDown = Down("dKey") || Down("rightArrowKey");
            ConfirmDown = Down("enterKey") || Down("spaceKey") || PadDown("buttonSouth");
            BackDown = Down("escapeKey") || Down("backspaceKey") || PadDown("buttonEast");
        }
    }
}

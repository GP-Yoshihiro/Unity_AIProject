using MemoryMatch.Rules;
using UnityEngine.InputSystem;

namespace MemoryMatch.Game
{
    /// <summary>
    /// キー入力（research R1）。Input System のすべてのキーボード（unity-cli の仮想キーボードを含む）と、
    /// 旧 Input Manager（実キーボード。Active Input Handling = Both）の両方を見る。
    /// 仮想キーボードは入力の更新の外で状態が変わり wasPressedThisFrame が立たないため、
    /// フレームごとに押下状態を比べて「押した瞬間」を求める。
    /// </summary>
    public static class Keys
    {
        static readonly Key[] Tracked = { Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Space, Key.R, Key.Escape };
        static readonly UnityEngine.KeyCode[] Legacy =
        {
            UnityEngine.KeyCode.UpArrow, UnityEngine.KeyCode.DownArrow, UnityEngine.KeyCode.LeftArrow, UnityEngine.KeyCode.RightArrow,
            UnityEngine.KeyCode.Space, UnityEngine.KeyCode.R, UnityEngine.KeyCode.Escape,
        };
        static bool legacyAvailable = true;

        /// <summary>直近に押されたキーとその入力元（検証用）。</summary>
        public static string LastSource { get; private set; } = "";
        static readonly bool[] held = new bool[Tracked.Length];
        static readonly bool[] pressed = new bool[Tracked.Length];
        static readonly KeyRepeat[] repeats = { new KeyRepeat(), new KeyRepeat(), new KeyRepeat(), new KeyRepeat() };
        static readonly int[] pulses = new int[4];
        static int frame = -1;

        public static bool Up => Pressed(0);
        public static bool Down => Pressed(1);
        public static bool Left => Pressed(2);
        public static bool Right => Pressed(3);
        public static bool Space => Pressed(4);
        public static bool R => Pressed(5);
        public static bool Esc => Pressed(6);

        /// <summary>押し続けで連続する上下左右（メニューの左右・イニシャル入力）。</summary>
        public static int RepeatUp => Pulses(0);
        public static int RepeatDown => Pulses(1);
        public static int RepeatLeft => Pulses(2);
        public static int RepeatRight => Pulses(3);

        static bool Pressed(int i)
        {
            Refresh();
            return pressed[i];
        }

        static int Pulses(int i)
        {
            Refresh();
            return pulses[i];
        }

        static void Refresh()
        {
            if (frame == UnityEngine.Time.frameCount) return;
            frame = UnityEngine.Time.frameCount;
            float dt = UnityEngine.Time.unscaledDeltaTime;
            for (int i = 0; i < Tracked.Length; i++)
            {
                bool system = IsHeld(Tracked[i]);
                bool legacy = LegacyHeld(Legacy[i]);
                bool legacyDown = LegacyDown(Legacy[i]); // 1 フレームより短い押下も取りこぼさない
                bool now = system || legacy;
                pressed[i] = (now && !held[i]) || legacyDown;
                if (pressed[i]) LastSource = Tracked[i] + (legacy || legacyDown ? "(legacy)" : "(inputsystem)");
                held[i] = now;
                if (i < 4) pulses[i] = repeats[i].Update(now, dt);
            }
        }

        static bool LegacyHeld(UnityEngine.KeyCode code)
        {
            if (!legacyAvailable) return false;
            try
            {
                return UnityEngine.Input.GetKey(code);
            }
            catch (System.InvalidOperationException)
            {
                legacyAvailable = false; // Active Input Handling が Input System だけのとき
                return false;
            }
        }

        static bool LegacyDown(UnityEngine.KeyCode code)
        {
            if (!legacyAvailable) return false;
            try
            {
                return UnityEngine.Input.GetKeyDown(code);
            }
            catch (System.InvalidOperationException)
            {
                legacyAvailable = false;
                return false;
            }
        }

        public static string Devices()
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var d in InputSystem.devices) names.Add(d.name);
            return string.Join("/", names) + (legacyAvailable ? " +legacy" : "");
        }

        static bool IsHeld(Key key)
        {
            foreach (var d in InputSystem.devices)
                if (d is Keyboard kb && kb.enabled && kb[key].isPressed) return true;
            return false;
        }
    }
}

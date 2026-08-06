using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Rhino.UI;

namespace Command_Show
{
    internal sealed class CommandInputMouseCallback : MouseCallback
    {
        private readonly CommandOverlayController _controller;

        internal CommandInputMouseCallback(CommandOverlayController controller)
        {
            _controller = controller;
        }

        protected override void OnMouseDown(MouseCallbackEventArgs e)
        {
            _controller.ClearCommandInput();
            base.OnMouseDown(e);
        }
    }

    internal static class KeyboardInputTranslator
    {
        internal const int BackspaceKey = 0x08;
        internal const int TabKey = 0x09;
        internal const int EnterKey = 0x0D;
        internal const int EscapeKey = 0x1B;
        internal const int ShiftKey = 0x10;
        internal const int ControlKey = 0x11;
        internal const int AltKey = 0x12;
        internal const int SpaceKey = 0x20;

        private const uint MapVkToVsc = 0;
        private static readonly double MinimumRepeatTicks = Stopwatch.Frequency * 0.03;
        private static int _lastKey = -1;
        private static long _lastKeyTicks;

        internal static bool IsKeyDown(int key)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || key < 0 || key > 255)
                return false;

            if ((GetAsyncKeyState(key) & 0x8000) == 0)
                return false;

            var now = Stopwatch.GetTimestamp();
            if (_lastKey == key && now - _lastKeyTicks < MinimumRepeatTicks)
                return false;

            _lastKey = key;
            _lastKeyTicks = now;
            return true;
        }

        internal static bool TryGetText(int key, out string text)
        {
            text = string.Empty;
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                return false;

            // Do not mirror keyboard shortcuts such as Ctrl+C or Alt+key.
            if ((GetAsyncKeyState(ControlKey) & 0x8000) != 0 ||
                (GetAsyncKeyState(AltKey) & 0x8000) != 0)
                return false;

            var keyboardState = new byte[256];
            if (!GetKeyboardState(keyboardState))
                return false;

            var buffer = new StringBuilder(8);
            var scanCode = MapVirtualKey((uint)key, MapVkToVsc);
            var translated = ToUnicodeEx(
                (uint)key,
                scanCode,
                keyboardState,
                buffer,
                buffer.Capacity,
                0,
                GetKeyboardLayout(0));

            if (translated <= 0)
                return false;

            text = buffer.ToString(0, Math.Min(translated, buffer.Length));
            return text.Length > 0 && !char.IsControl(text[0]);
        }

        internal static string GetHeldCommandKeys()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                return string.Empty;

            var labels = new List<string>(4);
            if (IsPressed(ControlKey))
                labels.Add("Ctrl");
            if (IsPressed(AltKey))
                labels.Add("Alt");
            if (IsPressed(ShiftKey))
                labels.Add("Shift");
            if (IsPressed(TabKey))
                labels.Add("Tab");
            return string.Join(" + ", labels);
        }

        private static bool IsPressed(int key)
        {
            return (GetAsyncKeyState(key) & 0x8000) != 0;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetKeyboardState(byte[] keyState);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint code, uint mapType);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint threadId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ToUnicodeEx(
            uint virtualKey,
            uint scanCode,
            byte[] keyState,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder buffer,
            int bufferSize,
            uint flags,
            IntPtr keyboardLayout);
    }
}

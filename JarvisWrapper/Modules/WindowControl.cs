using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using JarvisWrapper.Core;

namespace JarvisWrapper.Modules
{
    public static class WindowControl
    {
        private static List<WindowInfo> windows = new List<WindowInfo>();

        public static string ListWindows()
        {
            try
            {
                windows.Clear();
                NativeAPI.EnumWindows(EnumWindowsCallback, IntPtr.Zero);
                return JsonSerializer.Serialize(windows, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        private static bool EnumWindowsCallback(IntPtr hWnd, IntPtr lParam)
        {
            if (!NativeAPI.IsWindowVisible(hWnd)) return true;
            int length = NativeAPI.GetWindowTextLength(hWnd);
            if (length == 0) return true;
            var sb = new StringBuilder(length + 1);
            NativeAPI.GetWindowText(hWnd, sb, sb.Capacity);
            NativeAPI.GetWindowThreadProcessId(hWnd, out uint pid);
            NativeAPI.GetWindowRect(hWnd, out NativeAPI.RECT rect);
            windows.Add(new WindowInfo { Handle = hWnd.ToInt64(), Title = sb.ToString(), ProcessId = (int)pid, X = rect.Left, Y = rect.Top, Width = rect.Right - rect.Left, Height = rect.Bottom - rect.Top });
            return true;
        }

        public static string ShowWindow(long handle, string action)
        {
            try
            {
                int cmd = action.ToLower() switch { "hide" => NativeAPI.SW_HIDE, "show" => NativeAPI.SW_SHOW, "minimize" => NativeAPI.SW_MINIMIZE, "maximize" => NativeAPI.SW_MAXIMIZE, "restore" => NativeAPI.SW_RESTORE, _ => NativeAPI.SW_SHOW };
                NativeAPI.ShowWindow(new IntPtr(handle), cmd);
                return $"Window {handle} action {action} applied.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string FocusWindow(long handle)
        {
            try { NativeAPI.SetForegroundWindow(new IntPtr(handle)); return $"Window {handle} focused."; }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string MoveWindow(long handle, int x, int y, int width, int height)
        {
            try { NativeAPI.MoveWindow(new IntPtr(handle), x, y, width, height, true); return $"Window {handle} moved."; }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string CloseWindow(long handle)
        {
            try { NativeAPI.PostMessage(new IntPtr(handle), NativeAPI.WM_CLOSE, IntPtr.Zero, IntPtr.Zero); return $"Window {handle} close message sent."; }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string FindWindow(string title)
        {
            try
            {
                IntPtr hWnd = NativeAPI.FindWindow(null, title);
                if (hWnd == IntPtr.Zero) return JsonSerializer.Serialize(new { error = "Window not found" });
                return JsonSerializer.Serialize(new { handle = hWnd.ToInt64(), title });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string SetCursorPosition(int x, int y)
        {
            try { NativeAPI.SetCursorPos(x, y); return $"Cursor set to ({x}, {y})."; }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string GetCursorPosition()
        {
            try { NativeAPI.GetCursorPos(out NativeAPI.POINT p); return JsonSerializer.Serialize(new { x = p.X, y = p.Y }); }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string MouseClick(string button = "left")
        {
            try
            {
                uint down, up;
                if (button.ToLower() == "right") { down = NativeAPI.MOUSEEVENTF_RIGHTDOWN; up = NativeAPI.MOUSEEVENTF_RIGHTUP; }
                else { down = NativeAPI.MOUSEEVENTF_LEFTDOWN; up = NativeAPI.MOUSEEVENTF_LEFTUP; }
                NativeAPI.mouse_event(down, 0, 0, 0, UIntPtr.Zero);
                NativeAPI.mouse_event(up, 0, 0, 0, UIntPtr.Zero);
                return $"{button} click performed.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string SendKey(byte vk, bool keyUp = false)
        {
            try { NativeAPI.keybd_event(vk, 0, keyUp ? NativeAPI.KEYEVENTF_KEYUP : NativeAPI.KEYEVENTF_KEYDOWN, UIntPtr.Zero); return $"Key {vk} {(keyUp ? "up" : "down")}."; }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string TypeText(string text)
        {
            try
            {
                foreach (char c in text)
                {
                    short vk = VkKeyScan(c);
                    byte key = (byte)(vk & 0xFF);
                    bool shift = (vk & 0x100) != 0;
                    if (shift) NativeAPI.keybd_event(0x10, 0, 0, UIntPtr.Zero);
                    NativeAPI.keybd_event(key, 0, 0, UIntPtr.Zero);
                    NativeAPI.keybd_event(key, 0, NativeAPI.KEYEVENTF_KEYUP, UIntPtr.Zero);
                    if (shift) NativeAPI.keybd_event(0x10, 0, NativeAPI.KEYEVENTF_KEYUP, UIntPtr.Zero);
                }
                return $"Typed: {text}";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        [DllImport("user32.dll")] private static extern short VkKeyScan(char ch);

        public static string GetScreenSize()
        {
            try
            {
                int w = NativeAPI.GetSystemMetrics(0);
                int h = NativeAPI.GetSystemMetrics(1);
                return JsonSerializer.Serialize(new { width = w, height = h });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        private class WindowInfo { public long Handle { get; set; } public string Title { get; set; } public int ProcessId { get; set; } public int X { get; set; } public int Y { get; set; } public int Width { get; set; } public int Height { get; set; } }
    }
}

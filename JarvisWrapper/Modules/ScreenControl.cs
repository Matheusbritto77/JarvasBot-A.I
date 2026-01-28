using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using JarvisWrapper.Core;

namespace JarvisWrapper.Modules
{
    public static class ScreenControl
    {
        public static string CaptureScreen(string outputPath)
        {
            try
            {
                int width = NativeAPI.GetSystemMetrics(0);
                int height = NativeAPI.GetSystemMetrics(1);
                using var bitmap = new Bitmap(width, height);
                using var graphics = Graphics.FromImage(bitmap);
                graphics.CopyFromScreen(0, 0, 0, 0, new Size(width, height));
                bitmap.Save(outputPath, ImageFormat.Png);
                return JsonSerializer.Serialize(new { success = true, path = outputPath, width, height });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string CaptureWindow(long handle, string outputPath)
        {
            try
            {
                NativeAPI.GetWindowRect(new IntPtr(handle), out NativeAPI.RECT rect);
                int width = rect.Right - rect.Left;
                int height = rect.Bottom - rect.Top;
                using var bitmap = new Bitmap(width, height);
                using var graphics = Graphics.FromImage(bitmap);
                graphics.CopyFromScreen(rect.Left, rect.Top, 0, 0, new Size(width, height));
                bitmap.Save(outputPath, ImageFormat.Png);
                return JsonSerializer.Serialize(new { success = true, path = outputPath, width, height });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string CaptureRegion(int x, int y, int width, int height, string outputPath)
        {
            try
            {
                using var bitmap = new Bitmap(width, height);
                using var graphics = Graphics.FromImage(bitmap);
                graphics.CopyFromScreen(x, y, 0, 0, new Size(width, height));
                bitmap.Save(outputPath, ImageFormat.Png);
                return JsonSerializer.Serialize(new { success = true, path = outputPath, x, y, width, height });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetPixelColor(int x, int y)
        {
            try
            {
                using var bitmap = new Bitmap(1, 1);
                using var graphics = Graphics.FromImage(bitmap);
                graphics.CopyFromScreen(x, y, 0, 0, new Size(1, 1));
                var color = bitmap.GetPixel(0, 0);
                return JsonSerializer.Serialize(new { x, y, R = color.R, G = color.G, B = color.B, Hex = $"#{color.R:X2}{color.G:X2}{color.B:X2}" });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetScreenInfo()
        {
            try
            {
                int width = NativeAPI.GetSystemMetrics(0);
                int height = NativeAPI.GetSystemMetrics(1);
                int monitors = NativeAPI.GetSystemMetrics(80);
                return JsonSerializer.Serialize(new { PrimaryWidth = width, PrimaryHeight = height, MonitorCount = monitors });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }
    }
}

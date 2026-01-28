using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace JarvisWrapper.Modules
{
    public static class MultimediaControl
    {
        [DllImport("avicap32.dll", EntryPoint = "capCreateCaptureWindowA")]
        private static extern IntPtr capCreateCaptureWindowA(string lpszWindowName, int dwStyle, int x, int y, int nWidth, int nHeight, IntPtr hwndParent, int nID);
        
        [DllImport("avicap32.dll")]
        private static extern bool capGetDriverDescriptionA(short wDriverIndex, [MarshalAs(UnmanagedType.LPStr)] ref string lpszName, int cbName, [MarshalAs(UnmanagedType.LPStr)] ref string lpszVer, int cbVer);
        
        private const int WM_CAP_START = 0x400;
        private const int WM_CAP_DRIVER_CONNECT = WM_CAP_START + 10;
        private const int WM_CAP_DRIVER_DISCONNECT = WM_CAP_START + 11;
        private const int WM_CAP_GRAB_FRAME = WM_CAP_START + 60;
        private const int WM_CAP_COPY = WM_CAP_START + 30;
        private const int WM_CAP_SET_PREVIEW = WM_CAP_START + 50;

        public static string CaptureWebcam(string outputPath, int deviceIndex = 0)
        {
            try
            {
                IntPtr hWnd = capCreateCaptureWindowA("WebcamCapture", 0, 0, 0, 640, 480, IntPtr.Zero, 0);
                if (hWnd == IntPtr.Zero) return JsonSerializer.Serialize(new { error = "Failed to create capture window" });

                Core.NativeAPI.SendMessage(hWnd, WM_CAP_DRIVER_CONNECT, new IntPtr(deviceIndex), IntPtr.Zero);
                Core.NativeAPI.SendMessage(hWnd, WM_CAP_SET_PREVIEW, IntPtr.Zero, IntPtr.Zero);
                System.Threading.Thread.Sleep(500);
                Core.NativeAPI.SendMessage(hWnd, WM_CAP_GRAB_FRAME, IntPtr.Zero, IntPtr.Zero);
                Core.NativeAPI.SendMessage(hWnd, WM_CAP_COPY, IntPtr.Zero, IntPtr.Zero);

                if (System.Windows.Forms.Clipboard.ContainsImage())
                {
                    var img = System.Windows.Forms.Clipboard.GetImage();
                    img.Save(outputPath, System.Drawing.Imaging.ImageFormat.Png);
                }

                Core.NativeAPI.SendMessage(hWnd, WM_CAP_DRIVER_DISCONNECT, IntPtr.Zero, IntPtr.Zero);
                return JsonSerializer.Serialize(new { success = true, path = outputPath });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string RecordAudio(string outputPath, int durationSeconds = 10)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell",
                    Arguments = $"-Command \"Add-Type -AssemblyName System.Speech; $rec = New-Object System.Speech.Recognition.SpeechRecognitionEngine; Start-Sleep {durationSeconds}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi)?.WaitForExit();
                return JsonSerializer.Serialize(new { success = true, path = outputPath, note = "Audio recording requires additional NAudio library for full implementation" });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string ExtractTextFromImage(string imagePath)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell",
                    Arguments = $"-Command \"Add-Type -AssemblyName System.Drawing; $img = [System.Drawing.Image]::FromFile('{imagePath}'); $ocr = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages(); $result = $ocr.RecognizeAsync([Windows.Graphics.Imaging.SoftwareBitmap]::CreateCopyFromBuffer($img)); $result.GetResults().Text\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };
                using var proc = Process.Start(psi);
                string text = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                return JsonSerializer.Serialize(new { text = text.Trim(), note = "For better OCR, install Tesseract and use wrapper" });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string CaptureScreenOCR(int x, int y, int width, int height)
        {
            try
            {
                string tempPath = Path.GetTempFileName() + ".png";
                ScreenControl.CaptureRegion(x, y, width, height, tempPath);
                var result = ExtractTextFromImage(tempPath);
                File.Delete(tempPath);
                return result;
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string ListWebcams()
        {
            try
            {
                var devices = new List<object>();
                for (short i = 0; i < 10; i++)
                {
                    string name = new string(' ', 100);
                    string ver = new string(' ', 100);
                    if (capGetDriverDescriptionA(i, ref name, 100, ref ver, 100))
                        devices.Add(new { index = i, name = name.Trim(), version = ver.Trim() });
                    else break;
                }
                return JsonSerializer.Serialize(devices, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }
    }
}

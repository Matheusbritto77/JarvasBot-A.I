using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JarvisWrapper.Modules
{
    public static class EventMonitor
    {
        private static FileSystemWatcher fileWatcher;
        private static List<string> fileEvents = new List<string>();
        private static Thread clipboardThread;
        private static bool clipboardRunning = false;
        private static string lastClipboard = "";

        public static string StartFileWatcher(string path, string filter = "*.*")
        {
            try
            {
                fileWatcher = new FileSystemWatcher(path, filter)
                {
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.DirectoryName,
                    IncludeSubdirectories = true
                };
                fileWatcher.Created += (s, e) => fileEvents.Add($"CREATED|{e.FullPath}|{DateTime.Now:O}");
                fileWatcher.Changed += (s, e) => fileEvents.Add($"CHANGED|{e.FullPath}|{DateTime.Now:O}");
                fileWatcher.Deleted += (s, e) => fileEvents.Add($"DELETED|{e.FullPath}|{DateTime.Now:O}");
                fileWatcher.Renamed += (s, e) => fileEvents.Add($"RENAMED|{e.OldFullPath}|{e.FullPath}|{DateTime.Now:O}");
                fileWatcher.EnableRaisingEvents = true;
                return JsonSerializer.Serialize(new { success = true, watching = path });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string StopFileWatcher()
        {
            try { fileWatcher?.Dispose(); fileWatcher = null; return "File watcher stopped."; }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string GetFileEvents()
        {
            try
            {
                var events = new List<string>(fileEvents);
                fileEvents.Clear();
                return JsonSerializer.Serialize(events, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string MonitorProcess(string processName, int intervalMs = 1000)
        {
            try
            {
                var thread = new Thread(() =>
                {
                    bool wasRunning = false;
                    while (true)
                    {
                        var procs = Process.GetProcessesByName(processName);
                        bool isRunning = procs.Length > 0;
                        if (isRunning && !wasRunning)
                            Console.WriteLine($"PROCESS_STARTED|{processName}|{procs[0].Id}");
                        else if (!isRunning && wasRunning)
                            Console.WriteLine($"PROCESS_STOPPED|{processName}");
                        wasRunning = isRunning;
                        Thread.Sleep(intervalMs);
                    }
                });
                thread.IsBackground = true;
                thread.Start();
                return $"Monitoring process: {processName}";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string StartClipboardMonitor()
        {
            try
            {
                if (clipboardRunning) return "Clipboard monitor already running.";
                clipboardRunning = true;
                clipboardThread = new Thread(() =>
                {
                    while (clipboardRunning)
                    {
                        try
                        {
                            if (Clipboard.ContainsText())
                            {
                                string text = Clipboard.GetText();
                                if (text != lastClipboard)
                                {
                                    Console.WriteLine($"CLIPBOARD|{DateTime.Now:O}|{text}");
                                    lastClipboard = text;
                                }
                            }
                        }
                        catch { }
                        Thread.Sleep(500);
                    }
                });
                clipboardThread.SetApartmentState(ApartmentState.STA);
                clipboardThread.IsBackground = true;
                clipboardThread.Start();
                return "Clipboard monitor started.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string StopClipboardMonitor()
        {
            clipboardRunning = false;
            return "Clipboard monitor stopped.";
        }
    }
}

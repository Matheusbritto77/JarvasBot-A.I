using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;

namespace JarvisWrapper.Modules
{
    public static class AIOptimized
    {
        public static string GetContextSnapshot()
        {
            try
            {
                var topProcesses = Process.GetProcesses()
                    .OrderByDescending(p => p.WorkingSet64)
                    .Take(10)
                    .Select(p => new { p.ProcessName, MemoryMB = p.WorkingSet64 / (1024 * 1024), p.Id })
                    .ToList();

                var activeWindow = WindowControl.ListWindows();
                
                var recentFiles = new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Recent))
                    .GetFiles()
                    .OrderByDescending(f => f.LastWriteTime)
                    .Take(10)
                    .Select(f => new { f.Name, Modified = f.LastWriteTime })
                    .ToList();

                var cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                cpuCounter.NextValue();
                System.Threading.Thread.Sleep(100);
                float cpuUsage = cpuCounter.NextValue();

                var memStatus = new Core.NativeAPI.MEMORYSTATUSEX 
                { 
                    dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(Core.NativeAPI.MEMORYSTATUSEX)) 
                };
                Core.NativeAPI.GlobalMemoryStatusEx(ref memStatus);

                var snapshot = new
                {
                    Timestamp = DateTime.Now,
                    System = new
                    {
                        CpuPercent = cpuUsage,
                        MemoryUsedPercent = memStatus.dwMemoryLoad,
                        TotalMemoryGB = memStatus.ullTotalPhys / (1024.0 * 1024 * 1024),
                        AvailableMemoryGB = memStatus.ullAvailPhys / (1024.0 * 1024 * 1024)
                    },
                    TopProcesses = topProcesses,
                    ActiveWindows = JsonSerializer.Deserialize<object>(activeWindow),
                    RecentFiles = recentFiles,
                    CurrentDirectory = Directory.GetCurrentDirectory()
                };

                return JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string ExecuteDynamicCSharp(string code)
        {
            try
            {
                // Usar PowerShell com Add-Type para executar C# dinamicamente
                string psScript = $@"
Add-Type -Language CSharp -TypeDefinition @'
using System;
public class DynamicCode {{
    public static object Execute() {{
        {code}
    }}
}}
'@
[DynamicCode]::Execute()
";
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell",
                    Arguments = $"-NoProfile -Command \"{psScript.Replace("\"", "`\"")}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                
                using var process = Process.Start(psi);
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                
                if (!string.IsNullOrEmpty(error))
                    return JsonSerializer.Serialize(new { error });
                    
                return output.Trim();
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetAISuggestions()
        {
            try
            {
                var suggestions = new List<string>();
                
                // Check system health
                var cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                cpuCounter.NextValue();
                System.Threading.Thread.Sleep(100);
                float cpuUsage = cpuCounter.NextValue();
                
                if (cpuUsage > 80)
                    suggestions.Add("High CPU usage detected. Consider closing unnecessary processes.");

                var memStatus = new Core.NativeAPI.MEMORYSTATUSEX 
                { 
                    dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(Core.NativeAPI.MEMORYSTATUSEX)) 
                };
                Core.NativeAPI.GlobalMemoryStatusEx(ref memStatus);
                
                if (memStatus.dwMemoryLoad > 85)
                    suggestions.Add("Memory usage is high. Recommend freeing up RAM.");

                // Check disk space
                foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
                {
                    double freePercent = (double)drive.AvailableFreeSpace / drive.TotalSize * 100;
                    if (freePercent < 10)
                        suggestions.Add($"Drive {drive.Name} has less than 10% free space.");
                }

                // Check for updates
                var lastBootTime = DateTime.Now - TimeSpan.FromMilliseconds(Environment.TickCount64);
                if ((DateTime.Now - lastBootTime).TotalDays > 7)
                    suggestions.Add("System has been running for over 7 days. Consider restarting.");

                return JsonSerializer.Serialize(new { suggestions, timestamp = DateTime.Now }, 
                    new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string AnalyzeSystemBehavior(int durationSeconds = 5)
        {
            try
            {
                var cpuSamples = new List<float>();
                var memSamples = new List<uint>();
                var cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");

                for (int i = 0; i < durationSeconds; i++)
                {
                    cpuSamples.Add(cpuCounter.NextValue());
                    var memStatus = new Core.NativeAPI.MEMORYSTATUSEX 
                    { 
                        dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(Core.NativeAPI.MEMORYSTATUSEX)) 
                    };
                    Core.NativeAPI.GlobalMemoryStatusEx(ref memStatus);
                    memSamples.Add(memStatus.dwMemoryLoad);
                    System.Threading.Thread.Sleep(1000);
                }

                var analysis = new
                {
                    Duration = durationSeconds,
                    CPU = new { Avg = cpuSamples.Average(), Max = cpuSamples.Max(), Min = cpuSamples.Min() },
                    Memory = new { Avg = memSamples.Select(x => (double)x).Average(), Max = memSamples.Max(), Min = memSamples.Min() }
                };

                return JsonSerializer.Serialize(analysis, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }
    }
}

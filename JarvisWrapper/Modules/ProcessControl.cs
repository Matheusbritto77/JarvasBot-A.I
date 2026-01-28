using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using JarvisWrapper.Core;

namespace JarvisWrapper.Modules
{
    /// <summary>
    /// Advanced process control with kernel-level access
    /// </summary>
    public static class ProcessControl
    {
        public static string ListProcesses()
        {
            try
            {
                var processes = Process.GetProcesses()
                    .Select(p =>
                    {
                        try
                        {
                            return new
                            {
                                Id = p.Id,
                                Name = p.ProcessName,
                                MemoryMB = p.WorkingSet64 / (1024 * 1024),
                                Threads = p.Threads.Count,
                                Title = p.MainWindowTitle
                            };
                        }
                        catch
                        {
                            return new
                            {
                                Id = p.Id,
                                Name = p.ProcessName,
                                MemoryMB = 0L,
                                Threads = 0,
                                Title = ""
                            };
                        }
                    })
                    .OrderBy(p => p.Name);

                return JsonSerializer.Serialize(processes, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string GetProcessDetails(int pid)
        {
            try
            {
                var p = Process.GetProcessById(pid);
                var info = new
                {
                    Id = p.Id,
                    Name = p.ProcessName,
                    FileName = TryGet(() => p.MainModule?.FileName),
                    MemoryMB = p.WorkingSet64 / (1024 * 1024),
                    VirtualMemoryMB = p.VirtualMemorySize64 / (1024 * 1024),
                    Threads = p.Threads.Count,
                    Handles = p.HandleCount,
                    StartTime = TryGet(() => p.StartTime.ToString()),
                    Priority = TryGet(() => p.PriorityClass.ToString()),
                    Title = p.MainWindowTitle,
                    Responding = TryGet(() => p.Responding)
                };
                return JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string KillProcess(int pid)
        {
            try
            {
                PrivilegeManager.EnableDebugPrivilege();
                var p = Process.GetProcessById(pid);
                p.Kill();
                return $"Process {pid} terminated.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string ForceKillProcess(int pid)
        {
            try
            {
                PrivilegeManager.EnableDebugPrivilege();
                IntPtr hProcess = NativeAPI.OpenProcess(NativeAPI.PROCESS_ALL_ACCESS, false, pid);
                if (hProcess == IntPtr.Zero)
                    return $"Error: Could not open process {pid}";

                bool result = NativeAPI.TerminateProcess(hProcess, 1);
                NativeAPI.CloseHandle(hProcess);
                return result ? $"Process {pid} force terminated." : $"Failed to terminate {pid}";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string SuspendProcess(int pid)
        {
            try
            {
                PrivilegeManager.EnableDebugPrivilege();
                IntPtr hProcess = NativeAPI.OpenProcess(NativeAPI.PROCESS_ALL_ACCESS, false, pid);
                if (hProcess == IntPtr.Zero)
                    return $"Error: Could not open process {pid}";

                int result = NativeAPI.NtSuspendProcess(hProcess);
                NativeAPI.CloseHandle(hProcess);
                return result == 0 ? $"Process {pid} suspended." : $"Failed to suspend {pid}";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string ResumeProcess(int pid)
        {
            try
            {
                PrivilegeManager.EnableDebugPrivilege();
                IntPtr hProcess = NativeAPI.OpenProcess(NativeAPI.PROCESS_ALL_ACCESS, false, pid);
                if (hProcess == IntPtr.Zero)
                    return $"Error: Could not open process {pid}";

                int result = NativeAPI.NtResumeProcess(hProcess);
                NativeAPI.CloseHandle(hProcess);
                return result == 0 ? $"Process {pid} resumed." : $"Failed to resume {pid}";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string SetProcessPriority(int pid, string priority)
        {
            try
            {
                var p = Process.GetProcessById(pid);
                ProcessPriorityClass priorityClass = priority.ToLower() switch
                {
                    "realtime" => ProcessPriorityClass.RealTime,
                    "high" => ProcessPriorityClass.High,
                    "abovenormal" => ProcessPriorityClass.AboveNormal,
                    "normal" => ProcessPriorityClass.Normal,
                    "belownormal" => ProcessPriorityClass.BelowNormal,
                    "idle" => ProcessPriorityClass.Idle,
                    _ => ProcessPriorityClass.Normal
                };
                p.PriorityClass = priorityClass;
                return $"Process {pid} priority set to {priority}";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string StartProcessAdvanced(string path, string args = "", bool hidden = false, bool elevated = false)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = args,
                    UseShellExecute = true,
                    Verb = elevated ? "runas" : "",
                    WindowStyle = hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal
                };

                var proc = Process.Start(startInfo);
                return JsonSerializer.Serialize(new { success = true, pid = proc?.Id });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { success = false, error = ex.Message });
            }
        }

        public static string ReadProcessMemory(int pid, long address, int size)
        {
            try
            {
                PrivilegeManager.EnableDebugPrivilege();
                IntPtr hProcess = NativeAPI.OpenProcess(NativeAPI.PROCESS_VM_READ, false, pid);
                if (hProcess == IntPtr.Zero)
                    return JsonSerializer.Serialize(new { error = "Could not open process" });

                byte[] buffer = new byte[size];
                int bytesRead;
                bool result = NativeAPI.ReadProcessMemory(hProcess, new IntPtr(address), buffer, size, out bytesRead);
                NativeAPI.CloseHandle(hProcess);

                if (!result)
                    return JsonSerializer.Serialize(new { error = "Failed to read memory" });

                return JsonSerializer.Serialize(new
                {
                    success = true,
                    bytesRead,
                    data = Convert.ToBase64String(buffer, 0, bytesRead),
                    hex = BitConverter.ToString(buffer, 0, bytesRead).Replace("-", " ")
                });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string WriteProcessMemory(int pid, long address, byte[] data)
        {
            try
            {
                PrivilegeManager.EnableDebugPrivilege();
                IntPtr hProcess = NativeAPI.OpenProcess(NativeAPI.PROCESS_VM_WRITE | NativeAPI.PROCESS_VM_OPERATION, false, pid);
                if (hProcess == IntPtr.Zero)
                    return JsonSerializer.Serialize(new { error = "Could not open process" });

                int bytesWritten;
                bool result = NativeAPI.WriteProcessMemory(hProcess, new IntPtr(address), data, data.Length, out bytesWritten);
                NativeAPI.CloseHandle(hProcess);

                return JsonSerializer.Serialize(new { success = result, bytesWritten });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        private static T TryGet<T>(Func<T> func, T defaultValue = default)
        {
            try { return func(); }
            catch { return defaultValue; }
        }
    }
}

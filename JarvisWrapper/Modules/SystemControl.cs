using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using JarvisWrapper.Core;

namespace JarvisWrapper.Modules
{
    /// <summary>
    /// System-level control: shutdown, restart, sleep, lock, etc.
    /// </summary>
    public static class SystemControl
    {
        public static string Shutdown(int timeout = 0, string message = "", bool force = false)
        {
            try
            {
                PrivilegeManager.EnableShutdownPrivilege();
                uint flags = force ? 0x00000004u : 0;
                bool result = NativeAPI.InitiateSystemShutdownEx(null, message, (uint)timeout, force, false, flags);
                return result ? "Shutdown initiated." : "Failed to initiate shutdown.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string Restart(int timeout = 0, string message = "", bool force = false)
        {
            try
            {
                PrivilegeManager.EnableShutdownPrivilege();
                bool result = NativeAPI.InitiateSystemShutdownEx(null, message, (uint)timeout, force, true, 0);
                return result ? "Restart initiated." : "Failed to initiate restart.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string AbortShutdown()
        {
            try
            {
                PrivilegeManager.EnableShutdownPrivilege();
                bool result = NativeAPI.AbortSystemShutdown(null);
                return result ? "Shutdown aborted." : "Failed to abort shutdown.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string Sleep()
        {
            try
            {
                NativeAPI.SetSuspendState(false, false, false);
                return "Sleep initiated.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string Hibernate()
        {
            try
            {
                NativeAPI.SetSuspendState(true, false, false);
                return "Hibernate initiated.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string Lock()
        {
            try
            {
                NativeAPI.LockWorkStation();
                return "Workstation locked.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string Logoff(bool force = false)
        {
            try
            {
                uint flags = NativeAPI.EWX_LOGOFF;
                if (force) flags |= NativeAPI.EWX_FORCE;
                NativeAPI.ExitWindowsEx(flags, 0);
                return "Logoff initiated.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string GetSystemInfo()
        {
            try
            {
                var memStatus = new NativeAPI.MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(NativeAPI.MEMORYSTATUSEX)) };
                NativeAPI.GlobalMemoryStatusEx(ref memStatus);

                var cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                cpuCounter.NextValue();
                System.Threading.Thread.Sleep(100);
                float cpuUsage = cpuCounter.NextValue();

                var info = new
                {
                    MachineName = Environment.MachineName,
                    UserName = Environment.UserName,
                    OSVersion = Environment.OSVersion.ToString(),
                    ProcessorCount = Environment.ProcessorCount,
                    Is64Bit = Environment.Is64BitOperatingSystem,
                    SystemDirectory = Environment.SystemDirectory,
                    TickCount = Environment.TickCount64,
                    Memory = new
                    {
                        LoadPercent = memStatus.dwMemoryLoad,
                        TotalPhysicalMB = memStatus.ullTotalPhys / (1024 * 1024),
                        AvailablePhysicalMB = memStatus.ullAvailPhys / (1024 * 1024),
                        TotalVirtualMB = memStatus.ullTotalVirtual / (1024 * 1024),
                        AvailableVirtualMB = memStatus.ullAvailVirtual / (1024 * 1024)
                    },
                    CpuUsagePercent = cpuUsage
                };

                return JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string SetSystemTime(int year, int month, int day, int hour, int minute, int second)
        {
            try
            {
                PrivilegeManager.EnablePrivilege("SeSystemtimePrivilege");
                var st = new NativeAPI.SYSTEMTIME
                {
                    wYear = (ushort)year,
                    wMonth = (ushort)month,
                    wDay = (ushort)day,
                    wHour = (ushort)hour,
                    wMinute = (ushort)minute,
                    wSecond = (ushort)second
                };
                bool result = NativeAPI.SetSystemTime(ref st);
                return result ? "System time set." : "Failed to set system time.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string EmptyRecycleBin()
        {
            try
            {
                NativeAPI.SHEmptyRecycleBin(IntPtr.Zero, null, 0x00000001 | 0x00000002 | 0x00000004);
                return "Recycle bin emptied.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        public static string GetDriveInfo()
        {
            try
            {
                var drives = System.IO.DriveInfo.GetDrives();
                var info = new System.Collections.Generic.List<object>();

                foreach (var drive in drives)
                {
                    try
                    {
                        if (drive.IsReady)
                        {
                            info.Add(new
                            {
                                Name = drive.Name,
                                Label = drive.VolumeLabel,
                                Type = drive.DriveType.ToString(),
                                Format = drive.DriveFormat,
                                TotalSizeGB = drive.TotalSize / (1024 * 1024 * 1024),
                                FreeSpaceGB = drive.TotalFreeSpace / (1024 * 1024 * 1024),
                                AvailableGB = drive.AvailableFreeSpace / (1024 * 1024 * 1024)
                            });
                        }
                    }
                    catch { }
                }

                return JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string BlockInput(bool block)
        {
            try
            {
                NativeAPI.BlockInput(block);
                return block ? "Input blocked." : "Input unblocked.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }
    }
}

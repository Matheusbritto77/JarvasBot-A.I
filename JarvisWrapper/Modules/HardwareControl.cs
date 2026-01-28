using System;
using System.Diagnostics;
using System.Management;
using System.Text.Json;
using System.Linq;

namespace JarvisWrapper.Modules
{
    public static class HardwareControl
    {
        public static string GetCpuInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor");
                var info = searcher.Get().Cast<ManagementObject>().Select(cpu => new
                {
                    Name = cpu["Name"], Manufacturer = cpu["Manufacturer"], Cores = cpu["NumberOfCores"], LogicalProcessors = cpu["NumberOfLogicalProcessors"],
                    MaxClockSpeed = cpu["MaxClockSpeed"], CurrentClockSpeed = cpu["CurrentClockSpeed"], Architecture = cpu["Architecture"]
                }).FirstOrDefault();
                return JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetMemoryInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory");
                var modules = searcher.Get().Cast<ManagementObject>().Select(m => new { Capacity = (ulong)m["Capacity"] / (1024 * 1024 * 1024), Speed = m["Speed"], Manufacturer = m["Manufacturer"], PartNumber = m["PartNumber"] });
                return JsonSerializer.Serialize(modules, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetDiskInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive");
                var disks = searcher.Get().Cast<ManagementObject>().Select(d => new { Model = d["Model"], Size = (ulong)d["Size"] / (1024 * 1024 * 1024), InterfaceType = d["InterfaceType"], MediaType = d["MediaType"], SerialNumber = d["SerialNumber"] });
                return JsonSerializer.Serialize(disks, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetGpuInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
                var gpus = searcher.Get().Cast<ManagementObject>().Select(g => new { Name = g["Name"], AdapterRAM = g["AdapterRAM"] != null ? (ulong)g["AdapterRAM"] / (1024 * 1024) : 0, DriverVersion = g["DriverVersion"], CurrentResolution = $"{g["CurrentHorizontalResolution"]}x{g["CurrentVerticalResolution"]}" });
                return JsonSerializer.Serialize(gpus, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetMotherboardInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_BaseBoard");
                var info = searcher.Get().Cast<ManagementObject>().Select(b => new { Manufacturer = b["Manufacturer"], Product = b["Product"], SerialNumber = b["SerialNumber"] }).FirstOrDefault();
                return JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetBiosInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_BIOS");
                var info = searcher.Get().Cast<ManagementObject>().Select(b => new { Manufacturer = b["Manufacturer"], Name = b["Name"], Version = b["Version"], SerialNumber = b["SerialNumber"], ReleaseDate = b["ReleaseDate"] }).FirstOrDefault();
                return JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetBatteryInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Battery");
                var info = searcher.Get().Cast<ManagementObject>().Select(b => new { Status = b["Status"], EstimatedChargeRemaining = b["EstimatedChargeRemaining"], EstimatedRunTime = b["EstimatedRunTime"], BatteryStatus = b["BatteryStatus"] }).FirstOrDefault();
                return info != null ? JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true }) : JsonSerializer.Serialize(new { message = "No battery detected" });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetTemperature()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM MSAcpi_ThermalZoneTemperature");
                var temps = searcher.Get().Cast<ManagementObject>().Select(t => new { CurrentTemp = ((uint)t["CurrentTemperature"] - 2732) / 10.0 });
                return JsonSerializer.Serialize(temps, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message, note = "Temperature sensors may require elevated privileges or may not be available on all systems" }); }
        }

        public static string GetAllHardwareInfo()
        {
            return JsonSerializer.Serialize(new { CPU = JsonSerializer.Deserialize<object>(GetCpuInfo()), Memory = JsonSerializer.Deserialize<object>(GetMemoryInfo()), Disk = JsonSerializer.Deserialize<object>(GetDiskInfo()), GPU = JsonSerializer.Deserialize<object>(GetGpuInfo()), Motherboard = JsonSerializer.Deserialize<object>(GetMotherboardInfo()), BIOS = JsonSerializer.Deserialize<object>(GetBiosInfo()), Battery = JsonSerializer.Deserialize<object>(GetBatteryInfo()) }, new JsonSerializerOptions { WriteIndented = true });
        }

        public static string EjectDrive(string driveLetter)
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "powershell", Arguments = $"-Command \"$vol = Get-WmiObject -Class Win32_Volume -Filter \\\"DriveLetter='{driveLetter}:'\\\"; $vol.DismountVolume($true, $true)\"", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using var proc = Process.Start(psi);
                proc.WaitForExit();
                return $"Drive {driveLetter} ejected.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string SetVolume(int level)
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "powershell", Arguments = $"-Command \"(New-Object -ComObject WScript.Shell).SendKeys([char]173)\"", UseShellExecute = false, CreateNoWindow = true };
                // Using nircmd or PowerShell for volume is complex, simplest is via SendKeys or COM
                using var proc = Process.Start(new ProcessStartInfo { FileName = "nircmd.exe", Arguments = $"setsysvolume {level * 655}", UseShellExecute = false, CreateNoWindow = true });
                return $"Volume set to {level}%";
            }
            catch (Exception ex) { return $"Error: {ex.Message} - Note: nircmd.exe may be required for volume control"; }
        }

        public static string SetBrightness(int level)
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "powershell", Arguments = $"-Command \"(Get-WmiObject -Namespace root/WMI -Class WmiMonitorBrightnessMethods).WmiSetBrightness(1,{level})\"", UseShellExecute = false, CreateNoWindow = true };
                using var proc = Process.Start(psi);
                proc.WaitForExit();
                return $"Brightness set to {level}%";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }
    }
}

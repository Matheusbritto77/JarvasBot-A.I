using System;
using System.Management;
using System.Text.Json;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;

namespace JarvisWrapper.Modules
{
    public static class USBControl
    {
        public static string ListUSBDevices()
        {
            try
            {
                var devices = new List<object>();
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_USBHub"))
                {
                    foreach (ManagementObject device in searcher.Get())
                    {
                        devices.Add(new
                        {
                            DeviceID = device["DeviceID"],
                            Description = device["Description"],
                            Name = device["Name"],
                            Status = device["Status"]
                        });
                    }
                }
                return JsonSerializer.Serialize(devices, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetUSBDrives()
        {
            try
            {
                var drives = System.IO.DriveInfo.GetDrives()
                    .Where(d => d.DriveType == System.IO.DriveType.Removable && d.IsReady)
                    .Select(d => new
                    {
                        Name = d.Name,
                        Label = d.VolumeLabel,
                        TotalSizeGB = d.TotalSize / (1024.0 * 1024 * 1024),
                        FreeSpaceGB = d.AvailableFreeSpace / (1024.0 * 1024 * 1024)
                    });
                return JsonSerializer.Serialize(drives, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string EjectUSB(string driveLetter)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell",
                    Arguments = $"-Command \"$driveEject = New-Object -comObject Shell.Application; $driveEject.Namespace(17).ParseName('{driveLetter}:').InvokeVerb('Eject')\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi)?.WaitForExit();
                return $"USB drive {driveLetter}: ejected.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string DisableUSBDevice(string deviceId)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "pnputil",
                    Arguments = $"/disable-device \"{deviceId}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    Verb = "runas"
                };
                using var proc = Process.Start(psi);
                var output = proc?.StandardOutput.ReadToEnd();
                proc?.WaitForExit();
                return output ?? "Device disabled";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string ListBluetoothDevices()
        {
            try
            {
                var devices = new List<object>();
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE Service='BTHUSB'"))
                {
                    foreach (ManagementObject device in searcher.Get())
                    {
                        devices.Add(new
                        {
                            Name = device["Name"],
                            DeviceID = device["DeviceID"],
                            Status = device["Status"]
                        });
                    }
                }
                return JsonSerializer.Serialize(devices, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string ScanBluetoothDevices()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell",
                    Arguments = "-Command \"Get-PnpDevice | Where-Object {$_.Class -eq 'Bluetooth'}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };
                using var proc = Process.Start(psi);
                var output = proc?.StandardOutput.ReadToEnd();
                proc?.WaitForExit();
                return output ?? "";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string GetUSBHistory()
        {
            try
            {
                var history = new List<object>();
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_USBControllerDevice"))
                {
                    foreach (ManagementObject device in searcher.Get())
                    {
                        string dependent = device["Dependent"].ToString();
                        if (dependent.Contains("USB"))
                        {
                            history.Add(new { Device = dependent, Time = DateTime.Now });
                        }
                    }
                }
                return JsonSerializer.Serialize(history, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string BlockUSB(bool block)
        {
            try
            {
                string regPath = @"SYSTEM\CurrentControlSet\Services\USBSTOR";
                using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(regPath, true))
                {
                    key?.SetValue("Start", block ? 4 : 3);
                }
                return block ? "USB storage blocked." : "USB storage enabled.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }
    }
}

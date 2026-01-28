using System;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Net.Sockets;
using System.Net;
using System.Diagnostics;

namespace JarvisWrapper.Modules
{
    public static class KernelControl
    {
        public static string SendDeviceIoControl(string devicePath, uint ioControlCode, byte[] inputBuffer, int outputBufferSize)
        {
            try
            {
                IntPtr hDevice = Core.NativeAPI.CreateFile(
                    devicePath,
                    0xC0000000, // GENERIC_READ | GENERIC_WRITE
                    0,
                    IntPtr.Zero,
                    3, // OPEN_EXISTING
                    0,
                    IntPtr.Zero
                );

                if (hDevice == new IntPtr(-1))
                    return JsonSerializer.Serialize(new { error = "Failed to open device" });

                byte[] outputBuffer = new byte[outputBufferSize];
                IntPtr inputPtr = Marshal.AllocHGlobal(inputBuffer.Length);
                IntPtr outputPtr = Marshal.AllocHGlobal(outputBufferSize);
                Marshal.Copy(inputBuffer, 0, inputPtr, inputBuffer.Length);

                uint bytesReturned;
                bool result = Core.NativeAPI.DeviceIoControl(
                    hDevice,
                    ioControlCode,
                    inputPtr,
                    (uint)inputBuffer.Length,
                    outputPtr,
                    (uint)outputBufferSize,
                    out bytesReturned,
                    IntPtr.Zero
                );

                Marshal.Copy(outputPtr, outputBuffer, 0, (int)bytesReturned);
                Marshal.FreeHGlobal(inputPtr);
                Marshal.FreeHGlobal(outputPtr);
                Core.NativeAPI.CloseHandle(hDevice);

                if (!result)
                    return JsonSerializer.Serialize(new { error = "IOCTL failed", lastError = Core.NativeAPI.GetLastError() });

                return JsonSerializer.Serialize(new 
                { 
                    success = true, 
                    bytesReturned, 
                    output = Convert.ToBase64String(outputBuffer, 0, (int)bytesReturned) 
                });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string InstallDriver(string driverPath, string serviceName)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = $"create {serviceName} type= kernel binPath= \"{driverPath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    Verb = "runas"
                };
                using var proc = Process.Start(psi);
                var output = proc?.StandardOutput.ReadToEnd();
                proc?.WaitForExit();
                return output ?? "Driver service created. Use 'sc start' to load it.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string LoadDriver(string serviceName)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = $"start {serviceName}",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    Verb = "runas"
                };
                using var proc = Process.Start(psi);
                var output = proc?.StandardOutput.ReadToEnd();
                proc?.WaitForExit();
                return output ?? "Driver loaded";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string UnloadDriver(string serviceName)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "sc.exe",
                    Arguments = $"stop {serviceName}",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    Verb = "runas"
                };
                using var proc = Process.Start(psi);
                var output = proc?.StandardOutput.ReadToEnd();
                proc?.WaitForExit();
                return output ?? "Driver unloaded";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string SendRawPacket(string destinationIP, int port, byte[] data)
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Raw, ProtocolType.Raw);
                socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.HeaderIncluded, true);
                
                var destEndPoint = new IPEndPoint(IPAddress.Parse(destinationIP), port);
                int bytesSent = socket.SendTo(data, destEndPoint);
                
                return JsonSerializer.Serialize(new { success = true, bytesSent, note = "Raw sockets require admin privileges" });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string CreateRawSocket(string protocol = "TCP")
        {
            try
            {
                ProtocolType protoType = protocol.ToUpper() switch
                {
                    "TCP" => ProtocolType.Tcp,
                    "UDP" => ProtocolType.Udp,
                    "ICMP" => ProtocolType.Icmp,
                    _ => ProtocolType.Raw
                };

                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Raw, protoType);
                return JsonSerializer.Serialize(new { success = true, socketHandle = socket.Handle.ToInt64(), protocol });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetKernelModules()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell",
                    Arguments = "-Command \"Get-WmiObject Win32_SystemDriver | Select-Object Name, State, PathName\"",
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
    }
}

using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using System.Linq;
using System.Diagnostics;

namespace JarvisWrapper.Modules
{
    public static class NetworkControl
    {
        public static string GetNetworkInterfaces()
        {
            try
            {
                var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                    .Select(n => new
                    {
                        Name = n.Name, Description = n.Description, Type = n.NetworkInterfaceType.ToString(),
                        Status = n.OperationalStatus.ToString(), Speed = n.Speed / 1000000 + " Mbps",
                        MacAddress = n.GetPhysicalAddress().ToString(),
                        IPv4 = GetIPv4(n), IPv6 = GetIPv6(n)
                    });
                return JsonSerializer.Serialize(interfaces, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        private static string GetIPv4(NetworkInterface n)
        {
            try { return n.GetIPProperties().UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString() ?? "N/A"; }
            catch { return "N/A"; }
        }

        private static string GetIPv6(NetworkInterface n)
        {
            try { return n.GetIPProperties().UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6)?.Address.ToString() ?? "N/A"; }
            catch { return "N/A"; }
        }

        public static string GetNetworkStats()
        {
            try
            {
                var stats = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up)
                    .Select(n => {
                        var s = n.GetIPv4Statistics();
                        return new { Name = n.Name, BytesSent = s.BytesSent, BytesReceived = s.BytesReceived, PacketsSent = s.UnicastPacketsSent, PacketsReceived = s.UnicastPacketsReceived };
                    });
                return JsonSerializer.Serialize(stats, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string Ping(string host, int timeout = 3000)
        {
            try
            {
                using var ping = new Ping();
                var reply = ping.Send(host, timeout);
                return JsonSerializer.Serialize(new { Host = host, Status = reply.Status.ToString(), RoundtripMs = reply.RoundtripTime, TTL = reply.Options?.Ttl ?? 0 });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetActiveConnections()
        {
            try
            {
                var props = IPGlobalProperties.GetIPGlobalProperties();
                var tcpConnections = props.GetActiveTcpConnections()
                    .Select(c => new { Local = c.LocalEndPoint.ToString(), Remote = c.RemoteEndPoint.ToString(), State = c.State.ToString() });
                return JsonSerializer.Serialize(tcpConnections, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetTcpListeners()
        {
            try
            {
                var props = IPGlobalProperties.GetIPGlobalProperties();
                var listeners = props.GetActiveTcpListeners().Select(l => l.ToString());
                return JsonSerializer.Serialize(listeners, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetUdpListeners()
        {
            try
            {
                var props = IPGlobalProperties.GetIPGlobalProperties();
                var listeners = props.GetActiveUdpListeners().Select(l => l.ToString());
                return JsonSerializer.Serialize(listeners, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string SetAdapter(string adapterName, bool enable)
        {
            try
            {
                var action = enable ? "enable" : "disable";
                var psi = new ProcessStartInfo { FileName = "netsh", Arguments = $"interface set interface \"{adapterName}\" {action}", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using var proc = Process.Start(psi);
                proc.WaitForExit();
                return proc.ExitCode == 0 ? $"Adapter {adapterName} {action}d." : $"Error: {proc.StandardError.ReadToEnd()}";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string FlushDns()
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "ipconfig", Arguments = "/flushdns", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using var proc = Process.Start(psi);
                var output = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                return output;
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string GetRoutingTable()
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "route", Arguments = "print", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using var proc = Process.Start(psi);
                var output = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                return output;
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string AddFirewallRule(string name, string program, string action = "allow", string direction = "in")
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "netsh", Arguments = $"advfirewall firewall add rule name=\"{name}\" dir={direction} action={action} program=\"{program}\"", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using var proc = Process.Start(psi);
                proc.WaitForExit();
                return proc.ExitCode == 0 ? $"Firewall rule {name} added." : $"Error: {proc.StandardError.ReadToEnd()}";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string DeleteFirewallRule(string name)
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "netsh", Arguments = $"advfirewall firewall delete rule name=\"{name}\"", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using var proc = Process.Start(psi);
                proc.WaitForExit();
                return proc.ExitCode == 0 ? $"Firewall rule {name} deleted." : $"Error: {proc.StandardError.ReadToEnd()}";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string SetFirewall(bool enable)
        {
            try
            {
                var state = enable ? "on" : "off";
                var psi = new ProcessStartInfo { FileName = "netsh", Arguments = $"advfirewall set allprofiles state {state}", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using var proc = Process.Start(psi);
                proc.WaitForExit();
                return proc.ExitCode == 0 ? $"Firewall {state}." : $"Error: {proc.StandardError.ReadToEnd()}";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }
    }
}

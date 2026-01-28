using System;
using System.Linq;
using System.ServiceProcess;
using System.Text.Json;

namespace JarvisWrapper.Modules
{
    public static class ServiceControl
    {
        public static string ListServices()
        {
            try
            {
                var services = ServiceController.GetServices()
                    .Select(s => new { Name = s.ServiceName, DisplayName = s.DisplayName, Status = s.Status.ToString() })
                    .OrderBy(s => s.DisplayName);
                return JsonSerializer.Serialize(services, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetServiceStatus(string serviceName)
        {
            try
            {
                using var service = new ServiceController(serviceName);
                return JsonSerializer.Serialize(new
                {
                    Name = service.ServiceName, DisplayName = service.DisplayName, Status = service.Status.ToString(),
                    CanStop = service.CanStop, CanPauseAndContinue = service.CanPauseAndContinue
                }, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string StartService(string serviceName, int timeout = 30)
        {
            try
            {
                using var service = new ServiceController(serviceName);
                if (service.Status == ServiceControllerStatus.Running) return $"Service {serviceName} already running.";
                service.Start();
                service.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(timeout));
                return $"Service {serviceName} started.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string StopService(string serviceName, int timeout = 30)
        {
            try
            {
                using var service = new ServiceController(serviceName);
                if (service.Status == ServiceControllerStatus.Stopped) return $"Service {serviceName} already stopped.";
                if (!service.CanStop) return $"Service {serviceName} cannot be stopped.";
                service.Stop();
                service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(timeout));
                return $"Service {serviceName} stopped.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string RestartService(string serviceName, int timeout = 30)
        {
            try
            {
                using var service = new ServiceController(serviceName);
                if (service.Status == ServiceControllerStatus.Running) { service.Stop(); service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(timeout)); }
                service.Start();
                service.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(timeout));
                return $"Service {serviceName} restarted.";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string SetServiceStartType(string serviceName, string startType)
        {
            try
            {
                string scArgs = startType.ToLower() switch { "auto" => "auto", "manual" => "demand", "disabled" => "disabled", _ => "demand" };
                var psi = new System.Diagnostics.ProcessStartInfo { FileName = "sc.exe", Arguments = $"config \"{serviceName}\" start= {scArgs}", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using var proc = System.Diagnostics.Process.Start(psi);
                proc.WaitForExit();
                return proc.ExitCode == 0 ? $"Service {serviceName} start type set to {startType}." : $"Error: {proc.StandardError.ReadToEnd()}";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }
    }
}

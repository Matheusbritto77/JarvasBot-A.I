using System;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace JarvisWrapper.Modules
{
    public static class ShellControl
    {
        public static string ExecuteCmd(string command, bool hidden = true)
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "cmd.exe", Arguments = $"/c {command}", UseShellExecute = false, CreateNoWindow = hidden, RedirectStandardOutput = true, RedirectStandardError = true };
                using var proc = Process.Start(psi);
                string output = proc.StandardOutput.ReadToEnd();
                string error = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                return JsonSerializer.Serialize(new { output, error, exitCode = proc.ExitCode });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string ExecutePowerShell(string script, bool hidden = true)
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "powershell.exe", Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{script}\"", UseShellExecute = false, CreateNoWindow = hidden, RedirectStandardOutput = true, RedirectStandardError = true };
                using var proc = Process.Start(psi);
                string output = proc.StandardOutput.ReadToEnd();
                string error = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                return JsonSerializer.Serialize(new { output, error, exitCode = proc.ExitCode });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string ExecutePowerShellScript(string scriptPath)
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "powershell.exe", Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using var proc = Process.Start(psi);
                string output = proc.StandardOutput.ReadToEnd();
                string error = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                return JsonSerializer.Serialize(new { output, error, exitCode = proc.ExitCode });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string OpenCmd() { try { Process.Start(new ProcessStartInfo { FileName = "cmd.exe", UseShellExecute = true }); return "CMD opened."; } catch (Exception ex) { return $"Error: {ex.Message}"; } }
        public static string OpenPowerShell() { try { Process.Start(new ProcessStartInfo { FileName = "powershell.exe", UseShellExecute = true }); return "PowerShell opened."; } catch (Exception ex) { return $"Error: {ex.Message}"; } }
        public static string OpenPowerShellAdmin() { try { Process.Start(new ProcessStartInfo { FileName = "powershell.exe", UseShellExecute = true, Verb = "runas" }); return "PowerShell (Admin) opened."; } catch (Exception ex) { return $"Error: {ex.Message}"; } }

        public static string RunProgram(string path, string args = "", bool admin = false, bool hidden = false)
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = path, Arguments = args, UseShellExecute = true, Verb = admin ? "runas" : "", WindowStyle = hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal };
                var proc = Process.Start(psi);
                return JsonSerializer.Serialize(new { success = true, pid = proc?.Id });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetEnvironmentVariable(string name) => Environment.GetEnvironmentVariable(name) ?? "";
        public static string SetEnvironmentVariable(string name, string value, string target = "User")
        {
            try
            {
                var t = target.ToLower() == "machine" ? EnvironmentVariableTarget.Machine : EnvironmentVariableTarget.User;
                Environment.SetEnvironmentVariable(name, value, t);
                return $"Set {name} = {value}";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }

        public static string GetAllEnvironmentVariables()
        {
            try
            {
                var vars = Environment.GetEnvironmentVariables();
                var dict = new System.Collections.Generic.Dictionary<string, string>();
                foreach (System.Collections.DictionaryEntry entry in vars)
                    dict[entry.Key.ToString()] = entry.Value.ToString();
                return JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string Wmic(string query)
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "wmic", Arguments = query, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using var proc = Process.Start(psi);
                string output = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                return output;
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }
    }
}

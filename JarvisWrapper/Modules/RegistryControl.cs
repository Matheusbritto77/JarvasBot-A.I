using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using JarvisWrapper.Core;
using Microsoft.Win32;

namespace JarvisWrapper.Modules
{
    /// <summary>
    /// Windows Registry manipulation
    /// </summary>
    public static class RegistryControl
    {
        public static string ReadValue(string keyPath, string valueName)
        {
            try
            {
                ParsePath(keyPath, out RegistryKey root, out string subKey);
                using var key = root.OpenSubKey(subKey);
                if (key == null)
                    return JsonSerializer.Serialize(new { error = "Key not found" });

                var value = key.GetValue(valueName);
                var kind = key.GetValueKind(valueName);

                return JsonSerializer.Serialize(new
                {
                    path = keyPath,
                    name = valueName,
                    value = value?.ToString(),
                    type = kind.ToString()
                });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string WriteValue(string keyPath, string valueName, string value, string valueType = "String")
        {
            try
            {
                ParsePath(keyPath, out RegistryKey root, out string subKey);
                using var key = root.OpenSubKey(subKey, true) ?? root.CreateSubKey(subKey);
                if (key == null)
                    return JsonSerializer.Serialize(new { error = "Could not open/create key" });

                RegistryValueKind kind = valueType.ToLower() switch
                {
                    "dword" => RegistryValueKind.DWord,
                    "qword" => RegistryValueKind.QWord,
                    "binary" => RegistryValueKind.Binary,
                    "multistring" => RegistryValueKind.MultiString,
                    "expandstring" => RegistryValueKind.ExpandString,
                    _ => RegistryValueKind.String
                };

                object val = kind switch
                {
                    RegistryValueKind.DWord => int.Parse(value),
                    RegistryValueKind.QWord => long.Parse(value),
                    RegistryValueKind.Binary => Convert.FromBase64String(value),
                    RegistryValueKind.MultiString => value.Split('|'),
                    _ => value
                };

                key.SetValue(valueName, val, kind);
                return JsonSerializer.Serialize(new { success = true, path = keyPath, name = valueName });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string DeleteValue(string keyPath, string valueName)
        {
            try
            {
                ParsePath(keyPath, out RegistryKey root, out string subKey);
                using var key = root.OpenSubKey(subKey, true);
                if (key == null)
                    return JsonSerializer.Serialize(new { error = "Key not found" });

                key.DeleteValue(valueName);
                return JsonSerializer.Serialize(new { success = true, deleted = valueName });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string CreateKey(string keyPath)
        {
            try
            {
                ParsePath(keyPath, out RegistryKey root, out string subKey);
                using var key = root.CreateSubKey(subKey);
                return key != null
                    ? JsonSerializer.Serialize(new { success = true, created = keyPath })
                    : JsonSerializer.Serialize(new { error = "Failed to create key" });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string DeleteKey(string keyPath)
        {
            try
            {
                ParsePath(keyPath, out RegistryKey root, out string subKey);
                root.DeleteSubKeyTree(subKey);
                return JsonSerializer.Serialize(new { success = true, deleted = keyPath });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string ListValues(string keyPath)
        {
            try
            {
                ParsePath(keyPath, out RegistryKey root, out string subKey);
                using var key = root.OpenSubKey(subKey);
                if (key == null)
                    return JsonSerializer.Serialize(new { error = "Key not found" });

                var values = new System.Collections.Generic.List<object>();
                foreach (var name in key.GetValueNames())
                {
                    try
                    {
                        values.Add(new
                        {
                            name,
                            value = key.GetValue(name)?.ToString(),
                            type = key.GetValueKind(name).ToString()
                        });
                    }
                    catch { }
                }

                var subKeys = key.GetSubKeyNames();
                return JsonSerializer.Serialize(new { values, subKeys }, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string ExportKey(string keyPath, string filePath)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "reg.exe",
                    Arguments = $"export \"{keyPath}\" \"{filePath}\" /y",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using var proc = System.Diagnostics.Process.Start(psi);
                proc.WaitForExit();

                return proc.ExitCode == 0
                    ? JsonSerializer.Serialize(new { success = true, file = filePath })
                    : JsonSerializer.Serialize(new { error = proc.StandardError.ReadToEnd() });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        public static string ImportKey(string filePath)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "reg.exe",
                    Arguments = $"import \"{filePath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using var proc = System.Diagnostics.Process.Start(psi);
                proc.WaitForExit();

                return proc.ExitCode == 0
                    ? JsonSerializer.Serialize(new { success = true })
                    : JsonSerializer.Serialize(new { error = proc.StandardError.ReadToEnd() });
            }
            catch (Exception ex)
            {
                return JsonSerializer.Serialize(new { error = ex.Message });
            }
        }

        private static void ParsePath(string fullPath, out RegistryKey root, out string subKey)
        {
            var parts = fullPath.Split(new[] { '\\' }, 2);
            string rootName = parts[0].ToUpper();
            subKey = parts.Length > 1 ? parts[1] : "";

            root = rootName switch
            {
                "HKEY_LOCAL_MACHINE" or "HKLM" => Registry.LocalMachine,
                "HKEY_CURRENT_USER" or "HKCU" => Registry.CurrentUser,
                "HKEY_CLASSES_ROOT" or "HKCR" => Registry.ClassesRoot,
                "HKEY_USERS" or "HKU" => Registry.Users,
                "HKEY_CURRENT_CONFIG" or "HKCC" => Registry.CurrentConfig,
                _ => throw new ArgumentException("Invalid registry root: " + rootName)
            };
        }
    }
}

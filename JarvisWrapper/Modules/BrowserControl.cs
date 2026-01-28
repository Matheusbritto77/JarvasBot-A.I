using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace JarvisWrapper.Modules
{
    /// <summary>
    /// Módulo de controle de navegador e execução autônoma de scripts
    /// Usa comandos shell para máxima compatibilidade sem dependências externas
    /// </summary>
    public static class BrowserControl
    {
        /// <summary>
        /// Abre uma URL no navegador padrão do sistema
        /// </summary>
        public static string OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
                return $"Opened URL: {url}";
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Abre uma URL em um navegador específico
        /// </summary>
        public static string OpenInBrowser(string browser, string url)
        {
            try
            {
                string browserPath = browser.ToLower() switch
                {
                    "edge" or "msedge" => "msedge",
                    "chrome" => "chrome",
                    "firefox" => "firefox",
                    "brave" => "brave",
                    _ => browser
                };

                Process.Start(new ProcessStartInfo
                {
                    FileName = browserPath,
                    Arguments = url,
                    UseShellExecute = true
                });
                return $"Opened {url} in {browser}";
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Executa um script Python
        /// </summary>
        public static string RunPython(string script, string args = "")
        {
            try
            {
                // Salvar script em arquivo temporário se for código direto
                string scriptPath = script;
                bool tempFile = false;

                if (!File.Exists(script))
                {
                    scriptPath = Path.Combine(Path.GetTempPath(), $"jarvis_py_{Guid.NewGuid():N}.py");
                    File.WriteAllText(scriptPath, script);
                    tempFile = true;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = $"\"{scriptPath}\" {args}",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit(60000);

                if (tempFile) File.Delete(scriptPath);

                return JsonSerializer.Serialize(new
                {
                    exitCode = process.ExitCode,
                    output = output.Trim(),
                    error = error.Trim()
                });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Executa um script Node.js
        /// </summary>
        public static string RunNode(string script, string args = "")
        {
            try
            {
                string scriptPath = script;
                bool tempFile = false;

                if (!File.Exists(script))
                {
                    scriptPath = Path.Combine(Path.GetTempPath(), $"jarvis_js_{Guid.NewGuid():N}.js");
                    File.WriteAllText(scriptPath, script);
                    tempFile = true;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = "node",
                    Arguments = $"\"{scriptPath}\" {args}",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit(60000);

                if (tempFile) File.Delete(scriptPath);

                return JsonSerializer.Serialize(new
                {
                    exitCode = process.ExitCode,
                    output = output.Trim(),
                    error = error.Trim()
                });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Instala um pacote pip
        /// </summary>
        public static string PipInstall(string package)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "pip",
                    Arguments = $"install {package}",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit(120000);

                return JsonSerializer.Serialize(new
                {
                    success = process.ExitCode == 0,
                    output = output.Trim(),
                    error = error.Trim()
                });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Instala um pacote npm
        /// </summary>
        public static string NpmInstall(string package, string directory = "")
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "npm",
                    Arguments = $"install {package}",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                if (!string.IsNullOrEmpty(directory))
                    psi.WorkingDirectory = directory;

                using var process = Process.Start(psi);
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit(120000);

                return JsonSerializer.Serialize(new
                {
                    success = process.ExitCode == 0,
                    output = output.Trim(),
                    error = error.Trim()
                });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Executa qualquer comando de forma assíncrona (não blocante)
        /// </summary>
        public static string RunAsync(string command, string args = "")
        {
            try
            {
                var process = Process.Start(new ProcessStartInfo
                {
                    FileName = command,
                    Arguments = args,
                    UseShellExecute = true
                });

                return JsonSerializer.Serialize(new
                {
                    success = true,
                    pid = process?.Id ?? 0,
                    message = $"Started: {command} {args}"
                });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Executa um script PowerShell completo
        /// </summary>
        public static string RunPowerShell(string script)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell",
                    Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{script.Replace("\"", "`\"")}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit(60000);

                return JsonSerializer.Serialize(new
                {
                    exitCode = process.ExitCode,
                    output = output.Trim(),
                    error = error.Trim()
                });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        /// <summary>
        /// Cria e executa um script batch
        /// </summary>
        public static string RunBatch(string commands)
        {
            try
            {
                string batchPath = Path.Combine(Path.GetTempPath(), $"jarvis_bat_{Guid.NewGuid():N}.bat");
                File.WriteAllText(batchPath, commands);

                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{batchPath}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit(60000);

                File.Delete(batchPath);

                return JsonSerializer.Serialize(new
                {
                    exitCode = process.ExitCode,
                    output = output.Trim(),
                    error = error.Trim()
                });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }
    }
}

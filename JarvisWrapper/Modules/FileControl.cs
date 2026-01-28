using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Security.Cryptography;

namespace JarvisWrapper.Modules
{
    public static class FileControl
    {
        public static string ListDirectory(string path)
        {
            try
            {
                var fullPath = Path.GetFullPath(path);
                var items = Directory.GetFileSystemEntries(fullPath).Select(p => new { Name = Path.GetFileName(p), Type = Directory.Exists(p) ? "Directory" : "File", FullPath = p, Size = Directory.Exists(p) ? 0 : new FileInfo(p).Length });
                return JsonSerializer.Serialize(items, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetCurrentDirectory() => Directory.GetCurrentDirectory();
        public static string SetCurrentDirectory(string path) { try { Directory.SetCurrentDirectory(path); return $"Changed to {path}"; } catch (Exception ex) { return $"Error: {ex.Message}"; } }

        public static string CreateDirectory(string path) { try { Directory.CreateDirectory(path); return $"Created: {path}"; } catch (Exception ex) { return $"Error: {ex.Message}"; } }
        public static string DeleteDirectory(string path, bool recursive = true) { try { Directory.Delete(path, recursive); return $"Deleted: {path}"; } catch (Exception ex) { return $"Error: {ex.Message}"; } }
        public static string MoveDirectory(string source, string dest) { try { Directory.Move(source, dest); return $"Moved {source} to {dest}"; } catch (Exception ex) { return $"Error: {ex.Message}"; } }

        public static string CreateFile(string path, string content = "") { try { File.WriteAllText(path, content); return $"Created: {path}"; } catch (Exception ex) { return $"Error: {ex.Message}"; } }
        public static string ReadFile(string path) { try { return File.ReadAllText(path); } catch (Exception ex) { return $"Error: {ex.Message}"; } }
        public static string AppendFile(string path, string content) { try { File.AppendAllText(path, content); return $"Appended to: {path}"; } catch (Exception ex) { return $"Error: {ex.Message}"; } }
        public static string DeleteFile(string path) { try { File.Delete(path); return $"Deleted: {path}"; } catch (Exception ex) { return $"Error: {ex.Message}"; } }
        public static string CopyFile(string source, string dest, bool overwrite = true) { try { File.Copy(source, dest, overwrite); return $"Copied {source} to {dest}"; } catch (Exception ex) { return $"Error: {ex.Message}"; } }
        public static string MoveFile(string source, string dest) { try { File.Move(source, dest); return $"Moved {source} to {dest}"; } catch (Exception ex) { return $"Error: {ex.Message}"; } }

        public static string GetFileInfo(string path)
        {
            try
            {
                var fi = new FileInfo(path);
                return JsonSerializer.Serialize(new { Name = fi.Name, Directory = fi.DirectoryName, Size = fi.Length, Created = fi.CreationTime, Modified = fi.LastWriteTime, Accessed = fi.LastAccessTime, Attributes = fi.Attributes.ToString(), ReadOnly = fi.IsReadOnly }, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string SetFileAttributes(string path, string attributes)
        {
            try
            {
                FileAttributes attr = 0;
                foreach (var a in attributes.Split(','))
                {
                    if (Enum.TryParse<FileAttributes>(a.Trim(), true, out var fa)) attr |= fa;
                }
                File.SetAttributes(path, attr);
                return $"Attributes set on {path}";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }


        public static string SearchFiles(string directory, string pattern = "*", bool recursive = true)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(directory))
                    directory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                
                if (!Directory.Exists(directory))
                    return JsonSerializer.Serialize(new { error = $"Diretório não encontrado: {directory}" });

                var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                var found = new System.Collections.Generic.List<string>();
                
                try
                {
                    found.AddRange(Directory.GetFiles(directory, $"*{pattern}*", option).Take(500));
                }
                catch
                {
                    // Fallback para não falhar a busca inteira por um erro de acesso
                }
                
                return JsonSerializer.Serialize(new 
                { 
                    pattern, 
                    directory, 
                    filesFound = found.Count,
                    files = found 
                }, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }
        
        public static string FindFile(string fileName, string startPath = "")
        {
            try
            {
                if (string.IsNullOrWhiteSpace(startPath))
                    startPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                
                var found = new System.Collections.Generic.List<string>();
                
                void SearchRecursive(string path, int depth = 0)
                {
                    if (depth > 8 || found.Count >= 500) return; // Aumentado profundidade e limite
                    
                    try
                    {
                        var files = Directory.GetFiles(path, $"*{fileName}*");
                        found.AddRange(files.Take(500 - found.Count));
                        
                        if (found.Count >= 500) return;
                        
                        foreach (var dir in Directory.GetDirectories(path))
                        {
                            SearchRecursive(dir, depth + 1);
                        }
                    }
                    catch { }
                }
                
                SearchRecursive(startPath);
                
                return JsonSerializer.Serialize(new 
                { 
                    fileName, 
                    searchPath = startPath,
                    filesFound = found.Count, 
                    files = found 
                }, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }


        public static string GetFileHash(string path, string algorithm = "SHA256")
        {
            try
            {
                using var stream = File.OpenRead(path);
                using var hasher = algorithm.ToUpper() switch { "MD5" => (HashAlgorithm)MD5.Create(), "SHA1" => SHA1.Create(), "SHA512" => SHA512.Create(), _ => SHA256.Create() };
                var hash = hasher.ComputeHash(stream);
                return JsonSerializer.Serialize(new { path, algorithm, hash = BitConverter.ToString(hash).Replace("-", "") });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string GetDrives()
        {
            try
            {
                var drives = DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => new { Name = d.Name, Label = d.VolumeLabel, Type = d.DriveType.ToString(), Format = d.DriveFormat, TotalGB = d.TotalSize / 1073741824, FreeGB = d.TotalFreeSpace / 1073741824 });
                return JsonSerializer.Serialize(drives, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex) { return JsonSerializer.Serialize(new { error = ex.Message }); }
        }

        public static string TakeOwnership(string path)
        {
            try
            {
                Core.PrivilegeManager.EnableTakeOwnershipPrivilege();
                var psi = new System.Diagnostics.ProcessStartInfo { FileName = "takeown", Arguments = $"/F \"{path}\" /R /D Y", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using var proc = System.Diagnostics.Process.Start(psi);
                proc.WaitForExit();
                return proc.ExitCode == 0 ? $"Ownership taken: {path}" : "Failed";
            }
            catch (Exception ex) { return $"Error: {ex.Message}"; }
        }
    }
}

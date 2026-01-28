using System;
using System.Runtime.InteropServices;

namespace JarvisWrapper.Core
{
    /// <summary>
    /// Manages Windows privileges for elevated operations
    /// </summary>
    public static class PrivilegeManager
    {
        public static bool EnablePrivilege(string privilegeName)
        {
            try
            {
                IntPtr tokenHandle;
                if (!NativeAPI.OpenProcessToken(NativeAPI.GetCurrentProcess(), 
                    NativeAPI.TOKEN_ADJUST_PRIVILEGES | NativeAPI.TOKEN_QUERY, out tokenHandle))
                {
                    return false;
                }

                NativeAPI.LUID luid;
                if (!NativeAPI.LookupPrivilegeValue(null, privilegeName, out luid))
                {
                    NativeAPI.CloseHandle(tokenHandle);
                    return false;
                }

                var tp = new NativeAPI.TOKEN_PRIVILEGES
                {
                    PrivilegeCount = 1,
                    Privileges = new NativeAPI.LUID_AND_ATTRIBUTES[1]
                };
                tp.Privileges[0].Luid = luid;
                tp.Privileges[0].Attributes = NativeAPI.SE_PRIVILEGE_ENABLED;

                bool result = NativeAPI.AdjustTokenPrivileges(tokenHandle, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
                NativeAPI.CloseHandle(tokenHandle);
                return result;
            }
            catch
            {
                return false;
            }
        }

        public static bool EnableDebugPrivilege()
        {
            return EnablePrivilege(NativeAPI.SE_DEBUG_NAME);
        }

        public static bool EnableShutdownPrivilege()
        {
            return EnablePrivilege(NativeAPI.SE_SHUTDOWN_NAME);
        }

        public static bool EnableBackupPrivilege()
        {
            return EnablePrivilege(NativeAPI.SE_BACKUP_NAME);
        }

        public static bool EnableRestorePrivilege()
        {
            return EnablePrivilege(NativeAPI.SE_RESTORE_NAME);
        }

        public static bool EnableTakeOwnershipPrivilege()
        {
            return EnablePrivilege(NativeAPI.SE_TAKE_OWNERSHIP_NAME);
        }

        public static bool EnableAllPrivileges()
        {
            bool success = true;
            success &= EnableDebugPrivilege();
            success &= EnableShutdownPrivilege();
            success &= EnableBackupPrivilege();
            success &= EnableRestorePrivilege();
            success &= EnableTakeOwnershipPrivilege();
            return success;
        }
    }
}

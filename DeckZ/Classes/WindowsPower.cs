using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace DeckZ.Classes;

internal enum PowerAction { Lock, SignOut, Sleep, Hibernate, ShutDown, Restart }

internal static class WindowsPower
{
    // SYSTEM_POWER_CAPABILITIES is 76 bytes. Its capability fields are native BOOLEANs.
    [StructLayout(LayoutKind.Explicit, Size = 76)]
    private struct PowerCapabilities
    {
        [FieldOffset(3)] public byte S1;
        [FieldOffset(4)] public byte S2;
        [FieldOffset(5)] public byte S3;
        [FieldOffset(6)] public byte S4;
        [FieldOffset(8)] public byte HibernationFile;
        [FieldOffset(20)] public byte ModernStandby;
        [FieldOffset(22)] public byte HibernationFileType;
    }

    [DllImport("powrprof.dll")] private static extern byte GetPwrCapabilities(out PowerCapabilities capabilities);
    [DllImport("powrprof.dll", SetLastError = true)] private static extern byte SetSuspendState(byte hibernate, byte force, byte disableWake);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool LockWorkStation();
    [DllImport("user32.dll", SetLastError = true)] private static extern bool ExitWindowsEx(uint flags, uint reason);

    internal static (bool Sleep, bool Hibernate) Available()
    {
        if (GetPwrCapabilities(out var state) == 0) return (false, false);
        return (state.S1 != 0 || state.S2 != 0 || state.S3 != 0 || state.ModernStandby != 0,
            state.S4 != 0 && state.HibernationFile != 0 && state.HibernationFileType != 1);
    }

    internal static void Execute(PowerAction action)
    {
        var available = Available();
        if ((action == PowerAction.Sleep && !available.Sleep) ||
            (action == PowerAction.Hibernate && !available.Hibernate))
            throw new InvalidOperationException(LocalizationManager.GetString("EdgeUnavailable"));

        if (ProfileLocation.Current.IsTest) return;

        switch (action)
        {
            case PowerAction.Lock:
                if (!LockWorkStation()) throw new Win32Exception();
                break;
            case PowerAction.SignOut:
                if (!ExitWindowsEx(0, 0)) throw new Win32Exception();
                break;
            case PowerAction.Sleep:
            case PowerAction.Hibernate:
                using (var privilege = new ShutdownPrivilege())
                {
                    if (SetSuspendState(action == PowerAction.Hibernate ? (byte)1 : (byte)0, 0, 0) == 0)
                        throw new Win32Exception();
                }
                break;
            case PowerAction.ShutDown:
            case PowerAction.Restart:
                using (var privilege = new ShutdownPrivilege())
                {
                    uint operation = action == PowerAction.Restart ? 2u : 8u;
                    if (!ExitWindowsEx(operation, 0x80000000)) throw new Win32Exception();
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action));
        }
    }

    private sealed class ShutdownPrivilege : IDisposable
    {
        // TOKEN_PRIVILEGES uses 4-byte alignment, including the two DWORDs of the LUID.
        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct TokenPrivileges
        {
            public uint Count;
            public long Luid;
            public uint Attributes;
        }
        [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr process, uint access, out Microsoft.Win32.SafeHandles.SafeAccessTokenHandle token);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool LookupPrivilegeValue(string system, string name, out long luid);
        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool AdjustTokenPrivileges(Microsoft.Win32.SafeHandles.SafeAccessTokenHandle token,
            bool disableAll, ref TokenPrivileges requested, int length, out TokenPrivileges previous, out int returned);

        private readonly Microsoft.Win32.SafeHandles.SafeAccessTokenHandle token;
        private TokenPrivileges previous;

        internal ShutdownPrivilege()
        {
            if (!OpenProcessToken(GetCurrentProcess(), 0x28, out token)) throw new Win32Exception();
            try
            {
                if (!LookupPrivilegeValue(null, "SeShutdownPrivilege", out var luid)) throw new Win32Exception();
                var request = new TokenPrivileges { Count = 1, Luid = luid, Attributes = 2 };
                if (!AdjustTokenPrivileges(token, false, ref request, Marshal.SizeOf<TokenPrivileges>(), out previous, out _)
                    || Marshal.GetLastWin32Error() != 0)
                    throw new Win32Exception();
            }
            catch
            {
                token.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            using (token)
                if (previous.Count != 0)
                    AdjustTokenPrivileges(token, false, ref previous, Marshal.SizeOf<TokenPrivileges>(), out _, out _);
        }
    }
}

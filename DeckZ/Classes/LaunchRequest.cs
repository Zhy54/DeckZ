using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;

namespace DeckZ.Classes;

internal enum LaunchRequest : byte { Default, Show, WinX, Home, WinXIfEnabled, Open }

internal static class Activation
{
    internal static LaunchRequest Parse(string[] args) => args.Length == 2 ? args[1] switch
    {
        WinXAvailability.Home => LaunchRequest.Home,
        WinXAvailability.ConditionalShow => LaunchRequest.WinXIfEnabled,
        "--show-winx" => LaunchRequest.WinX,
        "--show" => LaunchRequest.Show,
        "--open" => LaunchRequest.Open,
        _ => LaunchRequest.Default
    } : LaunchRequest.Default;

    internal static bool OrdinaryUser()
    {
        try
        {
            using var user = WindowsIdentity.GetCurrent();
            return !new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }
}

// Keep the original instance boundary per profile and logon session. A pipe
// preserves the individual commands even while the first window is loading.
internal sealed class ActivationChannel : IDisposable
{
    internal string LastFailure { get; private set; }
    private bool Failed(string message) { LastFailure = message; Debug.WriteLine(message); return false; }
    private readonly Mutex instance;
    private readonly string name;
    private readonly CancellationTokenSource shutdown = new();
    internal bool Primary { get; }

    internal ActivationChannel(string signal)
    {
        name = signal.Replace('\\', '.') + "." + Process.GetCurrentProcess().SessionId;
        instance = new Mutex(true, signal + ".Instance", out bool first);
        Primary = first || TryTakeOver();
    }

    private bool TryTakeOver()
    {
        try { return instance.WaitOne(0); }
        catch (AbandonedMutexException) { return true; }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeServerProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, out uint pid);
    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(uint pid);

    internal async Task<bool> ForwardAsync(LaunchRequest request, bool grantForeground = true)
    {
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, TokenImpersonationLevel.Identification);
            await pipe.ConnectAsync(deadline.Token).ConfigureAwait(false);
            if (!GetNamedPipeServerProcessId(pipe.SafePipeHandle, out uint pid)) return Failed("pipe owner " + Marshal.GetLastWin32Error());
            using var target = Process.GetProcessById((int)pid);
            if (!string.Equals(target.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                return Failed("unexpected server executable");
            if (grantForeground) AllowSetForegroundWindow(pid);
            await pipe.WriteAsync(new byte[] { (byte)request }, deadline.Token).ConfigureAwait(false);
            var ack = new byte[1];
            return await pipe.ReadAsync(ack, deadline.Token).ConfigureAwait(false) == 1 && ack[0] == 1 || Failed("missing acknowledgement");
        }
        catch (Exception ex) { return Failed(ex.ToString()); }
    }

    internal async Task ListenAsync(Func<LaunchRequest, bool> enqueue, Func<LaunchRequest, Task<byte>> shelf = null)
    {
        var cancel = shutdown.Token;
        while (!cancel.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(cancel).ConfigureAwait(false);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
                timeout.CancelAfter(1500);
                var data = new byte[1];
                if (await pipe.ReadAsync(data, timeout.Token).ConfigureAwait(false) != 1) continue;
                byte status;
                if (shelf != null && data[0] is 0x41 or 0x42)
                {
                    var command = data[0] == 0x41 ? LaunchRequest.Home : LaunchRequest.WinXIfEnabled;
                    status = await shelf(command).WaitAsync(timeout.Token).ConfigureAwait(false);
                }
                else if (data[0] <= (byte)LaunchRequest.Open && enqueue((LaunchRequest)data[0])) status = 1;
                else continue;
                await pipe.WriteAsync(new byte[] { status }, timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Failed(ex.ToString());
                if (!cancel.IsCancellationRequested) await Task.Delay(100).ConfigureAwait(false);
            }
        }
    }

    public void Dispose()
    {
        shutdown.Cancel();
        if (Primary) instance.ReleaseMutex();
        instance.Dispose();
    }
}

// Last explicit page wins while loading. A plain show never cancels it.
internal sealed class LaunchQueue
{
    private bool ready;
    private LaunchRequest? pending;
    internal bool Ready => ready;
    internal LaunchRequest? Receive(LaunchRequest request)
    {
        if (ready) return request;
        if (pending == null || request is LaunchRequest.Open or LaunchRequest.Home or LaunchRequest.WinX or LaunchRequest.WinXIfEnabled)
            pending = request;
        return null;
    }

    internal LaunchRequest? Loaded()
    {
        ready = true;
        var request = pending;
        pending = null;
        return request;
    }
}

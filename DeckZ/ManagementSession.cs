using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;

namespace DeckZ;

// Per-use session, never constructed at login. Neither pipe I/O nor waiting for the
// child blocks the launcher's dispatcher. One reader, one ordered writer.
internal sealed class ManagementSession
{
    readonly MainWindow owner;
    readonly DispatcherQueue ui;
    readonly CancellationTokenSource stop = new();
    readonly Channel<ManageMessage> outgoing = Channel.CreateUnbounded<ManageMessage>(
        new UnboundedChannelOptions { SingleReader = true });
    readonly NamedPipeServerStream pipe;
    readonly Process process;
    bool refreshPending;
    internal bool SettingsOpen;
    internal bool PreserveTabsOnExit;
    internal bool BatchOpen;
    internal int PendingSettings, PendingBatch;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(uint processId);
    readonly int processId;
    internal void GrantForeground() => AllowSetForegroundWindow((uint)processId);

    internal ManagementSession(MainWindow owner)
    {
        this.owner = owner;
        ui = owner.DispatcherQueue;
        var token = Guid.NewGuid();
        pipe = new NamedPipeServerStream(ManagementProtocol.PipeName(token), PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        try
        {
            var info = new ProcessStartInfo(Environment.ProcessPath) {
                WorkingDirectory = AppContext.BaseDirectory, UseShellExecute = false, CreateNoWindow = true
            };
            info.ArgumentList.Add(ManagementProtocol.Switch);
            info.ArgumentList.Add(token.ToString("N"));
            info.ArgumentList.Add(Environment.ProcessId.ToString());
            process = Process.Start(info) ?? throw new IOException();
            processId = process.Id;
            _ = Task.Run(RunAsync);
        }
        catch { pipe.Dispose(); stop.Dispose(); throw; }
    }

    internal void Post(ManageMessage message)
    {
        outgoing.Writer.TryWrite(message); // Disconnect is handled once on the launcher dispatcher.
    }

    internal void QueuePageRefresh()
    {
        if (!SettingsOpen || refreshPending) return;
        refreshPending = true;
        ui.TryEnqueue(() => {
            refreshPending = false;
            if (SettingsOpen && !stop.IsCancellationRequested) owner.RefreshManager(this);
        });
    }
    internal void SyncLayout() => QueuePageRefresh();

    internal void Stop()
    {
        outgoing.Writer.TryComplete();
        stop.Cancel();
    }

    async Task WriteLoop()
    {
        try
        {
            await foreach (var message in outgoing.Reader.ReadAllAsync(stop.Token))
                await ManagementProtocol.Write(pipe, message, stop.Token);
        }
        finally { stop.Cancel(); }
    }

    async Task RunAsync()
    {
        Task writer = null;
        try
        {
            using (var startup = CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
            {
                startup.CancelAfter(TimeSpan.FromSeconds(30));
                var wait = pipe.WaitForConnectionAsync(startup.Token);
                var exited = process.WaitForExitAsync(startup.Token);
                if (await Task.WhenAny(wait, exited) != wait) throw new IOException("DeckZ");
                await wait;
                startup.Cancel();
            }
            if (!ManagementProtocol.GetNamedPipeClientProcessId(pipe.SafePipeHandle, out var remote) ||
                remote != process.Id) throw new IOException("DeckZ");
            writer = WriteLoop();
            while (!stop.IsCancellationRequested)
            {
                var command = await ManagementProtocol.Read<ManageCommand>(pipe, stop.Token);
                if (!ui.TryEnqueue(() => owner.HandleManagement(this, command))) break;
            }
        }
        catch (Exception error) { Debug.WriteLine(error); }
        finally
        {
            Stop();
            pipe.Dispose();
            if (writer != null)
                try { await writer; } catch (Exception error) { Debug.WriteLine(error); }
            process.Dispose();
            ui.TryEnqueue(() => { owner.OnManagerDisconnected(this); stop.Dispose(); });
        }
    }
}

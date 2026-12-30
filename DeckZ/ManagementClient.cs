using DeckZ.Classes;
using DeckZ.Hotkeys;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using U = DeckZ.Classes.UserSettingsClass;

namespace DeckZ;

// Keep selection and draft identity stable when a newer snapshot arrives.
internal sealed class ManagedPage
{
    internal PageInfo Info;
    internal string Header => Info.Header;
    internal string Id => Info.Id;
}

internal sealed class ManagementClient
{
    internal static ManagementClient Current { get; private set; }
    readonly NamedPipeClientStream pipe;
    readonly DispatcherQueue ui;
    readonly Dictionary<string, ManagedPage> pages = new();
    readonly CancellationTokenSource stop = new();
    TaskCompletionSource<ManageMessage> waiting;
    int serial;
    SettingsWindow settings;
    BatchWindow batch;
    LauncherState state;
    bool exiting, disconnected, approvedExit;

    internal static void Start(string[] args)
    {
        if (args.Length != 4 || !Guid.TryParseExact(args[2], "N", out var token) ||
            !int.TryParse(args[3], out int parent)) throw new InvalidDataException();
        using var process = Process.GetProcessById(parent);
        if (!string.Equals(process.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
            throw new IOException();
        Current = new ManagementClient(token, parent);
        Current.Launch();
    }

    ManagementClient(Guid token, int parent)
    {
        ui = DispatcherQueue.GetForCurrentThread();
        pipe = new NamedPipeClientStream(".", ManagementProtocol.PipeName(token), PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        pipe.Connect(15000);
        if (!ManagementProtocol.GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var pid) || pid != parent)
            throw new IOException();
    }

    void Launch()
    {
        using var startup = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var first = ManagementProtocol.Read<ManageMessage>(pipe, startup.Token).GetAwaiter().GetResult();
        _ = Task.Run(Listen);
        Receive(first);
    }

    async Task Listen()
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                var message = await ManagementProtocol.Read<ManageMessage>(pipe, stop.Token);
                if (message.Serial != 0)
                {
                    var pending = Volatile.Read(ref waiting);
                    if (message.Serial != Volatile.Read(ref serial) || pending == null) throw new InvalidDataException();
                    pending.TrySetResult(message);
                }
                else if (!ui.TryEnqueue(() => Receive(message))) break;
            }
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
        finally
        {
            Volatile.Read(ref waiting)?.TrySetException(new EndOfStreamException());
            ui.TryEnqueue(Disconnected);
        }
    }

    void Disconnected()
    {
        if (exiting || disconnected) return;
        disconnected = true;
        if (!approvedExit && settings?.ProtectDraftOnDisconnect() == true)
        {
            stop.Cancel();
            pipe.Dispose();
            return;
        }
        Exit();
    }

    void Exit()
    {
        if (exiting) return;
        exiting = true;
        stop.Cancel();
        pipe.Dispose();
        Application.Current.Exit();
    }

    // The editor sends one request at a time. The read loop never dispatches
    // replies through the blocked editor queue. A lost reply is never replayed.
    internal ManageMessage Call(ManageCommand command)
    {
        if (exiting || disconnected || waiting != null) throw new IOException(LocalizationManager.GetString("ManagerLost"));
        var pending = new TaskCompletionSource<ManageMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        Volatile.Write(ref waiting, pending);
        ManageMessage answer;
        try
        {
            var request = command with { Serial = Interlocked.Increment(ref serial) };
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            ManagementProtocol.Write(pipe, request, deadline.Token).GetAwaiter().GetResult();
            answer = pending.Task.WaitAsync(deadline.Token).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            ui.TryEnqueue(Disconnected);
            throw new IOException(LocalizationManager.GetString("ManagerLost"), ex);
        }
        finally { Volatile.Write(ref waiting, null); }
        Accept(answer.State);
        if (answer.Error != null) throw new IOException(answer.Error);
        return answer;
    }

    void Accept(LauncherState next)
    {
        if (next == null || state != null && next.Revision <= state.Revision) return;
        state = next;
        foreach (var page in next.All)
        {
            if (!pages.TryGetValue(page.Id, out var existing)) pages.Add(page.Id, existing = new());
            existing.Info = page;
        }
        ProfileStore.Receive(next.Options);
        LocalOptions.Receive(next.Local);
        U.ReceiveRestart(next.Restart);
    }

    void Receive(ManageMessage message)
    {
        if (exiting || disconnected) return;
        Accept(message.State);
        switch (message.Kind)
        {
            case "refresh":
                settings?.QueuePageRefresh();
                return;
            case "quit":
                RequestQuit();
                return;
            case "batch":
                if (batch == null)
                {
                    batch = new BatchWindow(this, message.Batch ?? throw new InvalidDataException());
                    batch.Closed += BatchClosed;
                }
                batch.Activate();
                if (message.Locate is int key) batch.LocateKey(key, message.Seed);
                Call(new("shown", Value:true));
                settings?.QueuePageRefresh();
                return;
            case "settings":
            case "views":
            case "recovery":
                if (settings == null)
                {
                    settings = new SettingsWindow(message.Kind);
                    settings.Closed += SettingsClosed;
                }
                else settings.QueuePageRefresh();
                settings.Activate();
                if (message.Kind == "views")
                    settings.ShowPageViewSettings(message.Id == null ? null : pages.GetValueOrDefault(message.Id));
                if (message.Kind == "recovery") settings.ShowRecovery();
                Call(new("shown", Value:false));
                return;
            default: throw new InvalidDataException();
        }
    }

    bool quitting;
    async void RequestQuit()
    {
        if (quitting || disconnected) return;
        quitting = true;
        try
        {
            if (batch?.Dirty == true) batch.RequestExit();
            else if (settings == null || await settings.CanQuit()) SubmitExit();
        }
        finally { quitting = false; }
    }

    void BatchClosed(object sender, WindowEventArgs args)
    {
        batch.Closed -= BatchClosed;
        batch = null;
        Closed(true);
        settings?.QueuePageRefresh();
    }
    void SettingsClosed(object sender, WindowEventArgs args)
    {
        settings.Closed -= SettingsClosed;
        settings = null;
        Closed(false);
    }
    void Closed(bool bulk)
    {
        if (exiting) return;
        if (disconnected) { if (settings == null) Exit(); return; }
        try { if (Call(new("closed", Value:bulk)).Kind == "finished") Exit(); }
        catch (IOException) { Exit(); }
    }

    internal LauncherState State => state;
    internal ManagedPage[] Pages => state.Visible.Select(id => pages[id]).ToArray();
    internal ManagedPage CurrentPage => state.Current == null ? null : pages[state.Current];
    internal ManagedPage[] HomeChoices => state.All.Where(p => !p.IsWinX).Select(p => pages[p.Id]).ToArray();
    internal bool IsPageHidden(ManagedPage page) => page.Info.Hidden;
    internal string HomeId => state.Home;
    internal bool ResumeLastPage => state.Resume;
    internal bool DirectoryVisible => state.Directory;
    internal bool CanManagePages => state.Manage;
    internal bool CanChangeWinX => state.ChangeWinX;
    internal bool CanSetTabView => state.ChangeView;
    internal bool WinXVisible => state.WinX;
    internal IReadOnlyList<RemovedInfo> WinXRemoved => state.Removed;
    internal Palette ThemeColors => state.Palette;
    internal ShortcutPlan CurrentShortcuts => state.Keys;
    internal bool Registered(Destination target) => state.Registered.Contains(target);
    internal ShortcutFailure? SaveShortcuts(ShortcutPlan keys) => Call(new("keys", Keys:keys)).Failure;
    internal void SetWinXVisible(bool show) => Send(new("winx", Value:show));
    internal void SetWinXCommand(WinXCommand command, bool on) => Send(new("preset", command.Id, on));
    internal void RestoreWinXItem(RemovedInfo item) => Send(new("restoreItem", item.Id));
    internal void ResetWinXItems() => Send(new("reset"));
    internal void ChooseHome(ManagedPage tab, bool resume) => Send(new("home", tab?.Id, resume));
    internal void ToggleDirectory(bool show) => Send(new("directory", Value:show));
    internal void SetGlobalView(TabViewOptions view) => Call(new("view", View:view));
    internal void SetTabView(ManagedPage page, TabViewOptions view) => Call(new("view", page.Id, View:view));
    internal void SetPageBehavior(ManagedPage page, bool? value) => Call(new("behavior", page.Id, value));
    internal void SetTabLayout(bool wrap) { if (state.Options.MultiRow != wrap) Send(new("layout", Value:wrap)); }
    internal void RefreshTabView() => Call(new("refreshView"));
    internal void UpdateWindowTitle() => Call(new("suffix"));
    internal void RefreshEdgeVisibility() => Call(new("edge"));
    internal Task RefreshEdgeAccountAsync() { Call(new("account")); return Task.CompletedTask; }
    internal void RestoreProfile(string path) => Call(new("restore", Text:path));
    internal void OpenBatch() => Send(new("batch"));
    internal void OpenSettings(bool pageView) => Send(new("views"));
    internal async void ExitAfterBatch()
    {
        // A user can keep working in Settings while a batch prompt is open.
        if (settings == null || await settings.CanQuit()) SubmitExit();
    }

    void SubmitExit()
    {
        approvedExit = true;
        if (!Send(new("exit"))) approvedExit = false;
    }
    internal void ChangeOptions(EditorOptions options) => Call(new("options", Options:options, Expected:state.Options));
    internal bool Store(LocalOptions local)
    {
        try { Call(new("local", Local:local, ExpectedLocal:state.Local)); return true; }
        catch (IOException) { return false; }
    }
    internal void ApplyPalette(Palette palette) => Call(new("palette", Palette:palette));

    internal bool Send(ManageCommand command)
    {
        try { Call(command); return true; }
        catch (IOException e) { ShowError(e.Message); return false; }
    }
    async void ShowError(string text)
    {
        var root = settings?.Content?.XamlRoot ?? batch?.Content?.XamlRoot;
        if (root == null) return;
        try { await new ContentDialog { Content = text, XamlRoot = root,
            CloseButtonText = LocalizationManager.GetString("ButtonOK") }.ShowAsync(); }
        catch (Exception ex) { Debug.WriteLine(ex); }
    }

    internal void FillPageRows(StackPanel list, bool hiddenOnly)
    {
        foreach (var page in state.All.Where(p => p.Hidden))
        {
            var button = new Button { Content = LocalizationManager.GetString("PagesRestore"), IsEnabled = CanManagePages };
            AutomationProperties.SetName(button, button.Content + " · " + page.Header);
            button.Click += (_, _) => Send(new("recover", page.Id));
            var row = new Grid { ColumnSpacing=12, Padding=new Thickness(10,6,10,6) };
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition{ Width = GridLength.Auto });
            row.Children.Add(new TextBlock { Text=page.Header, VerticalAlignment=VerticalAlignment.Center,
                TextTrimming=TextTrimming.CharacterEllipsis });
            Grid.SetColumn(button,1);
            row.Children.Add(button);
            list.Children.Add(row);
        }
    }
}

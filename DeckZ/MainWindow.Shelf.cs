using DeckZ.Classes;
using System.Threading.Tasks;

namespace DeckZ;

public sealed partial class MainWindow
{
    // 1 handled or queued, 2 quitting (normal entry may retry), 3 use the Windows menu.
    internal async Task<byte> ReceiveShelfAsync(LaunchRequest request, Microsoft.UI.Dispatching.DispatcherQueue dispatcher)
    {
        if (request == LaunchRequest.WinXIfEnabled)
        {
            int status = await Task.Run(() => WinXAvailability.Check(ProfileLocation.Current.Root)).ConfigureAwait(false);
            if (status != 0) return 3;
        }
        var reply = new TaskCompletionSource<byte>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!dispatcher.TryEnqueue(() =>
        {
            if (quitting) { reply.TrySetResult(2); return; }
            // During loading use the normal single-instance queue. It rechecks the
            // conditional command against the final in-memory page when dequeued.
            if (UserSettingsClass.RestartPending || (launchQueue.Ready && request == LaunchRequest.WinXIfEnabled && !WinXVisible))
            { reply.TrySetResult(3); return; }
            try { RequestShow(request); reply.TrySetResult(1); }
            catch (System.Exception ex) { reply.TrySetException(ex); }
        })) return 2;
        return await reply.Task.ConfigureAwait(false);
    }
}

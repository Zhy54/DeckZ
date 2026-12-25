namespace DeckZ.Classes;

// A single check after the Explorer flyout settles. A new click, keystroke,
// show/hide command or explicit minimise always takes precedence.
internal enum TrayFollowup { None, ReorderOnly, Reactivate }

internal sealed class TrayActivation
{
    private int sequence;
    internal void Cancel() => ++sequence;
    internal int Begin() => ++sequence;
    internal TrayFollowup Finish(int ticket, uint before, uint after, bool visible, bool minimized, bool foreground)
    {
        if (ticket != sequence) return TrayFollowup.None;
        Cancel();
        if (!visible || minimized || before == 0 || before != after) return TrayFollowup.None;
        return foreground ? TrayFollowup.ReorderOnly : TrayFollowup.Reactivate;
    }
}

using DeckZ.Classes;

namespace DeckZ;
public sealed partial class MainWindow
{
    static void PowerChecks()
    {
        var before = LocalOptions.Current;
        var marker = Path.Combine(ProfileLocation.Current.Root, "power-mode.txt");
        var calls = new List<PowerAction>();
        LocalOptions.Receive(before with { Developer = false });
        Check(!TrialPower.Live, "no developer mode");
        try { TrialPower.Set(true); throw new Exception("enabled without developer mode"); }
        catch (InvalidOperationException) { Check(!File.Exists(marker), "developer gate"); }
        LocalOptions.Receive(before with { Developer = true });
        Check(!TrialPower.Live, "new profile simulates");
        File.WriteAllText(marker, "another build or directory");
        Check(!TrialPower.Live, "reject foreign opt-in");
        TrialPower.Set(true);
        Check(TrialPower.Live && !marker.StartsWith(ProfileLocation.Current.Settings), "local opt-in outside exported settings");
        LocalOptions.Receive(before with { Developer = false });
        Check(!TrialPower.Live, "hidden switch is inactive");
        LocalOptions.Receive(before with { Developer = true });
        foreach (var action in Enum.GetValues<PowerAction>())
        {
            var live = new PowerRequest(action, true);
            bool needs = action is PowerAction.SignOut or PowerAction.ShutDown or PowerAction.Restart;
            Check(live.NeedsConfirmation == needs, "confirmation for " + action);
            Check(!new PowerRequest(action, false).Dispatch(true, calls.Add), "stale simulation " + action);
            if (needs) Check(!live.Dispatch(false, calls.Add), "cancel " + action);
            Check(calls.Count == 0, "nothing dispatched " + action);
            Check(live.Dispatch(needs, calls.Add) && calls.SequenceEqual(new[]{action}), "exactly once " + action);
            calls.Clear();
            TrialPower.Set(false);
            Check(!live.Dispatch(true, calls.Add) && calls.Count == 0, "revoked before dispatch " + action);
            TrialPower.Set(true);
        }
        TrialPower.Set(false);
        LocalOptions.Receive(before);
        Check(!TrialPower.Live && !File.Exists(marker), "power test cleanup");
        Console.WriteLine("PASS six power actions, cancel, stale menu, opt-in scope, mock receiver only");
    }
}

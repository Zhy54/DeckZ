using System;
using System.IO;

namespace DeckZ.Classes;

internal enum PowerAction { Lock, SignOut, Sleep, Hibernate, ShutDown, Restart }

// This opt-in belongs to one installed build, outside imported/exported UserCache.
internal static class TrialPower
{
    static string FileName => Path.Combine(ProfileLocation.Current.Root, "power-mode.txt");
    static string Scope => ProfileLocation.TrialVersion + "|" + ProfileLocation.Current.Signal;

    internal static bool Live
    {
        get
        {
            if (!ProfileLocation.Current.IsTest) return true;
            if (!LocalOptions.Current.Developer || !File.Exists(FileName)) return false;
            try { return File.ReadAllText(FileName) == Scope; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
        }
    }

    internal static void Set(bool live)
    {
        if (!ProfileLocation.Current.IsTest || (live && !LocalOptions.Current.Developer))
            throw new InvalidOperationException(LocalizationManager.GetString("LocalError"));
        if (!live) { File.Delete(FileName); return; }
        File.WriteAllText(FileName + ".tmp", Scope);
        File.Move(FileName + ".tmp", FileName, true);
    }
}

// A menu opened in simulation must stay simulated even if the setting changes.
internal readonly record struct PowerRequest(PowerAction Action, bool LiveAtOpen)
{
    internal bool NeedsConfirmation =>
        Action is PowerAction.SignOut or PowerAction.ShutDown or PowerAction.Restart;

    internal bool Dispatch(bool confirmed, Action<PowerAction> send)
    {
        if (!LiveAtOpen || (NeedsConfirmation && !confirmed) || !TrialPower.Live) return false;
        send(Action);
        return true;
    }
}

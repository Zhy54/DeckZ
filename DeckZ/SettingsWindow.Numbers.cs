using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    readonly Dictionary<NumberBox, int> invalid = new();
    readonly Dictionary<NumberBox, TextBox> inputs = new();
    bool readingSnap, collecting;
    bool HasInvalidView => invalid.ContainsValue(1);

    void WatchNumbers(int page)
    {
        var boxes = page == 1
            ? new[] { TabViewWidth, TabViewFontSize, TabViewIconSize, TileWidthBox, GapXBox, GapYBox }
            : new[] { CaptureBox, ReleaseBox };
        foreach (var box in boxes)
        {
            box.ValidationMode = NumberBoxValidationMode.Disabled;
            void Attach()
            {
                if (inputs.ContainsKey(box)) return;
                box.ApplyTemplate();
                if (FindInput(box) is not TextBox text) return;
                inputs.Add(box,text);
                text.TextChanging += (_, _) =>
                {
                    if (loading || readingTabView || readingSnap || collecting || text.FocusState == FocusState.Unfocused) return;
                    // Activate Apply even before a NumberBox commits its edit on focus loss.
                    if (TryNumber(box,text.Text,out double value) && value == box.Value) invalid.Remove(box);
                    else invalid[box] = page;
                    UpdateStatus();
                };
            }
            box.Loaded += (_, _) => Attach();
            // Fields hidden in the initial view can receive their input template later.
            box.GotFocus += (_, _) => Attach();
            box.ValueChanged += (_, _) =>
            {
                if (loading || readingTabView || readingSnap || collecting) return;
                if (Valid(box,box.Value)) invalid.Remove(box);
                else invalid[box] = page;
                UpdateStatus();
            };
        }
    }

    static TextBox FindInput(DependencyObject root)
    {
        for (int i=0; i<VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root,i);
            if (child is TextBox input) return input;
            if (FindInput(child) is { } inner) return inner;
        }
        return null;
    }

    static bool Valid(NumberBox box, double value) => double.IsFinite(value) && value >= box.Minimum && value <= box.Maximum;
    static bool TryNumber(NumberBox box, string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) && Valid(box,value);

    bool IsSnap(NumberBox box) => pages[3] != null && (box == CaptureBox || box == ReleaseBox);

    void CollectNumbers()
    {
        if (loading || collecting || active is not (1 or 3)) return;
        collecting = true;
        try
        {
            foreach (var (box, input) in inputs)
            {
                if (box.Visibility != Visibility.Visible || (IsSnap(box) ? 3 : 1) != active) continue;
                if (!invalid.ContainsKey(box) && input.FocusState == FocusState.Unfocused) continue;
                if (!TryNumber(box,input.Text,out double value))
                {
                    invalid[box] = active;
                    continue;
                }
                invalid.Remove(box);
                if (box.Value != value) box.Value = value;
            }
        }
        finally { collecting = false; }
        UpdateStatus();
    }

    void LoadRanges()
    {
        readingSnap = true;
        try
        {
            invalid.Remove(CaptureBox);
            invalid.Remove(ReleaseBox);
            CaptureBox.Value = draft.Snap.Capture;
            ReleaseBox.Minimum = draft.Snap.Capture + 5;
            ReleaseBox.Value = draft.Snap.Release;
        }
        finally { readingSnap = false; }
        UpdateStatus();
    }

    void ChangeRanges()
    {
        if (loading || readingSnap || !Valid(CaptureBox,CaptureBox.Value) || !Valid(ReleaseBox,ReleaseBox.Value)) return;
        int capture = (int)Math.Round(CaptureBox.Value);
        int release = Math.Max(capture+5, (int)Math.Round(ReleaseBox.Value));
        ChangeSnap(draft.Snap with { Capture = capture, Release = release });
        LoadRanges();
    }
}

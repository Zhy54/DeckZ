using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Threading.Tasks;
using Windows.System;

namespace DeckZ.Controls;

internal sealed class WindowEdgeActions : StackPanel
{
    private static string T(string key) => LocalizationManager.GetString("Edge" + key);
    private readonly Button account = new();
    private readonly Button settings = new();
    private readonly Button search = new();
    private readonly Button power = new();
    internal const double ButtonSize = 32;
    internal const double ButtonGap = 5;
    private bool opening;
    private readonly PersonPicture portrait = new() { Width = 23, Height = 23 };
    private readonly StackPanel identity = new() { Orientation = Orientation.Horizontal, Spacing = 6 };
    private readonly TextBlock name = new()
    {
        MaxWidth = 134, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center
    };
    private int profileRequest;
    private bool dispatching;
    private bool compact;

    internal WindowEdgeActions()
    {
        Orientation = Orientation.Horizontal;
        Spacing = ButtonGap;
        Margin = new Thickness(ButtonGap, 0, 0, 0);
        VerticalAlignment = VerticalAlignment.Top;
        account.Height = settings.Height = search.Height = power.Height = ButtonSize;
        account.MinWidth = settings.MinWidth = search.MinWidth = power.MinWidth = 0;
        account.Padding = new Thickness(8, 0, 8, 0);
        settings.Width = search.Width = power.Width = ButtonSize;
        settings.Padding = search.Padding = power.Padding = new Thickness(0);
        search.Content = new FontIcon { Glyph = "\uE721", FontSize = 16 };
        settings.Content = new FontIcon { Glyph = "\uE770", FontSize = 16 };
        power.Content = new FontIcon { Glyph = "\uE7E8", FontSize = 16 };
        identity.Children.Add(portrait);
        identity.Children.Add(name);
        account.Content = identity;
        Children.Add(account);
        Children.Add(settings);
        Children.Add(search);
        Children.Add(power);
        account.Click += (_, _) => OpenAccount();
        settings.Click += async (_, _) => await OpenSettingsAsync();
        search.Click += async (_, _) => await OpenSystemSearchAsync();
        power.Click += (_, _) =>
        {
            var menu = new MenuFlyout();
            AddPowerItems(menu.Items);
            menu.ShowAt(power);
        };
        Localize();
    }

    internal double Resize(double width, bool full)
    {
        var options = ProfileStore.Options;
        bool showAccount = options.ShowAccount != false;
        bool showSettings = options.ShowWindowsSettings != false;
        bool showSearch = options.ShowSystemSearch != false;
        bool showPower = options.ShowPower != false;
        int count = (showAccount ? 1 : 0) + (showSettings ? 1 : 0)
            + (showSearch ? 1 : 0) + (showPower ? 1 : 0);
        var layout = HeaderLayout.Measure(width, count, showAccount, full, ButtonSize + ButtonGap);
        bool showName = layout.AccountName;
        compact = layout.Compact;
        name.Visibility = showName ? Visibility.Visible : Visibility.Collapsed;
        account.Width = showName ? double.NaN : ButtonSize;
        account.Padding = new Thickness(showName ? 8 : 0, 0, showName ? 8 : 0, 0);
        portrait.Visibility = showAccount ? Visibility.Visible : Visibility.Collapsed;
        if (!showAccount && compact)
        {
            if (account.Content is not FontIcon) account.Content = new FontIcon { Glyph = "\uE712", FontSize = 16 };
        }
        else if (!ReferenceEquals(account.Content, identity)) account.Content = identity;
        Visibility = showAccount || showSettings || showSearch || showPower ? Visibility.Visible : Visibility.Collapsed;
        account.Visibility = showAccount || (compact && (showSettings || showSearch || showPower))
            ? Visibility.Visible : Visibility.Collapsed;
        if (compact && (settings.FocusState != FocusState.Unfocused || power.FocusState != FocusState.Unfocused
            || search.FocusState != FocusState.Unfocused))
            account.Focus(FocusState.Programmatic);
        settings.Visibility = !compact && showSettings ? Visibility.Visible : Visibility.Collapsed;
        search.Visibility = !compact && showSearch ? Visibility.Visible : Visibility.Collapsed;
        power.Visibility = !compact && showPower ? Visibility.Visible : Visibility.Collapsed;
        SetLabel(account, T(compact ? "Actions" : "Account"), showAccount ? name.Text : null);
        return layout.TitleLimit;
    }

    internal void Localize()
    {
        SetLabel(settings, T("Settings"));
        SetLabel(search, T("Search"));
        SetLabel(power, T("Power"));
        SetLabel(account, T(compact ? "Actions" : "Account"), ProfileStore.Options.ShowAccount != false ? name.Text : null);
    }

    internal async Task RefreshAsync()
    {
        int request = ++profileRequest;
        var identity = await WindowsAccount.ReadAsync(ProfileStore.Options);
        if (request != profileRequest) return;
        name.Text = identity.Name;
        portrait.DisplayName = identity.Name;
        portrait.ProfilePicture = identity.Picture;
        Localize();
    }

    private static void SetLabel(FrameworkElement element, string label, string detail = null)
    {
        var description = string.IsNullOrWhiteSpace(detail) ? label : label + " · " + detail;
        AutomationProperties.SetName(element, description);
        ToolTipService.SetToolTip(element, description);
    }

    private void OpenAccount()
    {
        var menu = new MenuFlyout();
        var options = ProfileStore.Options;
        if (options.ShowAccount != false)
        {
            menu.Items.Add(new MenuFlyoutItem { Text = name.Text, IsEnabled = false });
            AddLink("YourInfo", "ms-settings:yourinfo");
            AddLink("SignIn", "ms-settings:signinoptions");
            AddLink("Website", "https://account.microsoft.com/");
            if (compact && (options.ShowWindowsSettings != false || options.ShowSystemSearch != false || options.ShowPower != false))
                menu.Items.Add(new MenuFlyoutSeparator());
        }
        if (compact)
        {
            if (options.ShowWindowsSettings != false) AddAction("Settings", OpenSettingsAsync);
            if (options.ShowSystemSearch != false) AddAction("Search", OpenSystemSearchAsync);
            if (options.ShowPower != false)
            {
                var submenu = new MenuFlyoutSubItem { Text = T("Power") };
                AddPowerItems(submenu.Items);
                menu.Items.Add(submenu);
            }
        }
        menu.ShowAt(account);

        void AddLink(string key, string uri) => AddAction(key, () =>
            OpenAsync(() => LaunchUriAsync(uri), ProfileStore.Options.HideAfterAccount, T("OpenFailed"), uri));

        void AddAction(string key, Func<Task> open)
        {
            var item = new MenuFlyoutItem { Text = T(key) };
            item.Click += async (_, _) => await open();
            menu.Items.Add(item);
        }
    }

    private void AddPowerItems(System.Collections.Generic.IList<MenuFlyoutItemBase> items)
    {
        bool live = TrialPower.Live;
        if (ProfileLocation.Current.IsTest)
            items.Add(new MenuFlyoutItem { Text = T(live ? "LiveMode" : "TestMode"), IsEnabled = false });
        var availability = WindowsPower.Available();
        foreach (var action in Enum.GetValues<PowerAction>())
        {
            bool available = action switch
            {
                PowerAction.Sleep => availability.Sleep,
                PowerAction.Hibernate => availability.Hibernate,
                _ => true
            };
            string label = T(action.ToString());
            var item = new MenuFlyoutItem
            {
                Text = available ? label : label + " · " + T("Unavailable"),
                IsEnabled = available
            };
            item.Click += async (_, _) => await DispatchAsync(new PowerRequest(action, live));
            items.Add(item);
        }
    }

    private static async Task<bool> LaunchUriAsync(string uri) => await Launcher.LaunchUriAsync(new Uri(uri));

    private Task OpenSettingsAsync() =>
        OpenAsync(() => LaunchUriAsync("ms-settings:"), ProfileStore.Options.HideAfterWindowsSettings,
            T("OpenFailed"), "ms-settings:");

    private Task OpenSystemSearchAsync() =>
        OpenAsync(async () =>
        {
            bool hide = ProfileStore.Options.HideAfterSystemSearch;
            var result = await SystemSearchPanel.OpenAsync(hide);
            if (result == SearchDispatch.Confirmed && hide)
                App.MainWindow.MinimizeAfterItemLaunch(true);
            return result != SearchDispatch.Rejected;
        }, false, T("Search"), T("SearchFailed"));

    internal static async Task<bool> ApplyOnSuccessAsync(Func<Task<bool>> launch, bool hide, Action onHide)
    {
        if (!await launch()) return false;
        if (hide) onHide();
        return true;
    }

    private async Task OpenAsync(Func<Task<bool>> launch, bool hide, string error, string detail)
    {
        if (opening) return;
        opening = true;
        try
        {
            try
            {
                if (await ApplyOnSuccessAsync(launch, hide, () => App.MainWindow.MinimizeAfterItemLaunch(true))) return;
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or UnauthorizedAccessException
                or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                detail += Environment.NewLine + ex.Message;
            }
            await MessageAsync(error, detail);
        }
        finally { opening = false; }
    }

    private async Task DispatchAsync(PowerRequest request)
    {
        if (dispatching) return;
        dispatching = true;
        try
        {
            string label = T(request.Action.ToString());
            bool confirmed = false;
            if (request.NeedsConfirmation)
            {
                var confirmation = new ContentDialog
                {
                    XamlRoot = XamlRoot,
                    Title = label,
                    Content = T(request.LiveAtOpen ? "Confirm" : "SimulateConfirm"),
                    PrimaryButtonText = label,
                    CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
                    DefaultButton = ContentDialogButton.Close
                };
                if (await confirmation.ShowAsync() != ContentDialogResult.Primary) return;
                confirmed = true;
            }
            bool sent;
            try { sent = await Task.Run(() => WindowsPower.Execute(request, confirmed)); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                await MessageAsync(label, ex.Message);
                return;
            }
            if (!sent) await MessageAsync(label, T("Simulated"));
        }
        finally { dispatching = false; }
    }

    private async Task MessageAsync(string title, string detail)
    {
        await new ContentDialog
        {
            XamlRoot = XamlRoot, Title = title, Content = detail, CloseButtonText = "OK"
        }.ShowAsync();
    }
}

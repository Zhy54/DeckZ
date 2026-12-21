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
    private readonly Button power = new();
    private readonly PersonPicture portrait = new() { Width = 23, Height = 23 };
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
        Spacing = 6;
        Margin = new Thickness(8, 0, 0, 0);
        VerticalAlignment = VerticalAlignment.Top;
        account.Height = settings.Height = power.Height = 35;
        account.Padding = new Thickness(8, 0, 8, 0);
        settings.Width = power.Width = 35;
        settings.Padding = power.Padding = new Thickness(0);
        settings.Content = new FontIcon { Glyph = "\uE770", FontSize = 16 };
        power.Content = new FontIcon { Glyph = "\uE7E8", FontSize = 16 };
        var identity = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        identity.Children.Add(portrait);
        identity.Children.Add(name);
        account.Content = identity;
        Children.Add(account);
        Children.Add(settings);
        Children.Add(power);
        account.Click += (_, _) => OpenAccount();
        settings.Click += async (_, _) => await OpenUriAsync("ms-settings:");
        power.Click += (_, _) =>
        {
            var menu = new MenuFlyout();
            AddPowerItems(menu.Items);
            menu.ShowAt(power);
        };
        Localize();
    }

    internal void Resize(double width)
    {
        name.Visibility = width < 760 ? Visibility.Collapsed : Visibility.Visible;
        compact = width < 610; // 650 DIP window, less horizontal margins and borders.
        if (compact && (settings.FocusState != FocusState.Unfocused || power.FocusState != FocusState.Unfocused))
            account.Focus(FocusState.Programmatic);
        settings.Visibility = power.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        SetLabel(account, T(compact ? "Actions" : "Account"), name.Text);
    }

    internal void Localize()
    {
        SetLabel(settings, T("Settings"));
        SetLabel(power, T("Power"));
        SetLabel(account, T(compact ? "Actions" : "Account"), name.Text);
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
        menu.Items.Add(new MenuFlyoutItem { Text = name.Text, IsEnabled = false });
        AddLink("YourInfo", "ms-settings:yourinfo");
        AddLink("SignIn", "ms-settings:signinoptions");
        AddLink("Website", "https://account.microsoft.com/");
        if (compact)
        {
            menu.Items.Add(new MenuFlyoutSeparator());
            AddLink("Settings", "ms-settings:");
            var submenu = new MenuFlyoutSubItem { Text = T("Power") };
            AddPowerItems(submenu.Items);
            menu.Items.Add(submenu);
        }
        menu.ShowAt(account);

        void AddLink(string key, string uri)
        {
            var item = new MenuFlyoutItem { Text = T(key) };
            item.Click += async (_, _) => await OpenUriAsync(uri);
            menu.Items.Add(item);
        }
    }

    private void AddPowerItems(System.Collections.Generic.IList<MenuFlyoutItemBase> items)
    {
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
            item.Click += async (_, _) => await DispatchAsync(action);
            items.Add(item);
        }
    }

    private async Task OpenUriAsync(string uri)
    {
        try
        {
            if (await Launcher.LaunchUriAsync(new Uri(uri))) return;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or UnauthorizedAccessException) { }
        await MessageAsync(T("OpenFailed"), uri);
    }

    private async Task DispatchAsync(PowerAction action)
    {
        if (dispatching) return;
        dispatching = true;
        try
        {
            string label = T(action.ToString());
            if (action is PowerAction.SignOut or PowerAction.ShutDown or PowerAction.Restart)
            {
                var confirmation = new ContentDialog
                {
                    XamlRoot = XamlRoot,
                    Title = label,
                    Content = T(ProfileLocation.Current.IsTest ? "SimulateConfirm" : "Confirm"),
                    PrimaryButtonText = label,
                    CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
                    DefaultButton = ContentDialogButton.Close
                };
                if (await confirmation.ShowAsync() != ContentDialogResult.Primary) return;
            }
            try { await Task.Run(() => WindowsPower.Execute(action)); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                await MessageAsync(label, ex.Message);
                return;
            }
            if (ProfileLocation.Current.IsTest) await MessageAsync(label, T("Simulated"));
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

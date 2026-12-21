using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;
using Forms = System.Windows.Forms;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private static string AccountText(string key) => LocalizationManager.GetString("Edge" + key);

    private async void BuildAccountSettings()
    {
        if (UserSettingsClass.RestartPending) return;
        var body = new StackPanel { Spacing = 10 };
        AccountDisplayCard.Content = body;
        var options = ProfileStore.Options;
        var defaultIdentity = await WindowsAccount.ReadAsync(options with { AccountName = null, AccountPicture = null });
        var current = options.AccountName == null && options.AccountPicture == null
            ? defaultIdentity : await WindowsAccount.ReadAsync(options);
        string selectedPicture = null;
        string picture = options.AccountPicture;
        var name = new TextBox
        {
            Header = AccountText("Name"),
            Text = options.AccountName ?? "",
            PlaceholderText = defaultIdentity.Name,
            MaxLength = 120
        };
        var preview = new PersonPicture
        {
            Width = 56, Height = 56, DisplayName = current.Name, ProfilePicture = current.Picture
        };
        var resetName = new Button { Content = AccountText("ResetName") };
        var choosePicture = new Button { Content = AccountText("ChoosePicture") };
        var resetPicture = new Button { Content = AccountText("ResetPicture") };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        void ShowError(string text)
        {
            error.Text = text;
            error.Visibility = Visibility.Visible;
        }
        name.TextChanged += (_, _) =>
            preview.DisplayName = string.IsNullOrWhiteSpace(name.Text) ? defaultIdentity.Name : name.Text.Trim();
        resetName.Click += (_, _) => name.Text = "";
        resetPicture.Click += (_, _) =>
        {
            selectedPicture = picture = null;
            preview.ProfilePicture = defaultIdentity.Picture;
            error.Visibility = Visibility.Collapsed;
        };

        var apply = new Button { Content = AccountText("Apply") };
        var actions = new FlowLine();
        foreach (var button in new[] { resetName, choosePicture, resetPicture, apply })
            actions.Children.Add(button);
        foreach (var element in new FrameworkElement[] { name, preview, actions, error })
            body.Children.Add(element);
        choosePicture.Click += async (_, _) =>
        {
            using var picker = new Forms.OpenFileDialog
            {
                Filter = AccountText("ImageFiles") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
            };
            if (picker.ShowDialog() != Forms.DialogResult.OK) return;
            apply.IsEnabled = choosePicture.IsEnabled = resetPicture.IsEnabled = false;
            try
            {
                preview.ProfilePicture = await WindowsAccount.DecodeAsync(picker.FileName);
                selectedPicture = picker.FileName;
                error.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or System.Runtime.InteropServices.COMException or ArgumentException)
            {
                ShowError(AccountText("InvalidPicture"));
            }
            finally { apply.IsEnabled = choosePicture.IsEnabled = resetPicture.IsEnabled = true; }
        };
        apply.Click += async (_, _) =>
        {
            if (UserSettingsClass.RestartPending) return;
            apply.IsEnabled = choosePicture.IsEnabled = resetPicture.IsEnabled = false;
            try
            {
                if (selectedPicture != null)
                {
                    var saved = ProfileStore.KeepIcon(selectedPicture);
                    await WindowsAccount.DecodeAsync(saved);
                    picture = Path.GetFileName(saved);
                }
                string customName = name.Text.Trim();
                ProfileStore.Change(ProfileStore.Options with
                {
                    AccountName = customName.Length == 0 ? null : customName,
                    AccountPicture = picture
                });
                selectedPicture = null;
                error.Visibility = Visibility.Collapsed;
                await App.MainWindow.RefreshEdgeAccountAsync();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or System.Runtime.InteropServices.COMException or ArgumentException)
            {
                ShowError(AccountText("SaveFailed"));
            }
            finally { apply.IsEnabled = choosePicture.IsEnabled = resetPicture.IsEnabled = true; }
        };
    }
}

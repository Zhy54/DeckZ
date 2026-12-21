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

    private async void EditAccount_Click(object sender, RoutedEventArgs e)
    {
        if (UserSettingsClass.RestartPending) return;
        var options = ProfileStore.Options;
        var defaultIdentity = await WindowsAccount.ReadAsync(options with { AccountName = null, AccountPicture = null });
        var current = await WindowsAccount.ReadAsync(options);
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

        var body = new StackPanel { Spacing = 10 };
        foreach (var element in new FrameworkElement[] { name, resetName, preview, choosePicture, resetPicture, error })
            body.Children.Add(element);
        var dialog = new ContentDialog
        {
            XamlRoot = Content.XamlRoot,
            Title = AccountText("Customize"),
            Content = body,
            PrimaryButtonText = AccountText("Apply"),
            CloseButtonText = LocalizationManager.GetString("ButtonCancel")
        };
        choosePicture.Click += async (_, _) =>
        {
            using var picker = new Forms.OpenFileDialog
            {
                Filter = AccountText("ImageFiles") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
            };
            if (picker.ShowDialog() != Forms.DialogResult.OK) return;
            dialog.IsPrimaryButtonEnabled = choosePicture.IsEnabled = resetPicture.IsEnabled = false;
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
            finally { dialog.IsPrimaryButtonEnabled = choosePicture.IsEnabled = resetPicture.IsEnabled = true; }
        };
        dialog.PrimaryButtonClick += async (_, args) =>
        {
            var deferral = args.GetDeferral();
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
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or System.Runtime.InteropServices.COMException or ArgumentException)
            {
                args.Cancel = true;
                ShowError(AccountText("SaveFailed"));
            }
            finally { deferral.Complete(); }
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            await App.MainWindow.RefreshEdgeAccountAsync();
    }
}

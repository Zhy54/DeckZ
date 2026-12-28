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

    int identityGeneration;
    private async void BuildAccountSettings()
    {
        if (UserSettingsClass.RestartPending) return;
        var body = new StackPanel { Spacing = 10 };
        AccountDisplayCard.Content = body;
        var options = draft.Options;
        int generation = ++identityGeneration;
        var defaultIdentity = await WindowsAccount.ReadAsync(options with { AccountName = null, AccountPicture = null });
        var current = options.AccountName == null && options.AccountPicture == null
            ? defaultIdentity : await WindowsAccount.ReadAsync(options);
        if (generation != identityGeneration || closed) return;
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
        name.TextChanging += (_, _) =>
        {
            if (generation != identityGeneration || closed) return;
            string value = name.Text.Trim();
            preview.DisplayName = value.Length == 0 ? defaultIdentity.Name : value;
            EditOptions(draft.Options with { AccountName = value.Length == 0 ? null : value });
        };
        resetName.Click += (_, _) => name.Text = "";
        resetPicture.Click += (_, _) =>
        {
            pendingPicture = null;
            EditOptions(draft.Options with { AccountPicture = null });
            preview.ProfilePicture = defaultIdentity.Picture;
            error.Visibility = Visibility.Collapsed;
        };

        var actions = new FlowLine();
        foreach (var button in new[] { resetName, choosePicture, resetPicture })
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
            choosePicture.IsEnabled = resetPicture.IsEnabled = false;
            try
            {
                var picture = await WindowsAccount.DecodeAsync(picker.FileName);
                if (generation != identityGeneration || closed) return;
                preview.ProfilePicture = picture;
                pendingPicture = picker.FileName;
                Changed();
                error.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or System.Runtime.InteropServices.COMException or ArgumentException)
            {
                ShowError(AccountText("InvalidPicture"));
            }
            finally { choosePicture.IsEnabled = resetPicture.IsEnabled = true; }
        };
    }
}

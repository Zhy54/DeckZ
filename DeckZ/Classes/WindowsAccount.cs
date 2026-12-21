using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Foundation.Metadata;
using Windows.System;
using Windows.Storage;

namespace DeckZ.Classes;

internal static class WindowsAccount
{
    internal static async Task<(string Name, ImageSource Picture)> ReadAsync(EditorOptions options)
    {
        string name = options.AccountName?.Trim();
        ImageSource picture = null;
        User user = null;
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(options.AccountPicture))
        {
            try
            {
                if (ApiInformation.IsMethodPresent("Windows.System.User", "GetDefault"))
                    user = User.GetDefault();
                else
                {
                    var users = await User.FindAllAsync();
                    if (users.Count == 1) user = users[0];
                }
            }
            catch (Exception ex) when (Unavailable(ex)) { }
        }
        if (string.IsNullOrEmpty(name) && user != null)
        {
            try { name = await user.GetPropertyAsync(KnownUserProperties.DisplayName) as string; }
            catch (Exception ex) when (Unavailable(ex)) { }
        }
        try
        {
            if (!string.IsNullOrEmpty(options.AccountPicture))
            {
                // Only look up a library filename, including when restoring an older backup.
                var fileName = options.AccountPicture;
                if (fileName == Path.GetFileName(fileName) && fileName != "." && fileName != "..")
                    picture = await DecodeAsync(Path.Combine(UserSettingsClass.SettingsDir, "Icons", fileName));
            }
            else if (user != null)
            {
                var reference = await user.GetPictureAsync(UserPictureSize.Size64x64);
                if (reference != null)
                {
                    using var stream = await reference.OpenReadAsync();
                    var image = new BitmapImage { DecodePixelWidth = 96 };
                    await image.SetSourceAsync(stream);
                    picture = image;
                }
            }
        }
        catch (Exception ex) when (Unavailable(ex)) { }
        return (string.IsNullOrWhiteSpace(name) ? Environment.UserName : name, picture);
    }

    internal static async Task<BitmapImage> DecodeAsync(string path)
    {
        if (new FileInfo(path).Length > 20 * 1024 * 1024)
            throw new InvalidDataException("Account picture exceeds the size limit.");
        var file = await StorageFile.GetFileFromPathAsync(path);
        using var stream = await file.OpenReadAsync();
        var image = new BitmapImage { DecodePixelWidth = 96 };
        await image.SetSourceAsync(stream);
        return image;
    }

    private static bool Unavailable(Exception ex) => ex is System.Runtime.InteropServices.COMException
        or UnauthorizedAccessException or IOException or ArgumentException or NotSupportedException;
}

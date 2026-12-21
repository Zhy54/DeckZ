using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using DeckZ.Classes;

namespace DeckZ.Controls
{
    public sealed partial class AboutSectionControl : UserControl
    {
        internal event EventHandler DeveloperRequested;
        private int maintainerClicks;
        private long lastClick;

        private void MaintainerPressed(object sender, PointerRoutedEventArgs e)
        {
            if (!e.GetCurrentPoint((UIElement)sender).Properties.IsLeftButtonPressed) return;
            long now = Environment.TickCount64;
            if (now - lastClick > 1300) maintainerClicks = 0;
            lastClick = now;
            if (++maintainerClicks < 5) return;
            maintainerClicks = 0;
            DeveloperRequested?.Invoke(this, EventArgs.Empty);
        }

        public AboutSectionControl()
        {
            this.InitializeComponent();
            ForkByLabel.PointerPressed += MaintainerPressed;
            MaintainerName.PointerPressed += MaintainerPressed;
            this.Loaded += AboutSectionControl_Loaded;
            this.Unloaded += AboutSectionControl_Unloaded;
        }

        private void AboutSectionControl_Loaded(object sender, RoutedEventArgs e)
        {
            LocalizationManager.LanguageChanged -= AboutSectionControl_LanguageChanged;
            LocalizationManager.LanguageChanged += AboutSectionControl_LanguageChanged;
            LoadLocalizedStrings();
        }

        private void AboutSectionControl_Unloaded(object sender, RoutedEventArgs e)
        {
            LocalizationManager.LanguageChanged -= AboutSectionControl_LanguageChanged;
        }

        private void AboutSectionControl_LanguageChanged(object sender, EventArgs e)
        {
            DispatcherQueue.TryEnqueue(LoadLocalizedStrings);
        }

        private void LoadLocalizedStrings()
        {
            try
            {
                SubtitleText.Text = LocalizationManager.GetString("AboutSubtitle");
                VersionLabel.Text = LocalizationManager.GetString("AboutVersion");
                ForkByLabel.Text = LocalizationManager.GetString("AboutForkBy");
                BasedOnLabel.Text = LocalizationManager.GetString("AboutBasedOn");
                GitHubLabel.Text = LocalizationManager.GetString("AboutGitHub");
                LicenseLabel.Text = LocalizationManager.GetString("AboutLicense");
                LicenseLink.Content = LocalizationManager.GetString("AboutViewLicense");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AboutSectionControl] Error loading localized strings: {ex.Message}");
            }
        }

        private void VersionText_Loaded(object sender, RoutedEventArgs e)
        {
            // Update the version string
            string versionString = Assembly.GetExecutingAssembly().GetName().Version.ToString();
            var information = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            VersionText.Text = information?.Contains("-beta.") == true
                ? information.Replace("-beta.", " Beta ") : versionString;
        }
    }
}



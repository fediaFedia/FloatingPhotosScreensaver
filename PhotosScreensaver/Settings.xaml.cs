using System;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;

namespace PhotosScreensaver
{
    /// <summary>
    /// Interaction logic for Settings.xaml
    /// </summary>
    public partial class Settings : Window
    {
        public Settings()
        {
            InitializeComponent();
            LoadAllSettings();
            
            // Add event handlers for color preview updates
            bgColor1TextBox.TextChanged += BgColor1TextBox_TextChanged;
            bgColor2TextBox.TextChanged += BgColor2TextBox_TextChanged;
        }

        private void LoadAllSettings()
        {
            // Load path and discovery mode
            var path = SettingsUtilities.LoadSetting("photopath");
            var imageDiscoveryModeSetting = SettingsUtilities.LoadSetting("imagediscoverymode")?.ToString();

            if (!Enum.TryParse(imageDiscoveryModeSetting, true, out FileDiscoveryMode imageDiscoveryMode))
            {
                imageDiscoveryMode = FileDiscoveryMode.AllFiles;
            }

            if (path != null)
            {
                filePathBox.Text = path.ToString();
            }

            switch (imageDiscoveryMode)
            {
                case FileDiscoveryMode.FilesInRandomDirectory:
                    ImagesFromRandomDirectory.IsChecked = true;
                    break;
                case FileDiscoveryMode.RandomSelection:
                    RandomSelection.IsChecked = true;
                    break;
                case FileDiscoveryMode.ThisWeekInHistory:
                    ThisWeekInHistory.IsChecked = true;
                    break;
                default:
                    DiscoverAllImages.IsChecked = true;
                    break;
            }

            // Load new settings
            var density = SettingsUtilities.LoadSetting("density");
            if (density != null && double.TryParse(density.ToString(), out double densityValue))
            {
                densitySlider.Value = Math.Max(0.5, Math.Min(10, densityValue));
            }

            var flowSpeed = SettingsUtilities.LoadSetting("flowspeed");
            if (flowSpeed != null && double.TryParse(flowSpeed.ToString(), out double speedValue))
            {
                flowSpeedSlider.Value = Math.Max(10, Math.Min(200, speedValue));
            }

            var direction = SettingsUtilities.LoadSetting("direction");
            if (direction != null && int.TryParse(direction.ToString(), out int dirValue))
            {
                switch (dirValue)
                {
                    case 0: directionDown.IsChecked = true; break;
                    case 1: directionUp.IsChecked = true; break;
                    case 2: directionLeft.IsChecked = true; break;
                    case 3: directionRight.IsChecked = true; break;
                }
            }

            var bgColor1 = SettingsUtilities.LoadSetting("bgcolor1");
            if (bgColor1 != null && bgColor1.ToString().StartsWith("#"))
            {
                bgColor1TextBox.Text = bgColor1.ToString();
            }

            var bgColor2 = SettingsUtilities.LoadSetting("bgcolor2");
            if (bgColor2 != null && bgColor2.ToString().StartsWith("#"))
            {
                bgColor2TextBox.Text = bgColor2.ToString();
            }

            var showClock = SettingsUtilities.LoadSetting("showclock");
            if (showClock != null && bool.TryParse(showClock.ToString(), out bool clockValue))
            {
                showClockCheckBox.IsChecked = clockValue;
            }

            var perfScale = SettingsUtilities.LoadSetting("performancescale");
            if (perfScale != null && double.TryParse(perfScale.ToString(), out double scaleValue))
            {
                performanceScaleSlider.Value = Math.Max(0.1, Math.Min(2.0, scaleValue));
            }

            // Update color previews
            UpdateColorPreview(bgColor1TextBox.Text, bgColor1Preview);
            UpdateColorPreview(bgColor2TextBox.Text, bgColor2Preview);
        }

        private void BgColor1TextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateColorPreview(bgColor1TextBox.Text, bgColor1Preview);
        }

        private void BgColor2TextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateColorPreview(bgColor2TextBox.Text, bgColor2Preview);
        }

        private void UpdateColorPreview(string colorText, System.Windows.Shapes.Rectangle preview)
        {
            try
            {
                if (colorText.StartsWith("#") && colorText.Length >= 7)
                {
                    var color = (Color)ColorConverter.ConvertFromString(colorText);
                    preview.Fill = new SolidColorBrush(color);
                }
                else
                {
                    preview.Fill = Brushes.Gray;
                }
            }
            catch
            {
                preview.Fill = Brushes.Gray;
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            // Save photo path and discovery mode
            SettingsUtilities.SaveSetting("photopath", filePathBox.Text);

            if (DiscoverAllImages.IsChecked.GetValueOrDefault())
            {
                SettingsUtilities.SaveSetting("imagediscoverymode", "AllFiles");
            }
            else if (ImagesFromRandomDirectory.IsChecked.GetValueOrDefault())
            {
                SettingsUtilities.SaveSetting("imagediscoverymode", "FilesInRandomDirectory");
            }
            else if (ThisWeekInHistory.IsChecked.GetValueOrDefault())
            {
                SettingsUtilities.SaveSetting("imagediscoverymode", "ThisWeekInHistory");
            }
            else if (RandomSelection.IsChecked.GetValueOrDefault())
            {
                SettingsUtilities.SaveSetting("imagediscoverymode", "RandomSelection");
            }

            // Save new settings
            SettingsUtilities.SaveSetting("density", densitySlider.Value);
            SettingsUtilities.SaveSetting("flowspeed", flowSpeedSlider.Value);

            // Save direction
            int direction = 0;
            if (directionUp.IsChecked.GetValueOrDefault()) direction = 1;
            else if (directionLeft.IsChecked.GetValueOrDefault()) direction = 2;
            else if (directionRight.IsChecked.GetValueOrDefault()) direction = 3;
            SettingsUtilities.SaveSetting("direction", direction);

            // Save background colors
            SettingsUtilities.SaveSetting("bgcolor1", bgColor1TextBox.Text);
            SettingsUtilities.SaveSetting("bgcolor2", bgColor2TextBox.Text);

            // Save display options
            SettingsUtilities.SaveSetting("showclock", showClockCheckBox.IsChecked.GetValueOrDefault());
            SettingsUtilities.SaveSetting("performancescale", performanceScaleSlider.Value);

            System.Windows.Application.Current.Shutdown();
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            using (var fileDialog = new FolderBrowserDialog())
            {
                DialogResult result = fileDialog.ShowDialog();
                if (result == System.Windows.Forms.DialogResult.OK )
                {
                    filePathBox.Text = fileDialog.SelectedPath;
                }
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Application.Current.Shutdown();
        }
    }
}
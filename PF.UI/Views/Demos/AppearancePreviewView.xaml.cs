using System;
using System.Windows;
using System.Windows.Controls;
using PF.UI.Shared.Tools;

namespace PF.UI.Views.Demos
{
    public partial class AppearancePreviewView : UserControl
    {
        private static readonly Uri DarkSurfacesUri =
            new("pack://application:,,,/PF.UI;component/Themes/PreviewDarkSurfaces.xaml", UriKind.Absolute);

        /// <summary>预览用的深色底色字典（叠加在应用资源最后，离开本页时保留，直到取消勾选）。</summary>
        private static ResourceDictionary? _darkSurfaces;

        private static bool _previewEnabled;

        public AppearancePreviewView()
        {
            InitializeComponent();
            DarkSurfacesToggle.IsChecked = _previewEnabled;
        }

        private void DarkSurfacesToggle_Changed(object sender, RoutedEventArgs e)
        {
            var enabled = DarkSurfacesToggle.IsChecked == true;
            if (enabled == _previewEnabled)
            {
                return;
            }

            _previewEnabled = enabled;
            if (enabled)
            {
                ThemeManager.ThemeChanged += ThemeManager_ThemeChanged;
            }
            else
            {
                ThemeManager.ThemeChanged -= ThemeManager_ThemeChanged;
            }

            UpdateDarkSurfaces();
        }

        private static void ThemeManager_ThemeChanged(object? sender, EventArgs e) => UpdateDarkSurfaces();

        /// <summary>只在深色主题下叠加新底色；切回浅色时移除，避免浅色主题用上深色底。</summary>
        private static void UpdateDarkSurfaces()
        {
            var resources = Application.Current.Resources.MergedDictionaries;
            var shouldApply = _previewEnabled && ThemeManager.IsDark;

            if (shouldApply && _darkSurfaces == null)
            {
                _darkSurfaces = new ResourceDictionary { Source = DarkSurfacesUri };
                resources.Add(_darkSurfaces);
            }
            else if (!shouldApply && _darkSurfaces != null)
            {
                resources.Remove(_darkSurfaces);
                _darkSurfaces = null;
            }
        }
    }
}

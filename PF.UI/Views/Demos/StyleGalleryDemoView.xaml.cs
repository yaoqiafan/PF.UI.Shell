using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PF.UI.ViewModels.Demos;

namespace PF.UI.Views.Demos
{
    public partial class StyleGalleryDemoView : UserControl
    {
        private Dictionary<string, FrameworkElement>? _anchors;
        private Dictionary<string, DemoTocItem>? _tocMap;
        private bool _navigating;

        public StyleGalleryDemoView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Loaded -= OnLoaded;
            _anchors = new Dictionary<string, FrameworkElement>
            {
                ["Status"]     = Section_Status,
                ["Compact"]    = Section_Compact,
                ["Inputs"]     = Section_Inputs,
                ["Containers"] = Section_Containers,
                ["Text"]       = Section_Text,
                ["Props"]      = Section_Props,
                ["DataRules"]     = Section_DataRules,
                ["PopupMaterial"] = Section_PopupMaterial,
                ["Design52"]      = Section_Design52,
            };
            _tocMap = new Dictionary<string, DemoTocItem>();
            if (DataContext is StyleGalleryDemoViewModel vm)
            {
                foreach (var item in vm.TocItems)
                    _tocMap[item.Anchor] = item;
                if (vm.TocItems.Count > 0)
                    vm.TocItems[0].IsActive = true;
            }
            UpdateActiveToc();
        }

        private void TocItem_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is DemoTocItem toc
                && _anchors != null && _anchors.TryGetValue(toc.Anchor, out var target))
            {
                _navigating = true;
                DemoTocNavigator.ScrollTo(ContentScroll, _anchors.Values, target);
                SetActiveToc(toc.Anchor);
                // 刚建好的控件在 Loaded 之后可能还会变高，等它们排完再对齐一次
                Dispatcher.BeginInvoke(new System.Action(() =>
                { DemoTocNavigator.ScrollTo(ContentScroll, _anchors.Values, target); _navigating = false; }),
                    System.Windows.Threading.DispatcherPriority.Input);
            }
        }

        private void ContentScroll_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (_navigating || _anchors == null || DataContext is not StyleGalleryDemoViewModel) return;
            UpdateActiveToc();
        }

        private void UpdateActiveToc()
        {
            if (_anchors == null || DataContext is not StyleGalleryDemoViewModel vm) return;
            var scrollCenter = ContentScroll.VerticalOffset + ContentScroll.ViewportHeight * 0.3;
            string? bestAnchor = null;
            foreach (var kv in _anchors)
            {
                var t = kv.Value.TransformToVisual(ContentScroll.Content as UIElement);
                if (t.Transform(new Point(0, 0)).Y <= scrollCenter)
                    bestAnchor = kv.Key;
            }
            if (bestAnchor != null) SetActiveToc(bestAnchor);
        }

        private void SetActiveToc(string anchor)
        {
            if (_tocMap == null) return;
            foreach (var kv in _tocMap)
                kv.Value.IsActive = false;
            if (_tocMap.TryGetValue(anchor, out var a))
                a.IsActive = true;
        }
    }
}

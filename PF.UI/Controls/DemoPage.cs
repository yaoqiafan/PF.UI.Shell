using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace PF.UI.Views.Controls
{
    /// <summary>
    ///     演示页外壳：页头（标题、副标题、右侧附加内容）加可滚动的正文。
    /// </summary>
    /// <remarks>
    ///     3.0 起演示程序按“每个控件一页”组织，单页都很短，不再需要右侧目录和锚点跳转，
    ///     所以把各页重复的页头、滚动区域收进这一个控件。用法：
    ///     <code>
    ///         &lt;controls:DemoPage Title="按钮 Button" Subtitle="ButtonDefault · ButtonPrimary …"&gt;
    ///             &lt;StackPanel&gt; …各小节… &lt;/StackPanel&gt;
    ///         &lt;/controls:DemoPage&gt;
    ///     </code>
    ///     正文放在 <see cref="ScrollViewer" /> 里，所以正文中的 <c>pf:DeferredContent Mode="WhenVisible"</c>
    ///     会在滚动到附近时才构建。
    /// </remarks>
    [ContentProperty(nameof(Body))]
    public class DemoPage : UserControl
    {
        private readonly TextBlock _title;
        private readonly TextBlock _subtitle;
        private readonly ContentPresenter _headerExtra;
        private readonly Border _bodyHost;

        public DemoPage()
        {
            SetResourceReference(BackgroundProperty, "BackgroundBrush");

            _title = new TextBlock { FontSize = 20, FontWeight = FontWeights.Bold };
            _title.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryTextBrush");

            _subtitle = new TextBlock
            {
                FontSize = 12,
                Margin = new Thickness(0, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                Visibility = Visibility.Collapsed
            };
            _subtitle.SetResourceReference(TextBlock.ForegroundProperty, "SecondaryTextBrush");

            var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titles.Children.Add(_title);
            titles.Children.Add(_subtitle);

            _headerExtra = new ContentPresenter
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(20, 0, 0, 0)
            };
            Grid.SetColumn(_headerExtra, 1);

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.Children.Add(titles);
            headerGrid.Children.Add(_headerExtra);

            var header = new Border
            {
                Padding = new Thickness(24, 14, 24, 12),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = headerGrid
            };
            header.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            header.SetResourceReference(Border.BackgroundProperty, "RegionBrush");

            _bodyHost = new Border
            {
                Margin = new Thickness(24, 16, 24, 24),
                MaxWidth = 860,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = _bodyHost
            };
            Grid.SetRow(scroll, 1);

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.Children.Add(header);
            root.Children.Add(scroll);

            Content = root;
        }

        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            nameof(Title), typeof(string), typeof(DemoPage),
            new PropertyMetadata(string.Empty, (d, e) => ((DemoPage) d)._title.Text = e.NewValue as string ?? string.Empty));

        /// <summary>页头大标题，例如“按钮 Button”。</summary>
        public string Title
        {
            get => (string) GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
            nameof(Subtitle), typeof(string), typeof(DemoPage),
            new PropertyMetadata(string.Empty, OnSubtitleChanged));

        /// <summary>页头副标题，一般列出本页演示的样式或类型名；为空时不显示。</summary>
        public string Subtitle
        {
            get => (string) GetValue(SubtitleProperty);
            set => SetValue(SubtitleProperty, value);
        }

        private static void OnSubtitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var page = (DemoPage) d;
            var text = e.NewValue as string ?? string.Empty;
            page._subtitle.Text = text;
            page._subtitle.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        }

        public static readonly DependencyProperty HeaderExtraProperty = DependencyProperty.Register(
            nameof(HeaderExtra), typeof(object), typeof(DemoPage),
            new PropertyMetadata(null, (d, e) => ((DemoPage) d)._headerExtra.Content = e.NewValue));

        /// <summary>页头右侧的附加内容，例如交互日志。</summary>
        public object? HeaderExtra
        {
            get => GetValue(HeaderExtraProperty);
            set => SetValue(HeaderExtraProperty, value);
        }

        public static readonly DependencyProperty BodyProperty = DependencyProperty.Register(
            nameof(Body), typeof(object), typeof(DemoPage),
            new PropertyMetadata(null, OnBodyChanged));

        /// <summary>正文，写在标签里即可（ContentProperty）。</summary>
        public object? Body
        {
            get => GetValue(BodyProperty);
            set => SetValue(BodyProperty, value);
        }

        private static void OnBodyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var page = (DemoPage) d;
            page._bodyHost.Child = e.NewValue as UIElement
                                   ?? (e.NewValue == null ? null : new ContentPresenter { Content = e.NewValue });
        }
    }
}

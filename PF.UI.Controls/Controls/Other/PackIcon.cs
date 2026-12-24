using System.Collections.Concurrent;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace PF.UI.Controls;

public class PackIcon : Control
{
    // 按图标种类缓存路径字符串和解析好并冻结的几何：同一种图标无论出现多少次只读取、解析一次，所有实例共享。
    // 冻结后可跨线程共享（启动屏等独立 UI 线程也能用）。
    private static readonly ConcurrentDictionary<PackIconKind, IconEntry> _cache = new();

    private sealed record IconEntry(string? Data, Geometry? Geometry);

    static PackIcon()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(PackIcon), new FrameworkPropertyMetadata(typeof(PackIcon)));
    }

    public static readonly DependencyProperty KindProperty
        = DependencyProperty.Register(nameof(Kind), typeof(PackIconKind), typeof(PackIcon),
            new PropertyMetadata(default(PackIconKind), KindPropertyChangedCallback));

    private static void KindPropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((PackIcon)d).UpdateData();

    public PackIconKind Kind
    {
        get => (PackIconKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    private static readonly DependencyPropertyKey DataPropertyKey
        = DependencyProperty.RegisterReadOnly(nameof(Data), typeof(string), typeof(PackIcon), new PropertyMetadata(""));

    public static readonly DependencyProperty DataProperty = DataPropertyKey.DependencyProperty;

    [TypeConverter(typeof(GeometryConverter))]
    public string? Data
    {
        get => (string?)GetValue(DataProperty);
        private set => SetValue(DataPropertyKey, value);
    }

    public static readonly DependencyProperty ScaleToSizeOfWithProperty =
        DependencyProperty.Register(nameof(ScaleToSizeOfWith), typeof(FrameworkElement), typeof(PackIcon),
            new PropertyMetadata(null, OnScaleToSizeOfWithChanged));

    public FrameworkElement? ScaleToSizeOfWith
    {
        get => (FrameworkElement?)GetValue(ScaleToSizeOfWithProperty);
        set => SetValue(ScaleToSizeOfWithProperty, value);
    }

    private static void OnScaleToSizeOfWithChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var icon = (PackIcon)d;
        BindingOperations.ClearBinding(icon, HeightProperty);
        BindingOperations.ClearBinding(icon, WidthProperty);

        if (e.NewValue is FrameworkElement source)
        {
            var binding = new Binding(nameof(FrameworkElement.ActualHeight))
            {
                Source = source,
                Mode = BindingMode.OneWay
            };
            icon.SetBinding(HeightProperty, binding);
            icon.SetBinding(WidthProperty, binding);
        }
    }

    private static readonly DependencyPropertyKey GeometryPropertyKey
        = DependencyProperty.RegisterReadOnly(nameof(Geometry), typeof(Geometry), typeof(PackIcon), new PropertyMetadata(null));

    public static readonly DependencyProperty GeometryProperty = GeometryPropertyKey.DependencyProperty;

    /// <summary>
    ///     当前图标解析好的几何（冻结、按种类共享）。模板直接绑定它，不再每个实例重新解析路径字符串。
    /// </summary>
    public Geometry? Geometry
    {
        get => (Geometry?)GetValue(GeometryProperty);
        private set => SetValue(GeometryPropertyKey, value);
    }

    /// <summary>
    ///     保留用于兼容。图标数据按需读取，用到哪个读哪个，没有需要提前载入的整张表，不必再调用。
    /// </summary>
    public static void Prewarm() => _ = GetEntry(default);

    /// <summary>
    ///     取某种图标的冻结几何（可在代码里直接画图标用）。未知种类返回 null。
    /// </summary>
    public static Geometry? GetGeometry(PackIconKind kind) => GetEntry(kind).Geometry;

    private static IconEntry GetEntry(PackIconKind kind) => _cache.GetOrAdd(kind, static k =>
    {
        var data = PackIconDataSource.Read(k);
        if (string.IsNullOrEmpty(data))
            return new IconEntry(data, null);

        var geometry = System.Windows.Media.Geometry.Parse(data);
        if (geometry.CanFreeze)
            geometry.Freeze();

        return new IconEntry(data, geometry);
    });
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateData();
    }

    private void UpdateData()
    {
        var entry = GetEntry(Kind);
        Data = entry.Data;
        Geometry = entry.Geometry;
    }
}

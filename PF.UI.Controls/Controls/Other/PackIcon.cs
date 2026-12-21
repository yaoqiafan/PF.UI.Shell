using System.Collections.Concurrent;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace PF.UI.Controls;

public class PackIcon : Control
{
    private static readonly Lazy<IDictionary<PackIconKind, string>> _dataIndex
        = new Lazy<IDictionary<PackIconKind, string>>(PackIconDataFactory.Create);

    // 按图标种类缓存解析好并冻结的几何：同一种图标无论出现多少次只解析一次，所有实例共享。
    // 冻结后可跨线程共享（启动屏等独立 UI 线程也能用）。
    private static readonly ConcurrentDictionary<PackIconKind, Geometry> _geometryCache = new();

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
    ///     提前载入图标数据。图标数据在第一次使用时会自动载入，一般不需要调用；
    ///     只在确实要避免首个图标出现时的短暂停顿时，在后台线程调用。
    /// </summary>
    public static void Prewarm() => _ = _dataIndex.Value;

    /// <summary>
    ///     取某种图标的冻结几何（可在代码里直接画图标用）。未知种类返回 null。
    /// </summary>
    public static Geometry? GetGeometry(PackIconKind kind)
    {
        if (_geometryCache.TryGetValue(kind, out var cached))
            return cached;

        if (!_dataIndex.Value.TryGetValue(kind, out var data) || string.IsNullOrEmpty(data))
            return null;

        var geometry = System.Windows.Media.Geometry.Parse(data);
        if (geometry.CanFreeze)
            geometry.Freeze();

        return _geometryCache.GetOrAdd(kind, geometry);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateData();
    }

    private void UpdateData()
    {
        string? data = null;
        _dataIndex.Value?.TryGetValue(Kind, out data);
        Data = data;
        Geometry = GetGeometry(Kind);
    }
}

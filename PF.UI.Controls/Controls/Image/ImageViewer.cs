using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;

namespace PF.UI.Controls;

/// <summary>
/// 图片浏览器：滚轮缩放（以鼠标为中心）、拖拽平移、1:1、左右旋转、右下角导航小窗、保存 / 用系统程序打开。
///
/// <para><b>视图变换</b>：缩放、平移、旋转全部合成一个 <see cref="MatrixTransform"/> 挂在图片的 RenderTransform 上，
/// 交互时只改矩阵，不改元素尺寸/边距，不触发重新布局。图片元素按<b>原图像素尺寸</b>摆放，
/// 所以 <see cref="ImageScale"/>（及"1:1"）始终相对原图像素，与是否降采样显示无关。</para>
///
/// <para><b>大图模式</b>（<see cref="DecodeMaxSide"/> &gt; 0，且 <see cref="Uri"/> 是本地文件）：后台线程按长边上限
/// 等比降采样解码，解码期间 <see cref="IsDecoding"/> 为 true（模板显示加载动画）；最近解过的图留在内存缓存里，
/// 换回来不用重解；不锁原图文件。"保存"此时直接复制原图文件，而不是把降采样后的图另存。
/// 默认 0 = 关闭，与旧版行为一致（UI 线程同步按原分辨率解码）。</para>
/// </summary>
[TemplatePart(Name = ElementPanelMain, Type = typeof(Panel))]
[TemplatePart(Name = ElementCanvasSmallImg, Type = typeof(Canvas))]
[TemplatePart(Name = ElementBorderMove, Type = typeof(Border))]
[TemplatePart(Name = ElementBorderBottom, Type = typeof(Border))]
[TemplatePart(Name = ElementImageMain, Type = typeof(Image))]
public class ImageViewer : Control
{
    #region Constants

    private const string ElementPanelMain = "PART_PanelMain";
    private const string ElementCanvasSmallImg = "PART_CanvasSmallImg";
    private const string ElementBorderMove = "PART_BorderMove";
    private const string ElementBorderBottom = "PART_BorderBottom";
    private const string ElementImageMain = "PART_ImageMain";

    /// <summary>滚轮/按钮每一级的缩放倍数。</summary>
    private const double ZoomStep = 1.2;

    /// <summary>最大放大倍数（相对原图像素）。</summary>
    private const double MaxScale = 50;

    #endregion

    #region Data

    // Filter 不在此处初始化：静态构造可能早于资源字典合并，且语言可在运行时切换，
    // 故改为每次弹窗前用 LanguageManager 现取（见 SaveAs）。
    private static readonly SaveFileDialog SaveFileDialog = new();

    private Panel? _panelMain;
    private Canvas? _canvasSmallImg;
    private Border? _borderMove;
    private Border? _borderBottom;
    private Image? _imageMain;

    /// <summary>图片元素上的视图变换（旋转 → 缩放 → 平移合成一个矩阵）。</summary>
    private readonly MatrixTransform _viewTransform = new();

    /// <summary>当前缩放（相对原图像素）。</summary>
    private double _scale = 1;

    /// <summary>旋转后图片外接框左上角在面板中的位置。</summary>
    private Vector _offset;

    /// <summary>顺时针旋转的四分之一圈数（0..3）。</summary>
    private int _quarterTurns;

    /// <summary>原图像素尺寸（未旋转）。</summary>
    private double _oriWidth, _oriHeight;

    private bool _hasImage;

    /// <summary>是否处于"适应窗口"状态：是的话面板尺寸变了重新适应，否则只保持位置合法。</summary>
    private bool _isFitted = true;

    private bool _isDragging;
    private Point _dragStartPoint;
    private Vector _dragStartOffset;

    private bool _isMiniDragging;
    private Point _miniStartPoint;
    private Thickness _miniStartMargin;

    private bool _showBorderBottom;
    private DispatcherTimer? _dispatcher;
    private bool _isLoaded;
    private MouseBinding? _mouseMoveBinding;

    /// <summary>内部改 <see cref="ImageScale"/>/<see cref="ImageRotate"/> 时置位，避免回调再反向应用一次。</summary>
    private bool _syncingProperties;

    /// <summary>大图模式：最近一次加载请求的令牌（后台解完时控件已换图就丢弃）。</summary>
    private object? _loadRequest;

    /// <summary>大图模式解出的位图及其原图尺寸：ImageSource 是它时，按原图尺寸摆放。</summary>
    private BitmapFrame? _decodedFrame;
    private int _decodedOriWidth, _decodedOriHeight;

    #endregion

    #region 大图模式解码缓存（进程内共享）

    /// <summary>
    ///     大图模式解码缓存的上限（字节，按解码后像素算），所有 ImageViewer 共用，默认 384 MB。
    ///     工控机内存紧张时可在启动时调小；设为 0 表示不缓存。调小时立即清掉超出的部分。
    /// </summary>
    public static long DecodeCacheBudgetBytes
    {
        get => ImageDecodeService.CacheBudgetBytes;
        set => ImageDecodeService.CacheBudgetBytes = value;
    }

    /// <summary>当前解码缓存占用（字节）。</summary>
    public static long DecodeCacheBytes => ImageDecodeService.CachedBytes;

    /// <summary>
    ///     清掉最久没用的解码缓存，直到占用不超过 <paramref name="targetBytes"/>。
    ///     适合在内存紧张时调用；正在显示的图片不受影响（控件自己持有位图）。
    /// </summary>
    public static void TrimDecodeCache(long targetBytes) => ImageDecodeService.Trim(Math.Max(0, targetBytes));

    /// <summary>
    ///     清空解码缓存。适合在关闭看图窗口、离开看图页面时调用；之后再打开同一张图会重新解码。
    /// </summary>
    public static void ClearDecodeCache() => ImageDecodeService.Clear();

    #endregion

    #region Dependency Properties

    public static readonly DependencyProperty ShowImgMapProperty = DependencyProperty.Register(
        nameof(ShowImgMap), typeof(bool), typeof(ImageViewer), new PropertyMetadata(ValueBoxes.FalseBox));

    public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(
        nameof(ImageSource), typeof(BitmapFrame), typeof(ImageViewer),
        new PropertyMetadata(default(BitmapFrame), OnImageSourceChanged));

    public static readonly DependencyProperty UriProperty = DependencyProperty.Register(
        nameof(Uri), typeof(Uri), typeof(ImageViewer),
        new PropertyMetadata(default(Uri), OnUriChanged));

    public static readonly DependencyProperty ShowToolBarProperty = DependencyProperty.Register(
        nameof(ShowToolBar), typeof(bool), typeof(ImageViewer), new PropertyMetadata(ValueBoxes.TrueBox));

    public static readonly DependencyProperty IsFullScreenProperty = DependencyProperty.Register(
        nameof(IsFullScreen), typeof(bool), typeof(ImageViewer), new PropertyMetadata(ValueBoxes.FalseBox));

    public static readonly DependencyProperty MoveGestureProperty = DependencyProperty.Register(
        nameof(MoveGesture), typeof(MouseGesture), typeof(ImageViewer),
        new UIPropertyMetadata(new MouseGesture(MouseAction.LeftClick), OnMoveGestureChanged));

    public static readonly DependencyProperty ImgPathProperty = DependencyProperty.Register(
        nameof(ImgPath), typeof(string), typeof(ImageViewer), new PropertyMetadata(default(string)));

    public static readonly DependencyProperty ImgSizeProperty = DependencyProperty.Register(
        nameof(ImgSize), typeof(long), typeof(ImageViewer), new PropertyMetadata(-1L));

    public static readonly DependencyProperty ShowFullScreenButtonProperty = DependencyProperty.Register(
        nameof(ShowFullScreenButton), typeof(bool), typeof(ImageViewer), new PropertyMetadata(ValueBoxes.FalseBox));

    public static readonly DependencyProperty ShowCloseButtonProperty = DependencyProperty.Register(
        nameof(ShowCloseButton), typeof(bool), typeof(ImageViewer), new PropertyMetadata(ValueBoxes.FalseBox));

    public static readonly DependencyProperty ImageContentProperty = DependencyProperty.Register(
        nameof(ImageContent), typeof(object), typeof(ImageViewer), new PropertyMetadata(default(object)));

    public static readonly DependencyProperty ImageMarginProperty = DependencyProperty.Register(
        nameof(ImageMargin), typeof(Thickness), typeof(ImageViewer), new PropertyMetadata(default(Thickness)));

    public static readonly DependencyProperty ImageWidthProperty = DependencyProperty.Register(
        nameof(ImageWidth), typeof(double), typeof(ImageViewer), new PropertyMetadata(ValueBoxes.Double0Box));

    public static readonly DependencyProperty ImageHeightProperty = DependencyProperty.Register(
        nameof(ImageHeight), typeof(double), typeof(ImageViewer), new PropertyMetadata(ValueBoxes.Double0Box));

    public static readonly DependencyProperty ImageScaleProperty = DependencyProperty.Register(
        nameof(ImageScale), typeof(double), typeof(ImageViewer),
        new PropertyMetadata(ValueBoxes.Double1Box, OnImageScaleChanged));

    public static readonly DependencyProperty ScaleStrProperty = DependencyProperty.Register(
        nameof(ScaleStr), typeof(string), typeof(ImageViewer), new PropertyMetadata("100%"));

    public static readonly DependencyProperty ImageRotateProperty = DependencyProperty.Register(
        nameof(ImageRotate), typeof(double), typeof(ImageViewer),
        new PropertyMetadata(ValueBoxes.Double0Box, OnImageRotateChanged));

    public static readonly DependencyProperty ShowSmallImgInternalProperty = DependencyProperty.Register(
        nameof(ShowSmallImgInternal), typeof(bool), typeof(ImageViewer), new PropertyMetadata(ValueBoxes.FalseBox));

    /// <summary>
    /// 大图模式的显示长边上限（像素）。&gt; 0 时，<see cref="Uri"/> 指向本地文件的图片在后台按此上限等比降采样解码；
    /// 0（默认）关闭，按原分辨率在 UI 线程同步解码（旧行为）。几千像素以上的图（线扫图等）建议设 4096。
    /// </summary>
    public static readonly DependencyProperty DecodeMaxSideProperty = DependencyProperty.Register(
        nameof(DecodeMaxSide), typeof(int), typeof(ImageViewer),
        new PropertyMetadata(0, OnDecodeMaxSideChanged));

    private static readonly DependencyPropertyKey IsDecodingPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsDecoding), typeof(bool), typeof(ImageViewer), new PropertyMetadata(ValueBoxes.FalseBox));

    /// <summary>大图模式下正在后台解码（模板据此显示加载动画）。</summary>
    public static readonly DependencyProperty IsDecodingProperty = IsDecodingPropertyKey.DependencyProperty;

    #endregion

    #region Properties

    public bool IsFullScreen
    {
        get => (bool)GetValue(IsFullScreenProperty);
        set => SetValue(IsFullScreenProperty, ValueBoxes.BooleanBox(value));
    }

    [ValueSerializer(typeof(MouseGestureValueSerializer))]
    [TypeConverter(typeof(MouseGestureConverter))]
    public MouseGesture MoveGesture
    {
        get => (MouseGesture)GetValue(MoveGestureProperty);
        set => SetValue(MoveGestureProperty, value);
    }

    public bool ShowImgMap
    {
        get => (bool)GetValue(ShowImgMapProperty);
        set => SetValue(ShowImgMapProperty, ValueBoxes.BooleanBox(value));
    }

    public BitmapFrame ImageSource
    {
        get => (BitmapFrame)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    public Uri Uri
    {
        get => (Uri)GetValue(UriProperty);
        set => SetValue(UriProperty, value);
    }

    public bool ShowToolBar
    {
        get => (bool)GetValue(ShowToolBarProperty);
        set => SetValue(ShowToolBarProperty, ValueBoxes.BooleanBox(value));
    }

    public object ImageContent
    {
        get => GetValue(ImageContentProperty);
        set => SetValue(ImageContentProperty, value);
    }

    /// <summary>当前图片的本地路径（本地文件为普通文件路径，"打开"按钮用它）。</summary>
    public string ImgPath
    {
        get => (string)GetValue(ImgPathProperty);
        set => SetValue(ImgPathProperty, value);
    }

    public long ImgSize
    {
        get => (long)GetValue(ImgSizeProperty);
        set => SetValue(ImgSizeProperty, value);
    }

    public bool ShowFullScreenButton
    {
        get => (bool)GetValue(ShowFullScreenButtonProperty);
        set => SetValue(ShowFullScreenButtonProperty, ValueBoxes.BooleanBox(value));
    }

    /// <summary>旋转后图片外接框左上角在面板中的位置（只读语义，由控件内部维护）。</summary>
    public Thickness ImageMargin
    {
        get => (Thickness)GetValue(ImageMarginProperty);
        set => SetValue(ImageMarginProperty, value);
    }

    /// <summary>当前显示宽度（旋转后、缩放后，只读语义）。</summary>
    public double ImageWidth
    {
        get => (double)GetValue(ImageWidthProperty);
        set => SetValue(ImageWidthProperty, value);
    }

    /// <summary>当前显示高度（旋转后、缩放后，只读语义）。</summary>
    public double ImageHeight
    {
        get => (double)GetValue(ImageHeightProperty);
        set => SetValue(ImageHeightProperty, value);
    }

    /// <summary>缩放比例（相对原图像素，1 = 1:1）。外部设置时以视图中心为基准缩放。</summary>
    public double ImageScale
    {
        get => (double)GetValue(ImageScaleProperty);
        set => SetValue(ImageScaleProperty, value);
    }

    public string ScaleStr
    {
        get => (string)GetValue(ScaleStrProperty);
        set => SetValue(ScaleStrProperty, value);
    }

    /// <summary>顺时针旋转角度（按 90° 取整）。外部设置时旋转后重新适应窗口。</summary>
    public double ImageRotate
    {
        get => (double)GetValue(ImageRotateProperty);
        set => SetValue(ImageRotateProperty, value);
    }

    public bool ShowSmallImgInternal
    {
        get => (bool)GetValue(ShowSmallImgInternalProperty);
        set => SetValue(ShowSmallImgInternalProperty, ValueBoxes.BooleanBox(value));
    }

    /// <inheritdoc cref="DecodeMaxSideProperty"/>
    public int DecodeMaxSide
    {
        get => (int)GetValue(DecodeMaxSideProperty);
        set => SetValue(DecodeMaxSideProperty, value);
    }

    /// <inheritdoc cref="IsDecodingProperty"/>
    public bool IsDecoding
    {
        get => (bool)GetValue(IsDecodingProperty);
        private set => SetValue(IsDecodingPropertyKey, ValueBoxes.BooleanBox(value));
    }

    public bool ShowCloseButton
    {
        get => (bool)GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, ValueBoxes.BooleanBox(value));
    }

    internal bool ShowBorderBottom
    {
        get => _showBorderBottom;
        set
        {
            if (_showBorderBottom == value) return;
            _borderBottom?.BeginAnimation(OpacityProperty,
                value
                    ? AnimationHelper.CreateAnimation(1, 100)
                    : AnimationHelper.CreateAnimation(0, 400));
            _showBorderBottom = value;
        }
    }

    /// <summary>旋转 90°/270° 时宽高互换。</summary>
    private bool IsOblique => (_quarterTurns & 1) == 1;

    /// <summary>旋转后（未缩放）的外接框尺寸。</summary>
    private double RotatedWidth => IsOblique ? _oriHeight : _oriWidth;
    private double RotatedHeight => IsOblique ? _oriWidth : _oriHeight;

    /// <summary>当前显示尺寸（旋转后、缩放后）。</summary>
    private double DisplayWidth => RotatedWidth * _scale;
    private double DisplayHeight => RotatedHeight * _scale;

    /// <summary>可视区域尺寸：模板面板优先，没有就用控件自身。</summary>
    private Size ViewportSize
    {
        get
        {
            if (_panelMain is { ActualWidth: > 0, ActualHeight: > 0 })
                return new Size(_panelMain.ActualWidth, _panelMain.ActualHeight);
            return new Size(ActualWidth, ActualHeight);
        }
    }

    private Point ViewportCenter
    {
        get
        {
            var size = ViewportSize;
            return new Point(size.Width / 2, size.Height / 2);
        }
    }

    /// <summary>完整显示在可视区域内的缩放（只缩小不放大）。</summary>
    private double FitScale
    {
        get
        {
            var size = ViewportSize;
            if (size.Width <= 0 || size.Height <= 0 || RotatedWidth <= 0 || RotatedHeight <= 0) return 1;
            return Math.Min(1, Math.Min(size.Width / RotatedWidth, size.Height / RotatedHeight));
        }
    }

    /// <summary>最小缩放：适应窗口的一半，避免缩成一个点。</summary>
    private double MinScale => Math.Max(1e-4, FitScale / 2);

    #endregion

    #region Constructor

    public ImageViewer()
    {
        CommandBindings.Add(new CommandBinding(ControlCommands.Save, ButtonSave_OnClick));
        CommandBindings.Add(new CommandBinding(ControlCommands.Open, ButtonOpen_OnClick));
        CommandBindings.Add(new CommandBinding(ControlCommands.Restore, ButtonActual_OnClick));
        CommandBindings.Add(new CommandBinding(ControlCommands.Reduce, ButtonReduce_OnClick));
        CommandBindings.Add(new CommandBinding(ControlCommands.Enlarge, ButtonEnlarge_OnClick));
        CommandBindings.Add(new CommandBinding(ControlCommands.RotateLeft, ButtonRotateLeft_OnClick));
        CommandBindings.Add(new CommandBinding(ControlCommands.RotateRight, ButtonRotateRight_OnClick));
        CommandBindings.Add(new CommandBinding(ControlCommands.MouseMove, ImageMain_OnMouseDown));
        OnMoveGestureChanged(MoveGesture);

        Loaded += (s, e) =>
        {
            _isLoaded = true;
            Init();
        };
    }

    public ImageViewer(Uri uri) : this() => Uri = uri;

    public ImageViewer(string path) : this(new Uri(path)) { }

    #endregion

    public override void OnApplyTemplate()
    {
        if (_canvasSmallImg != null)
        {
            _canvasSmallImg.MouseLeftButtonDown -= CanvasSmallImg_OnMouseLeftButtonDown;
            _canvasSmallImg.MouseLeftButtonUp -= CanvasSmallImg_OnMouseLeftButtonUp;
            _canvasSmallImg.MouseMove -= CanvasSmallImg_OnMouseMove;
        }
        if (_panelMain != null)
            _panelMain.SizeChanged -= PanelMain_OnSizeChanged;

        base.OnApplyTemplate();

        _panelMain = GetTemplateChild(ElementPanelMain) as Panel;
        _canvasSmallImg = GetTemplateChild(ElementCanvasSmallImg) as Canvas;
        _borderMove = GetTemplateChild(ElementBorderMove) as Border;
        _imageMain = GetTemplateChild(ElementImageMain) as Image;
        _borderBottom = GetTemplateChild(ElementBorderBottom) as Border;

        if (_imageMain != null)
        {
            // 元素按原图尺寸摆在左上角（模板里外包 Canvas），显示位置/大小/角度全由视图矩阵决定
            _imageMain.Stretch = Stretch.Fill;
            _imageMain.RenderTransformOrigin = new Point(0, 0);
            _imageMain.RenderTransform = _viewTransform;
            _imageMain.LayoutTransform = Transform.Identity;
        }

        if (_canvasSmallImg != null)
        {
            _canvasSmallImg.MouseLeftButtonDown += CanvasSmallImg_OnMouseLeftButtonDown;
            _canvasSmallImg.MouseLeftButtonUp += CanvasSmallImg_OnMouseLeftButtonUp;
            _canvasSmallImg.MouseMove += CanvasSmallImg_OnMouseMove;
        }
        if (_panelMain != null)
            _panelMain.SizeChanged += PanelMain_OnSizeChanged;

        Init();
    }

    #region 图片载入

    private static void OnImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ImageViewer)d).Init();

    private static void OnUriChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ImageViewer)d).LoadUri((Uri?)e.NewValue);

    private static void OnDecodeMaxSideChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var viewer = (ImageViewer)d;
        if (viewer.Uri != null) viewer.LoadUri(viewer.Uri);
    }

    /// <summary>按 <see cref="Uri"/> 载入：大图模式且是本地文件时后台降采样解码，否则沿用旧的同步解码。</summary>
    private void LoadUri(Uri? uri)
    {
        var request = new object();
        _loadRequest = request;
        IsDecoding = false;

        if (uri == null)
        {
            SetLoadedImage(null, null);
            return;
        }

        string? localPath = uri.IsAbsoluteUri && uri.IsFile ? uri.LocalPath : null;
        int maxSide = DecodeMaxSide;

        if (maxSide > 0 && localPath != null)
        {
            if (!File.Exists(localPath))
            {
                SetLoadedImage(null, null);
                return;
            }

            if (ImageDecodeService.TryGetCached(localPath, maxSide) is { } cached)
            {
                SetLoadedImage(cached, localPath);
                return;
            }

            // 先清掉旧图：别让上一张顶着新路径显示几秒
            SetLoadedImage(null, null);
            IsDecoding = true;
            _ = LoadDecodedAsync(localPath, maxSide, request);
            return;
        }

        // 旧行为：UI 线程同步解码
        _decodedFrame = null;
        ImageSource = TryGetBitmapFrame(uri)!;
        if (ImageSource is not null && uri.IsAbsoluteUri)
        {
            ImgPath = localPath ?? uri.AbsolutePath;
            ImgSize = localPath != null && File.Exists(localPath) ? new FileInfo(localPath).Length : 0;
        }
        else
        {
            ImgPath = string.Empty;
            ImgSize = 0;
        }
    }

    private async System.Threading.Tasks.Task LoadDecodedAsync(string path, int maxSide, object request)
    {
        var decoded = await ImageDecodeService.DecodeAsync(path, maxSide,
            async () => await Dispatcher.InvokeAsync(() => _loadRequest != request));

        await Dispatcher.InvokeAsync(() =>
        {
            if (_loadRequest != request) return;
            IsDecoding = false;
            SetLoadedImage(decoded, decoded != null ? path : null);
        });
    }

    /// <summary>大图模式下设置（或清空）当前图片。</summary>
    private void SetLoadedImage(ImageDecodeService.Decoded? decoded, string? path)
    {
        if (decoded != null)
        {
            _decodedFrame = decoded.Frame;
            _decodedOriWidth = decoded.OriginalWidth;
            _decodedOriHeight = decoded.OriginalHeight;
        }
        else
        {
            _decodedFrame = null;
        }

        ImageSource = decoded?.Frame!;
        ImgPath = path ?? string.Empty;
        try { ImgSize = path != null ? new FileInfo(path).Length : 0; }
        catch { ImgSize = 0; }
    }

    /// <summary>当前显示的是降采样后的图（"保存"要改为复制原图）。</summary>
    private bool IsDownsampled =>
        _decodedFrame != null && ReferenceEquals(ImageSource, _decodedFrame)
        && (_decodedFrame.PixelWidth < _decodedOriWidth || _decodedFrame.PixelHeight < _decodedOriHeight);

    private static BitmapFrame? TryGetBitmapFrame(Uri source)
    {
        try { return BitmapFrame.Create(source); }
        catch { return null; }
    }

    /// <summary>图片变了：按原图尺寸摆放元素、重建导航小窗、适应窗口。</summary>
    private void Init()
    {
        StopDownloadWatch();

        if (ImageSource == null)
        {
            _hasImage = false;
            if (_imageMain != null) { _imageMain.Width = 0; _imageMain.Height = 0; }
            if (_canvasSmallImg != null) _canvasSmallImg.Background = null;
            ShowSmallImgInternal = false;
            ImageWidth = ImageHeight = 0;
            return;
        }

        if (!_isLoaded) return;

        if (ImageSource.IsDownloading)
        {
            _dispatcher = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(1) };
            _dispatcher.Tick += Dispatcher_Tick;
            _dispatcher.Start();
            return;
        }

        bool fromDecoder = _decodedFrame != null && ReferenceEquals(ImageSource, _decodedFrame);
        _oriWidth = fromDecoder ? _decodedOriWidth : ImageSource.PixelWidth;
        _oriHeight = fromDecoder ? _decodedOriHeight : ImageSource.PixelHeight;

        if (_oriWidth < 0.001 || _oriHeight < 0.001)
        {
            _hasImage = false;
            return;
        }

        if (_imageMain != null)
        {
            _imageMain.Width = _oriWidth;
            _imageMain.Height = _oriHeight;
        }

        _hasImage = true;
        InitMiniMap();
        FitToView();
    }

    private void Dispatcher_Tick(object? sender, EventArgs e)
    {
        if (ImageSource == null || !_isLoaded || !ImageSource.IsDownloading)
        {
            StopDownloadWatch();
            if (ImageSource != null && _isLoaded) Init();
        }
    }

    private void StopDownloadWatch()
    {
        if (_dispatcher == null) return;
        _dispatcher.Stop();
        _dispatcher.Tick -= Dispatcher_Tick;
        _dispatcher = null;
    }

    #endregion

    #region 视图变换

    /// <summary>适应窗口（只缩小不放大）并居中。</summary>
    private void FitToView()
    {
        if (!_hasImage) return;
        _isFitted = true;
        _scale = FitScale;
        var size = ViewportSize;
        _offset = new Vector((size.Width - DisplayWidth) / 2, (size.Height - DisplayHeight) / 2);
        ApplyView();
    }

    /// <summary>以面板坐标 <paramref name="anchor"/> 为不动点缩放到 <paramref name="scale"/>。</summary>
    private void ZoomAt(double scale, Point anchor)
    {
        if (!_hasImage) return;
        scale = Math.Max(MinScale, Math.Min(MaxScale, scale));
        if (Math.Abs(scale - _scale) < 1e-9) return;

        var a = new Vector(anchor.X, anchor.Y);
        _offset = a - (a - _offset) * (scale / _scale);
        _scale = scale;
        _isFitted = false;
        ApplyView();
    }

    /// <summary>
    /// 把当前缩放/平移/旋转合成矩阵应用到图片上：先把平移限制在合法范围（比视口小就居中，比视口大不露边），
    /// 再同步对外属性与导航小窗。只改矩阵，不触发布局。
    /// </summary>
    private void ApplyView()
    {
        var size = ViewportSize;
        double dw = DisplayWidth, dh = DisplayHeight;
        double x = dw <= size.Width ? (size.Width - dw) / 2 : Math.Max(size.Width - dw, Math.Min(0, _offset.X));
        double y = dh <= size.Height ? (size.Height - dh) / 2 : Math.Max(size.Height - dh, Math.Min(0, _offset.Y));
        _offset = new Vector(x, y);

        var m = Matrix.Identity;
        m.Translate(-_oriWidth / 2, -_oriHeight / 2);
        m.Rotate(_quarterTurns * 90);
        m.Translate(RotatedWidth / 2, RotatedHeight / 2);
        m.Scale(_scale, _scale);
        m.Translate(_offset.X, _offset.Y);
        _viewTransform.Matrix = m;

        _syncingProperties = true;
        try
        {
            ImageScale = _scale;
            ImageWidth = dw;
            ImageHeight = dh;
            ImageMargin = new Thickness(_offset.X, _offset.Y, 0, 0);
        }
        finally
        {
            _syncingProperties = false;
        }

        UpdateMiniMapViewport();
    }

    private void SetQuarterTurns(int turns)
    {
        _quarterTurns = ((turns % 4) + 4) % 4;
        _syncingProperties = true;
        try { ImageRotate = _quarterTurns * 90; }
        finally { _syncingProperties = false; }

        if (!_hasImage) return;
        InitMiniMap();
        FitToView();
    }

    private static void OnImageScaleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ImageViewer iv || e.NewValue is not double v) return;
        iv.ScaleStr = $"{v * 100:#0}%";
        if (!iv._syncingProperties) iv.ZoomAt(v, iv.ViewportCenter);
    }

    private static void OnImageRotateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ImageViewer iv || e.NewValue is not double v || iv._syncingProperties) return;
        iv.SetQuarterTurns((int)Math.Round(v / 90));
    }

    private void PanelMain_OnSizeChanged(object sender, SizeChangedEventArgs e) => OnViewportResized();

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        if (_panelMain == null) OnViewportResized();
    }

    /// <summary>视口尺寸变了：还在"适应窗口"状态就重新适应（首次布局、切页签时尺寸常从 0 变过来），否则只修正位置。</summary>
    private void OnViewportResized()
    {
        if (!_hasImage) return;
        if (_isFitted) FitToView();
        else ApplyView();
    }

    #endregion

    #region 导航小窗

    /// <summary>导航小窗按旋转后的长宽比定尺寸，背景直接引用同一张位图（不再用 VisualBrush 重画主图）。</summary>
    private void InitMiniMap()
    {
        if (_canvasSmallImg == null || !_hasImage || ImageSource == null) return;

        double maxW = double.IsInfinity(_canvasSmallImg.MaxWidth) ? 250 : _canvasSmallImg.MaxWidth;
        double maxH = double.IsInfinity(_canvasSmallImg.MaxHeight) ? 160 : _canvasSmallImg.MaxHeight;
        double k = Math.Min(maxW / RotatedWidth, maxH / RotatedHeight);
        _canvasSmallImg.Width = RotatedWidth * k;
        _canvasSmallImg.Height = RotatedHeight * k;

        var drawing = new DrawingGroup();
        drawing.Children.Add(new ImageDrawing(ImageSource, new Rect(0, 0, _oriWidth, _oriHeight)));
        drawing.Transform = new RotateTransform(_quarterTurns * 90, _oriWidth / 2, _oriHeight / 2);
        var brush = new DrawingBrush(drawing) { Stretch = Stretch.Fill };
        RenderOptions.SetCachingHint(brush, CachingHint.Cache);
        if (brush.CanFreeze) brush.Freeze();
        _canvasSmallImg.Background = brush;
    }

    /// <summary>按当前视图更新导航小窗里的可视框；图片整张都在视口内时隐藏小窗。</summary>
    private void UpdateMiniMapViewport()
    {
        var size = ViewportSize;
        double dw = DisplayWidth, dh = DisplayHeight;
        bool canMove = _hasImage && (dw > size.Width + 0.5 || dh > size.Height + 0.5);
        ShowSmallImgInternal = canMove;
        if (!canMove || _canvasSmallImg == null || _borderMove == null) return;

        double cw = _canvasSmallImg.Width, ch = _canvasSmallImg.Height;
        if (double.IsNaN(cw) || double.IsNaN(ch) || cw <= 0 || ch <= 0) return;

        _borderMove.Width = Math.Min(1, size.Width / dw) * cw;
        _borderMove.Height = Math.Min(1, size.Height / dh) * ch;
        double left = Math.Max(0, Math.Min(cw - _borderMove.Width, -_offset.X / dw * cw));
        double top = Math.Max(0, Math.Min(ch - _borderMove.Height, -_offset.Y / dh * ch));
        _borderMove.Margin = new Thickness(left, top, 0, 0);
    }

    private void CanvasSmallImg_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_canvasSmallImg == null || _borderMove == null) return;
        _miniStartPoint = e.GetPosition(_canvasSmallImg);
        _miniStartMargin = _borderMove.Margin;
        _isMiniDragging = true;
        _canvasSmallImg.CaptureMouse();
        e.Handled = true;
    }

    private void CanvasSmallImg_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isMiniDragging = false;
        _canvasSmallImg?.ReleaseMouseCapture();
    }

    private void CanvasSmallImg_OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isMiniDragging || _canvasSmallImg == null || _borderMove == null) return;
        if (e.LeftButton == MouseButtonState.Released)
        {
            _isMiniDragging = false;
            _canvasSmallImg.ReleaseMouseCapture();
            return;
        }

        var p = e.GetPosition(_canvasSmallImg);
        double cw = _canvasSmallImg.Width, ch = _canvasSmallImg.Height;
        double left = _miniStartMargin.Left + (p.X - _miniStartPoint.X);
        double top = _miniStartMargin.Top + (p.Y - _miniStartPoint.Y);
        _offset = new Vector(-left / cw * DisplayWidth, -top / ch * DisplayHeight);
        ApplyView();
    }

    #endregion

    #region 鼠标交互

    private MouseButtonState GetMouseButtonState() => MoveGesture.MouseAction switch
    {
        MouseAction.LeftClick => Mouse.LeftButton,
        MouseAction.RightClick => Mouse.RightButton,
        MouseAction.MiddleClick => Mouse.MiddleButton,
        _ => Mouse.LeftButton
    };

    private void ImageMain_OnMouseDown(object sender, ExecutedRoutedEventArgs e)
    {
        if (!_hasImage || _panelMain == null) return;
        _dragStartPoint = Mouse.GetPosition(_panelMain);
        _dragStartOffset = _offset;
        _isDragging = true;
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var p = _panelMain != null ? e.GetPosition(_panelMain) : e.GetPosition(this);
        ShowCloseButton = p.Y < 200;
        ShowBorderBottom = p.Y > ActualHeight - 200;

        if (!_isDragging) return;
        if (GetMouseButtonState() == MouseButtonState.Released)
        {
            EndDrag();
            return;
        }

        _offset = _dragStartOffset + (p - _dragStartPoint);
        _isFitted = false;
        ApplyView();
    }

    protected override void OnPreviewMouseUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseUp(e);
        EndDrag();
    }

    private void EndDrag()
    {
        if (!_isDragging) return;
        _isDragging = false;
        if (IsMouseCaptured) ReleaseMouseCapture();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        ShowBorderBottom = false;
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        e.Handled = true;
        if (!_hasImage || GetMouseButtonState() == MouseButtonState.Pressed) return;
        var anchor = _panelMain != null ? e.GetPosition(_panelMain) : e.GetPosition(this);
        ZoomAt(e.Delta > 0 ? _scale * ZoomStep : _scale / ZoomStep, anchor);
    }

    #endregion

    #region 工具栏

    private void ButtonActual_OnClick(object sender, RoutedEventArgs e) => ZoomAt(1, ViewportCenter);
    private void ButtonReduce_OnClick(object sender, RoutedEventArgs e) => ZoomAt(_scale / ZoomStep, ViewportCenter);
    private void ButtonEnlarge_OnClick(object sender, RoutedEventArgs e) => ZoomAt(_scale * ZoomStep, ViewportCenter);
    private void ButtonRotateLeft_OnClick(object sender, RoutedEventArgs e) => SetQuarterTurns(_quarterTurns - 1);
    private void ButtonRotateRight_OnClick(object sender, RoutedEventArgs e) => SetQuarterTurns(_quarterTurns + 1);

    /// <summary>
    /// 保存：大图模式下显示的是降采样图，直接复制原图文件（保持原格式）；否则把当前位图存成 PNG。
    /// </summary>
    private void ButtonSave_OnClick(object sender, RoutedEventArgs e)
    {
        if (ImageSource == null) return;

        if (IsDownsampled && File.Exists(ImgPath))
        {
            string ext = Path.GetExtension(ImgPath);
            string format = LanguageManager.GetString("Lang.ImageFileFilter", "{0} 图像|*{1}");
            SaveFileDialog.Filter = string.Format(format, ext.TrimStart('.').ToUpperInvariant(), ext);
            SaveFileDialog.FileName = Path.GetFileName(ImgPath);
            if (SaveFileDialog.ShowDialog() == true)
                File.Copy(ImgPath, SaveFileDialog.FileName, overwrite: true);
            return;
        }

        SaveFileDialog.Filter = LanguageManager.GetString("Lang.PngImageFilter", "PNG 图像|*.png");
        SaveFileDialog.FileName = $"{DateTime.Now:yyyy-M-d-H-m-s-fff}";
        if (SaveFileDialog.ShowDialog() == true)
        {
            using var fs = new FileStream(SaveFileDialog.FileName, FileMode.Create, FileAccess.Write);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(ImageSource));
            encoder.Save(fs);
        }
    }

    private void ButtonOpen_OnClick(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(ImgPath) && File.Exists(ImgPath))
        {
            try { Process.Start(new ProcessStartInfo(ImgPath) { UseShellExecute = true }); }
            catch { /* ignore */ }
        }
    }

    #endregion

    private static void OnMoveGestureChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ImageViewer)d).OnMoveGestureChanged((MouseGesture)e.NewValue);

    private void OnMoveGestureChanged(MouseGesture newValue)
    {
        if (_mouseMoveBinding != null) InputBindings.Remove(_mouseMoveBinding);
        // 默认手势是静态的，MouseBinding 会订阅它的事件；用副本，否则每个 ImageViewer 都不会被回收
        _mouseMoveBinding = new MouseBinding(ControlCommands.MouseMove, new MouseGesture(newValue.MouseAction, newValue.Modifiers));
        InputBindings.Add(_mouseMoveBinding);
    }
}

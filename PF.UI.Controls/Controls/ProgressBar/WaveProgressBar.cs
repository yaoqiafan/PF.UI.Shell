using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PF.UI.Shared.Data;
using PF.UI.Shared.Drawing;


namespace PF.UI.Controls;

/// <summary>
///     波浪进度条
/// </summary>
[TemplatePart(Name = ElementWave, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ElementClip, Type = typeof(FrameworkElement))]
public class WaveProgressBar : RangeBase
{
    private const string ElementWave = "PART_Wave";

    private const string ElementClip = "PART_Clip";

    private FrameworkElement _waveElement;

    private const double TranslateTransformMinY = -20;

    private double _translateTransformYRange;


    static WaveProgressBar()
    {
        FocusableProperty.OverrideMetadata(typeof(WaveProgressBar), new FrameworkPropertyMetadata(ValueBoxes.FalseBox));
        MaximumProperty.OverrideMetadata(typeof(WaveProgressBar), new FrameworkPropertyMetadata(ValueBoxes.Double100Box));
    }

    protected override void OnMinimumChanged(double oldMinimum, double newMinimum) => UpdateWave(Value);

    protected override void OnMaximumChanged(double oldMaximum, double newMaximum) => UpdateWave(Value);

    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        UpdateWave(newValue);
    }

    private void UpdateWave(double value)
    {
        var range = Maximum - Minimum;
        if (_waveElement == null || MathHelper.IsVerySmall(range)) return;

        // 每次从元素上取：波浪动画启动时若变换被冻结会被克隆替换，缓存的旧实例改了也不生效
        var translateTransform = GetWaveTranslateTransform();
        if (translateTransform == null) return;

        var scale = 1 - (value - Minimum) / range;
        var y = _translateTransformYRange * scale + TranslateTransformMinY;
        translateTransform.Y = y;
    }

    /// <summary>
    ///     取波浪的位移变换，保证可写。模板里声明的变换是冻结的：以前波浪动画总会在模板应用时启动，
    ///     启动时 WPF 把它换成可写的副本；动画关闭（AnimationAssist，含远程桌面）时不启动，冻结的那份直接写会抛异常，
    ///     所以这里遇到冻结的就换成副本。只有动画没启动时才会是冻结的，换掉不影响正在运行的动画。
    /// </summary>
    private TranslateTransform? GetWaveTranslateTransform()
    {
        if (_waveElement.RenderTransform is not TransformGroup { Children.Count: > 0 } group
            || group.Children[0] is not TranslateTransform translate)
        {
            return null;
        }

        if (!translate.IsFrozen)
        {
            return translate;
        }

        var writable = group.CloneCurrentValue();
        _waveElement.RenderTransform = writable;
        return writable.Children[0] as TranslateTransform;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _waveElement = GetTemplateChild(ElementWave) as FrameworkElement;
        var clipElement = GetTemplateChild(ElementClip) as FrameworkElement;

        if (_waveElement != null && clipElement != null)
        {
            var clipElementHeight = clipElement.Height;
            _translateTransformYRange = clipElementHeight - TranslateTransformMinY;

            // 模板里已声明 TransformGroup（波浪动画在模板应用时就会启动，早于这里），
            // 只有自定义模板没写时才补一个；不能整体替换，否则正在运行的动画失去目标
            if (GetWaveTranslateTransform() == null)
            {
                _waveElement.RenderTransform = new TransformGroup
                {
                    Children = { new TranslateTransform { Y = clipElementHeight } }
                };
            }

            UpdateWave(Value);
        }
    }

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(WaveProgressBar), new PropertyMetadata(default(string)));

    public string Text
    {
        get => (string) GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public static readonly DependencyProperty ShowTextProperty = DependencyProperty.Register(
        nameof(ShowText), typeof(bool), typeof(WaveProgressBar), new PropertyMetadata(ValueBoxes.TrueBox));

    public bool ShowText
    {
        get => (bool) GetValue(ShowTextProperty);
        set => SetValue(ShowTextProperty, ValueBoxes.BooleanBox(value));
    }

    public static readonly DependencyProperty WaveFillProperty = DependencyProperty.Register(
        nameof(WaveFill), typeof(Brush), typeof(WaveProgressBar), new PropertyMetadata(default(Brush)));

    public Brush WaveFill
    {
        get => (Brush) GetValue(WaveFillProperty);
        set => SetValue(WaveFillProperty, value);
    }

    public static readonly DependencyProperty WaveThicknessProperty = DependencyProperty.Register(
        nameof(WaveThickness), typeof(double), typeof(WaveProgressBar), new PropertyMetadata(ValueBoxes.Double0Box));

    public double WaveThickness
    {
        get => (double) GetValue(WaveThicknessProperty);
        set => SetValue(WaveThicknessProperty, value);
    }

    public static readonly DependencyProperty WaveStrokeProperty = DependencyProperty.Register(
        nameof(WaveStroke), typeof(Brush), typeof(WaveProgressBar), new PropertyMetadata(default(Brush)));

    public Brush WaveStroke
    {
        get => (Brush) GetValue(WaveStrokeProperty);
        set => SetValue(WaveStrokeProperty, value);
    }
}

using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PF.UI.Controls;
using PF.UI.Shared.Tools;

namespace PF.UI.Resources
{
    /// <summary>
    /// 启动屏动效（3.0）。五项各有开关，默认全开；Windows 关闭“动画效果”时全部不播放，直接显示最终画面。
    /// 动画只改透明度、位移、缩放，不触发重新布局；加载代码长时间占住 UI 线程时动画会停住，但不影响结果。
    /// </summary>
    public partial class Splash
    {
        #region 开关

        /// <summary>EnableEntranceAnimationProperty</summary>
        public static readonly DependencyProperty EnableEntranceAnimationProperty = DependencyProperty.Register(
            nameof(EnableEntranceAnimation), typeof(bool), typeof(Splash), new PropertyMetadata(true));

        /// <summary>
        /// 入场编排：窗口第一帧画出后，卡片从 94% 放大并淡入，LOGO、欢迎语、副标题、版本号依次上浮淡入，最后状态栏淡入，共约 1.6 秒。默认开。
        /// 在窗口显示时读取，显示后再改无效。
        /// </summary>
        public bool EnableEntranceAnimation
        {
            get => (bool)GetValue(EnableEntranceAnimationProperty);
            set => SetValue(EnableEntranceAnimationProperty, value);
        }

        /// <summary>EnableLogoShineProperty</summary>
        public static readonly DependencyProperty EnableLogoShineProperty = DependencyProperty.Register(
            nameof(EnableLogoShine), typeof(bool), typeof(Splash),
            new PropertyMetadata(true, (d, _) => ((Splash)d).UpdateLoopEffects()));

        /// <summary>LOGO 扫光：一道斜向高光每 3.5 秒扫过 LOGO 一次，只落在 LOGO 形状上（自定义 LogoSource 也一样）。默认开，可随时切换。</summary>
        public bool EnableLogoShine
        {
            get => (bool)GetValue(EnableLogoShineProperty);
            set => SetValue(EnableLogoShineProperty, value);
        }

        /// <summary>EnableAmbientGlowProperty</summary>
        public static readonly DependencyProperty EnableAmbientGlowProperty = DependencyProperty.Register(
            nameof(EnableAmbientGlow), typeof(bool), typeof(Splash),
            new PropertyMetadata(true, (d, _) => ((Splash)d).UpdateLoopEffects()));

        /// <summary>
        /// 背景流光：内容区两团很淡的主色光斑缓慢漂移。默认开，可随时切换；软件渲染（远程桌面、无显卡加速）时不显示。
        /// </summary>
        public bool EnableAmbientGlow
        {
            get => (bool)GetValue(EnableAmbientGlowProperty);
            set => SetValue(EnableAmbientGlowProperty, value);
        }

        /// <summary>EnableStatusTransitionProperty</summary>
        public static readonly DependencyProperty EnableStatusTransitionProperty = DependencyProperty.Register(
            nameof(EnableStatusTransition), typeof(bool), typeof(Splash), new PropertyMetadata(true));

        /// <summary>状态过渡：状态文字更换时新旧两行交叉淡入淡出（只有 6 px 的轻微位移）；进度变化时波浪进度平滑过渡。默认开。</summary>
        public bool EnableStatusTransition
        {
            get => (bool)GetValue(EnableStatusTransitionProperty);
            set => SetValue(EnableStatusTransitionProperty, value);
        }

        /// <summary>EnableExitAnimationProperty</summary>
        public static readonly DependencyProperty EnableExitAnimationProperty = DependencyProperty.Register(
            nameof(EnableExitAnimation), typeof(bool), typeof(Splash), new PropertyMetadata(true));

        /// <summary>
        /// 退场：加载完成后内容淡出并略微缩小（约 0.3 秒）再关闭。自绘卡片模式整个窗口一起淡出；
        /// 系统窗口模式之后还有系统自己的关闭动画。默认开。
        /// </summary>
        public bool EnableExitAnimation
        {
            get => (bool)GetValue(EnableExitAnimationProperty);
            set => SetValue(EnableExitAnimationProperty, value);
        }

        #endregion

        private static IEasingFunction EaseOut => new CubicEase { EasingMode = EasingMode.EaseOut };

        private static IEasingFunction EaseIn => new CubicEase { EasingMode = EasingMode.EaseIn };

        private static bool Animated => AnimationHelper.IsAnimationEnabled;

        private bool _effectsStarted;

        /// <summary>
        /// 窗口 Loaded 时调用。入场要等第一帧真正画到屏幕上（ContentRendered）再播：
        /// 窗口刚创建时首帧要加载字体、壁纸等，常常晚几百毫秒，在 Loaded 时就开始播的话这段被吞掉，看到的已经是结尾。
        /// </summary>
        private void StartEffects()
        {
            _effectsStarted = true;
            UpdateLogoShineMask();
            StartScanBar();

            if (Animated && EnableEntranceAnimation)
            {
                PrepareEntrance();
                ContentRendered += OnFirstRendered;
                return;
            }

            UpdateLoopEffects();
        }

        private void OnFirstRendered(object? sender, EventArgs e)
        {
            ContentRendered -= OnFirstRendered;
            PlayEntrance();
            UpdateLoopEffects();
        }

        /// <summary>
        /// 进度扫描条（原有效果，不属于五项动效、没有单独开关）：走 RenderTransform，不触发逐帧布局。
        /// 系统关闭动画（含远程桌面）时不播放，扫描条停在左侧外面（不显示）。
        /// </summary>
        private void StartScanBar()
        {
            if (!Animated)
            {
                return;
            }

            ScanBarTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-220, 820, TimeSpan.FromSeconds(1.8))
            {
                BeginTime = TimeSpan.FromSeconds(0.3),
                RepeatBehavior = RepeatBehavior.Forever
            });
        }

        #region 1. 入场编排

        private static readonly FrameworkElement[] NoElements = Array.Empty<FrameworkElement>();

        private FrameworkElement[] EntranceItems => LogoHost == null
            ? NoElements
            : new FrameworkElement[] { LogoHost, WelcomeBlock, WelcomeSmallBlock, VersionBadge };

        /// <summary>入场各元素的起始位置（卡片 94%，内容下移 20 px），全部先藏起来，等首帧画出再动。</summary>
        private void PrepareEntrance()
        {
            RootLayer.RenderTransform = new ScaleTransform(0.94, 0.94);
            RootLayer.Opacity = 0;
            foreach (var item in EntranceItems)
            {
                item.RenderTransform = new TranslateTransform(0, 20);
                item.Opacity = 0;
            }

            StatusContent.Opacity = 0;
        }

        private void PlayEntrance()
        {
            const int start = 120;
            var scale = (ScaleTransform)RootLayer.RenderTransform;
            Animate(RootLayer, OpacityProperty, 0, 1, 600, start, EaseOut);
            Animate(scale, ScaleTransform.ScaleXProperty, 0.94, 1, 750, start, EaseOut);
            Animate(scale, ScaleTransform.ScaleYProperty, 0.94, 1, 750, start, EaseOut);

            // 内容依次上浮淡入：每项间隔 150 ms，单项 0.7 秒
            var items = EntranceItems;
            for (var i = 0; i < items.Length; i++)
            {
                var delay = start + 300 + i * 150;
                Animate(items[i], OpacityProperty, 0, 1, 600, delay, EaseOut);
                Animate((TranslateTransform)items[i].RenderTransform, TranslateTransform.YProperty, 20, 0, 700, delay, EaseOut);
            }

            Animate(StatusContent, OpacityProperty, 0, 1, 500, start + 300 + items.Length * 150, EaseOut);
        }

        /// <summary>入场总时长（扫光等入场结束后再开始）。</summary>
        private const int EntranceDurationMs = 1600;

        #endregion

        #region 2 / 3. 循环动效：LOGO 扫光、背景流光

        private void UpdateLoopEffects()
        {
            if (!_effectsStarted)
            {
                return;
            }

            // LOGO 扫光：每 3.5 秒一次，第一次等入场结束
            var shine = Animated && EnableLogoShine;
            LogoShine.Visibility = shine ? Visibility.Visible : Visibility.Collapsed;
            if (shine)
            {
                var sweep = new DoubleAnimationUsingKeyFrames
                {
                    BeginTime = TimeSpan.FromMilliseconds(EnableEntranceAnimation ? EntranceDurationMs : 300),
                    Duration = TimeSpan.FromSeconds(3.5),
                    RepeatBehavior = RepeatBehavior.Forever
                };
                sweep.KeyFrames.Add(new DiscreteDoubleKeyFrame(-1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                sweep.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1100)), new SineEase { EasingMode = EasingMode.EaseInOut }));
                sweep.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3.5))));
                LogoShineTransform.BeginAnimation(TranslateTransform.XProperty, sweep);
            }
            else
            {
                LogoShineTransform.BeginAnimation(TranslateTransform.XProperty, null);
            }

            // 背景流光：两团光斑各自往返漂移，周期不同，看起来不重复
            var glow = Animated && EnableAmbientGlow && WindowMaterial.IsHardwareRendering;
            AmbientGlowLayer.Visibility = glow ? Visibility.Visible : Visibility.Collapsed;
            Drift(GlowA, glow, 120, 70, 11);
            Drift(GlowB, glow, -150, -60, 14);
        }

        private static void Drift(UIElement element, bool enabled, double dx, double dy, double seconds)
        {
            if (element.RenderTransform is not TranslateTransform move)
            {
                return;
            }

            if (!enabled)
            {
                move.BeginAnimation(TranslateTransform.XProperty, null);
                move.BeginAnimation(TranslateTransform.YProperty, null);
                return;
            }

            DoubleAnimation Leg(double to, double duration) => new(0, to, TimeSpan.FromSeconds(duration))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };

            move.BeginAnimation(TranslateTransform.XProperty, Leg(dx, seconds));
            move.BeginAnimation(TranslateTransform.YProperty, Leg(dy, seconds * 0.73));
        }

        /// <summary>扫光的遮罩跟着实际显示的 LOGO（含暗色主题的亮绿版本、自定义 LogoSource）。</summary>
        private void UpdateLogoShineMask()
        {
            if (LogoShineMask != null)
            {
                LogoShineMask.ImageSource = LogoImage?.Source;
            }
        }

        #endregion

        #region 4. 状态过渡

        /// <summary>状态文字连续快速更换时，只让最后一次的旧行收起。</summary>
        private int _statusGeneration;

        /// <summary>
        /// 交叉淡入淡出：旧的一行原地淡出、只上移 6 px；新的一行稍晚一点（120 ms）淡入、从下方 6 px 升到原位。
        /// 两行有一小段同时半透明，读起来是“换了一句”，不是“跳了一下”。
        /// </summary>
        private void OnMessageinfoChanged(string? oldText)
        {
            if (!IsLoaded || !Animated || !EnableStatusTransition || showInfo == null)
            {
                return;
            }

            var generation = ++_statusGeneration;

            // 旧的一行：保留当时的文字和颜色，淡出
            if (!string.IsNullOrEmpty(oldText))
            {
                showInfoOld.Text = oldText;
                showInfoOld.Foreground = showInfo.Foreground;
                showInfoOld.Visibility = Visibility.Visible;
                Animate(showInfoOld, OpacityProperty, 1, 0, 320, 0, EaseOut, () =>
                {
                    if (generation == _statusGeneration)
                    {
                        showInfoOld.Visibility = Visibility.Collapsed;
                    }
                });
                Animate((TranslateTransform)showInfoOld.RenderTransform, TranslateTransform.YProperty, 0, -6, 360, 0, EaseOut);
            }

            // 新的一行：淡入
            if (showInfo.RenderTransform is not TranslateTransform move)
            {
                move = new TranslateTransform();
                showInfo.RenderTransform = move;
            }

            Animate(showInfo, OpacityProperty, 0, 1, 380, 120, EaseOut);
            Animate(move, TranslateTransform.YProperty, 6, 0, 420, 120, EaseOut);
        }

        private void OnProgressChanged(double newValue)
        {
            if (ProgressWave == null)
            {
                return;
            }

            if (!IsLoaded || !Animated || !EnableStatusTransition)
            {
                // 去掉动画层，回到绑定值
                ProgressWave.BeginAnimation(RangeBase.ValueProperty, null);
                return;
            }

            var animation = new DoubleAnimation(newValue, TimeSpan.FromMilliseconds(450)) { EasingFunction = EaseOut };
            ProgressWave.BeginAnimation(RangeBase.ValueProperty, animation, HandoffBehavior.SnapshotAndReplace);
        }

        #endregion

        #region 5. 退场

        /// <summary>加载完成、关闭之前调用。动画结束（或不播放）时完成；最多等 1 秒，动画卡住也照样关闭。</summary>
        private async Task PlayExitAsync()
        {
            if (!IsLoaded || !Animated || !EnableExitAnimation)
            {
                return;
            }

            // 入场还没开始（首帧都没画出来）就加载完了：不再入场，直接关
            ContentRendered -= OnFirstRendered;

            var done = new TaskCompletionSource<bool>();
            var scale = RootLayer.RenderTransform as ScaleTransform ?? new ScaleTransform(1, 1);
            RootLayer.RenderTransform = scale;

            // 自绘卡片是分层窗口，整个窗口（含投影）一起淡出；系统窗口只能淡出内容，之后由系统关闭动画收尾
            UIElement fadeTarget = AllowsTransparency ? this : RootLayer;
            Animate(fadeTarget, OpacityProperty, fadeTarget.Opacity, 0, 280, 0, EaseIn, () => done.TrySetResult(true));
            Animate(scale, ScaleTransform.ScaleXProperty, scale.ScaleX, 0.97, 280, 0, EaseIn);
            Animate(scale, ScaleTransform.ScaleYProperty, scale.ScaleY, 0.97, 280, 0, EaseIn);

            await Task.WhenAny(done.Task, Task.Delay(1000));
        }

        #endregion

        /// <summary>
        /// 播一段动画：前 delayMs 停在 from，再用 durationMs 过渡到 to，之后停在 to。
        /// 用关键帧实现延迟（BeginTime 延迟期间显示的是基础值，会闪一下终值）。
        /// completed 必须在 BeginAnimation 之前挂：开始播放时动画会被冻结，之后再挂 Completed 会抛异常。
        /// </summary>
        private static void Animate(IAnimatable target, DependencyProperty property, double from, double to,
            double durationMs, double delayMs, IEasingFunction easing, Action? completed = null)
        {
            var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
            animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            if (delayMs > 0)
            {
                animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delayMs))));
            }

            animation.KeyFrames.Add(new EasingDoubleKeyFrame(to, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delayMs + durationMs)), easing));
            if (completed != null)
            {
                animation.Completed += (_, _) => completed();
            }

            target.BeginAnimation(property, animation, HandoffBehavior.SnapshotAndReplace);
        }
    }
}

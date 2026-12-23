using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PF.UI.Diagnostics
{
    /// <summary>
    /// 演示程序的卡顿诊断日志（只在环境变量 PFUI_PERF=1 时开启，不影响平时运行）。
    /// 记录：进程内的渲染层级与窗口所在显示器、每次切页 UI 线程被占用多久、每一次超过 50 ms 的掉帧及当时在做什么。
    /// 日志写在 %TEMP%\PF.UI-perf.log。
    /// </summary>
    public static class PerfLog
    {
        private const double StallMs = 50;

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static StreamWriter? _writer;
        private static double _lastFrame = -1;
        private static string _phase = "启动";
        private static double _phaseSince;
        private static int _frames;
        private static int _stalls;
        private static double _windowStart;

        public static bool IsEnabled { get; private set; }

        public static string LogPath => Path.Combine(Path.GetTempPath(), "PF.UI-perf.log");

        public static void Start()
        {
            if (Environment.GetEnvironmentVariable("PFUI_PERF") != "1")
            {
                return;
            }

            IsEnabled = true;
            _writer = new StreamWriter(LogPath, false, new UTF8Encoding(false)) { AutoFlush = true };
            Write($"开始  渲染层级 Tier={RenderCapability.Tier >> 16}（2=完全硬件）  进程={Environment.ProcessId}");

            CompositionTarget.Rendering += OnRendering;

            // 每块按需内容的构建耗时（含第一次排版），超过 20 ms 的记下来，带上这一块的标题
            PF.UI.Controls.DeferredContent.ContentBuilt += (item, elapsed) =>
            {
                if (elapsed.TotalMilliseconds >= 20)
                {
                    Write($"    按需块 {elapsed.TotalMilliseconds:0} ms  「{TitleOf(item)}」  {_phase}");
                }
            };
            var stats = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(5) };
            stats.Tick += (_, _) => Summary();
            stats.Start();

            // 看门狗：后台线程每 20 ms 往 UI 线程投一个输入优先级的空操作，量它多久才被执行 = UI 线程被占住多久
            var dispatcher = Dispatcher.CurrentDispatcher;
            var thread = new System.Threading.Thread(() =>
            {
                while (!dispatcher.HasShutdownStarted)
                {
                    var t0 = Clock.Elapsed.TotalMilliseconds;
                    try
                    {
                        dispatcher.Invoke(() => { }, DispatcherPriority.Input);
                    }
                    catch
                    {
                        return;
                    }

                    var blocked = Clock.Elapsed.TotalMilliseconds - t0;
                    if (blocked >= StallMs)
                    {
                        Write($"  UI 线程阻塞 {blocked:0} ms   当时：{_phase}（已 {Clock.Elapsed.TotalMilliseconds - _phaseSince:0} ms）");
                    }

                    System.Threading.Thread.Sleep(20);
                }
            }) { IsBackground = true, Name = "PerfLog watchdog" };
            thread.Start();
        }

        /// <summary>主窗口显示后记录它的渲染方式（窗口级，硬件 / 软件）与所在显示器。</summary>
        public static void OnWindowShown(Window window)
        {
            if (!IsEnabled)
            {
                return;
            }

            var source = PresentationSource.FromVisual(window) as HwndSource;
            var mode = source?.CompositionTarget?.RenderMode.ToString() ?? "?";
            var dpi = VisualTreeHelper.GetDpi(window);
            Write($"主窗口  RenderMode={mode}  AllowsTransparency={window.AllowsTransparency}  DPI 缩放={dpi.DpiScaleX:0.##}  " +
                  $"位置={window.Left:0},{window.Top:0}  大小={window.ActualWidth:0}x{window.ActualHeight:0}  " +
                  $"主屏={SystemParameters.PrimaryScreenWidth:0}x{SystemParameters.PrimaryScreenHeight:0}  " +
                  $"虚拟桌面={SystemParameters.VirtualScreenWidth:0}x{SystemParameters.VirtualScreenHeight:0}");
        }

        /// <summary>切页：记录 RequestNavigate 本身占用 UI 线程的时间，以及到新页面第一次画出来的时间。</summary>
        public static void Navigate(string viewName, Action navigate)
        {
            if (!IsEnabled)
            {
                navigate();
                return;
            }

            SetPhase($"切页 {viewName}");
            var start = Clock.Elapsed.TotalMilliseconds;
            navigate();
            var built = Clock.Elapsed.TotalMilliseconds - start;
            Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
            {
                var shown = Clock.Elapsed.TotalMilliseconds - start;
                Write($"切页 {viewName}：建页面 {built:0} ms，到第一次画出 {shown:0} ms");
                SetPhase($"{viewName} 页面内");
            }), DispatcherPriority.ContextIdle);
        }

        public static void SetPhase(string phase)
        {
            _phase = phase;
            _phaseSince = Clock.Elapsed.TotalMilliseconds;
        }

        private static void OnRendering(object? sender, EventArgs e)
        {
            var now = Clock.Elapsed.TotalMilliseconds;
            if (_lastFrame >= 0)
            {
                var gap = now - _lastFrame;
                // 没东西要画时 Rendering 不触发，超过 300 ms 的间隔当作空闲，不算掉帧
                if (gap < 300)
                {
                    _frames++;
                    if (gap >= StallMs)
                    {
                        _stalls++;
                        Write($"  掉帧 {gap:0} ms（动画中两帧间隔）   当时：{_phase}（已 {now - _phaseSince:0} ms）");
                    }
                }
                else
                {
                    _windowStart += gap;
                }
            }
            else
            {
                _windowStart = now;
            }

            _lastFrame = now;
        }

        private static void Summary()
        {
            var now = Clock.Elapsed.TotalMilliseconds;
            if (_frames > 0)
            {
                var seconds = Math.Max(0.001, (now - _windowStart) / 1000);
                Write($"[5 秒统计] 有动画时平均 {_frames / seconds:0} 帧/秒，掉帧 {_stalls} 次，托管内存 {GC.GetTotalMemory(false) / 1048576} MB");
            }

            _frames = 0;
            _stalls = 0;
            _lastFrame = -1;
            _windowStart = now;
        }

        /// <summary>这一块里第一段文字（一般是章节或卡片标题），用来在日志里认出是哪一块。</summary>
        private static string TitleOf(DependencyObject root)
        {
            var queue = new System.Collections.Generic.Queue<DependencyObject>();
            queue.Enqueue(root);
            var visited = 0;
            while (queue.Count > 0 && visited++ < 400)
            {
                var node = queue.Dequeue();
                if (node is System.Windows.Controls.TextBlock { Text.Length: > 0 } text)
                {
                    return text.Text.Length > 30 ? text.Text.Substring(0, 30) : text.Text;
                }

                for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                {
                    queue.Enqueue(VisualTreeHelper.GetChild(node, i));
                }
            }

            return "?";
        }

        /// <summary>
        /// 自动巡检（PFUI_PERF_AUTO=1）：启动后每 2.5 秒切到下一个页面，把所有页面走一遍，结束时写“巡检完成”。
        /// selectNext 返回 false 表示已经走完。
        /// </summary>
        public static void StartTour(Func<int, bool> selectPage)
        {
            if (!IsEnabled || Environment.GetEnvironmentVariable("PFUI_PERF_AUTO") != "1")
            {
                return;
            }

            var index = 0;
            var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(2500) };
            timer.Tick += (_, _) =>
            {
                if (!selectPage(index++))
                {
                    timer.Stop();
                    Write("巡检完成");
                }
            };
            timer.Start();
        }

        private static readonly object WriteLock = new();

        private static void Write(string text)
        {
            lock (WriteLock)
            {
                _writer?.WriteLine($"{Clock.Elapsed.TotalSeconds,8:0.000}s  {text}");
            }
        }
    }
}

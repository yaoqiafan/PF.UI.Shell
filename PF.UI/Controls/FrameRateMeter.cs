using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PF.UI.Views.Controls
{
    /// <summary>
    ///     帧率显示：每半秒刷新一次平均帧率和这半秒里最长的一帧。
    /// </summary>
    /// <remarks>
    ///     数的是 <see cref="CompositionTarget.Rendering" />，即界面线程每秒提交多少帧。渲染线程或显卡跟不上时
    ///     提交会被拖慢，数字跟着降，但它不是显卡实际出帧数。显示期间会让 WPF 一直保持出帧，量完应关掉。
    /// </remarks>
    public class FrameRateMeter : TextBlock
    {
        private TimeSpan _last;
        private TimeSpan _windowStart;
        private int _frames;
        private double _longest;

        public FrameRateMeter()
        {
            Text = "— FPS";
            Loaded += (_, _) =>
            {
                CompositionTarget.Rendering -= OnRendering;
                CompositionTarget.Rendering += OnRendering;
            };
            Unloaded += (_, _) => CompositionTarget.Rendering -= OnRendering;
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            var now = ((RenderingEventArgs) e).RenderingTime;
            // 同一帧可能触发多次
            if (now == _last)
                return;

            if (_last != TimeSpan.Zero)
                _longest = Math.Max(_longest, (now - _last).TotalMilliseconds);
            _last = now;
            _frames++;

            var elapsed = (now - _windowStart).TotalSeconds;
            if (elapsed < 0.5)
                return;

            // 页面刚显示或停顿很久后的第一段不算
            if (elapsed < 5)
                Text = $"{_frames / elapsed:0} FPS · 最长一帧 {_longest:0} ms";
            _windowStart = now;
            _frames = 0;
            _longest = 0;
        }
    }
}

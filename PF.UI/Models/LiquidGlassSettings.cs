using System;
using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using PF.UI.Controls;

namespace PF.UI.Models
{
    /// <summary>
    ///     保存、恢复液态玻璃的全局参数。控件库自己不保存，正式程序可以照着这里写，存进自己的配置。
    /// </summary>
    internal sealed class LiquidGlassSettings
    {
        public string Motion { get; set; } = nameof(LiquidMotion.Random);
        public double Duration { get; set; } = 320;
        public double Opacity { get; set; } = 1;
        public double Refraction { get; set; } = 1;
        public double Dispersion { get; set; } = 1;
        public double Blur { get; set; } = 1;
        public double BezelWidth { get; set; } = 1;
        public double Highlight { get; set; } = 1;
        public double Shadow { get; set; } = 1;

        /// <summary>按文件恢复一次，之后参数一变就存回去。</summary>
        public static void Attach(string path)
        {
            try
            {
                if (File.Exists(path) && JsonSerializer.Deserialize<LiquidGlassSettings>(File.ReadAllText(path)) is { } saved)
                    saved.Apply();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                // 读不出来就用默认值
            }

            // 拖滑块时一秒变几十次，停下半秒再写
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                Save(path);
            };
            LiquidGlassOptions.StaticPropertyChanged += (_, _) =>
            {
                timer.Stop();
                timer.Start();
            };
        }

        private void Apply()
        {
            if (Enum.TryParse<LiquidMotion>(Motion, out var motion) && Enum.IsDefined(motion))
                LiquidGlassOptions.Motion = motion;
            LiquidGlassOptions.Duration = Duration;
            LiquidGlassOptions.Opacity = Opacity;
            LiquidGlassOptions.Refraction = Refraction;
            LiquidGlassOptions.Dispersion = Dispersion;
            LiquidGlassOptions.Blur = Blur;
            LiquidGlassOptions.BezelWidth = BezelWidth;
            LiquidGlassOptions.Highlight = Highlight;
            LiquidGlassOptions.Shadow = Shadow;
        }

        private static void Save(string path)
        {
            var settings = new LiquidGlassSettings
            {
                Motion = LiquidGlassOptions.Motion.ToString(),
                Duration = LiquidGlassOptions.Duration,
                Opacity = LiquidGlassOptions.Opacity,
                Refraction = LiquidGlassOptions.Refraction,
                Dispersion = LiquidGlassOptions.Dispersion,
                Blur = LiquidGlassOptions.Blur,
                BezelWidth = LiquidGlassOptions.BezelWidth,
                Highlight = LiquidGlassOptions.Highlight,
                Shadow = LiquidGlassOptions.Shadow
            };
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, JsonSerializer.Serialize(settings));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // 存不了不影响使用
            }
        }
    }
}

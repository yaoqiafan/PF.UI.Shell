using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Prism.Commands;
using Prism.Mvvm;

namespace PF.UI.ViewModels.Demos
{
    public class ImageViewerDemoViewModel : DemoViewModelBase
    {
        public ObservableCollection<DemoTocItem> TocItems { get; } = new()
        {
            new DemoTocItem { Anchor = "Basic",    Title = "基础用法",    Sub = "Uri / ImageSource 绑定，工具栏操作" },
            new DemoTocItem { Anchor = "NoToolBar",Title = "隐藏工具栏",  Sub = "ShowToolBar=False，仅保留缩放拖拽" },
            new DemoTocItem { Anchor = "MiniMap",  Title = "缩略图导航",  Sub = "ShowImgMap=True，右下角显示缩略图" },
            new DemoTocItem { Anchor = "Tip",      Title = "叠层内容",    Sub = "TipElement 附加属性，文字/自定义控件" },
            new DemoTocItem { Anchor = "Large",    Title = "大图模式",    Sub = "DecodeMaxSide，后台降采样解码" },
        };

        private static readonly OpenFileDialog OpenFileDialog = new()
        {
            Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tiff;*.webp|所有文件|*.*"
        };

        private Uri? _imageUri;
        public Uri? ImageUri
        {
            get => _imageUri;
            set => SetProperty(ref _imageUri, value);
        }

        public ICommand BrowseCommand { get; }

        #region 大图模式

        /// <summary>测试大图边长：与线扫相机出图同量级。</summary>
        private const int LargeTestSide = 16384;

        private static string LargeTestPath =>
            Path.Combine(Path.GetTempPath(), "PF.UI.Demo", $"LargeTest_{LargeTestSide}.png");

        private Uri? _largeImageUri;
        /// <summary>大图模式演示用的图片。</summary>
        public Uri? LargeImageUri
        {
            get => _largeImageUri;
            set => SetProperty(ref _largeImageUri, value);
        }

        /// <summary>DecodeMaxSide 可选值：0 = 关闭（旧行为，原分辨率同步解码，用来对比）。</summary>
        public int[] DecodeMaxSideOptions { get; } = [0, 2048, 4096, 8192];

        private int _selectedDecodeMaxSide = 4096;
        public int SelectedDecodeMaxSide
        {
            get => _selectedDecodeMaxSide;
            set => SetProperty(ref _selectedDecodeMaxSide, value);
        }

        private string _largeStatus = "点击「生成测试大图」或「选择大图」";
        public string LargeStatus
        {
            get => _largeStatus;
            set => SetProperty(ref _largeStatus, value);
        }

        private bool _isGenerating;
        public bool IsGenerating
        {
            get => _isGenerating;
            set => SetProperty(ref _isGenerating, value);
        }

        public ICommand GenerateLargeCommand { get; }
        public ICommand BrowseLargeCommand { get; }

        /// <summary>
        ///     清空大图模式的解码缓存（ImageViewer.ClearDecodeCache），并在状态栏显示清空前占用。
        ///     缓存上限可用 ImageViewer.DecodeCacheBudgetBytes 调整，内存紧张时也可用 TrimDecodeCache 只清一部分。
        /// </summary>
        public ICommand ClearDecodeCacheCommand { get; }

        /// <summary>
        /// 生成（已生成过就直接用）一张 16384×16384 的 8 位灰度测试图：圆形晶圆 + 128px 网格芯片，芯片内 8px 棋盘格——
        /// 降采样显示时棋盘格会糊，1:1 原图下清晰，便于对比清晰度；带像素噪声，文件约 170 MB（与线扫图同量级），存在系统临时目录。
        /// </summary>
        private async void GenerateLarge()
        {
            if (IsGenerating) return;
            IsGenerating = true;
            try
            {
                string path = LargeTestPath;
                if (!File.Exists(path))
                {
                    LargeStatus = $"正在生成 {LargeTestSide}×{LargeTestSide} 测试图（PNG 编码约需 10 秒）…";
                    var sw = Stopwatch.StartNew();
                    await Task.Run(() => WriteLargeTestImage(path));
                    LargeStatus = $"已生成：{path}（{new FileInfo(path).Length / 1024 / 1024} MB，{sw.Elapsed.TotalSeconds:F1}s）";
                }
                else
                {
                    LargeStatus = $"使用已生成的测试图：{path}";
                }
                LargeImageUri = new Uri(path);
            }
            catch (Exception ex)
            {
                LargeStatus = $"生成失败：{ex.Message}";
            }
            finally
            {
                IsGenerating = false;
            }
        }

        private static void WriteLargeTestImage(string path)
        {
            const int n = LargeTestSide;
            var pixels = new byte[(long)n * n];
            double c = n / 2.0, r2 = (n * 0.48) * (n * 0.48);
            Parallel.For(0, n, y =>
            {
                long row = (long)y * n;
                double dy = y - c;
                for (int x = 0; x < n; x++)
                {
                    double dx = x - c;
                    byte v;
                    if (dx * dx + dy * dy > r2) v = 15;
                    else
                    {
                        int cx = x & 127, cy = y & 127;
                        v = cx < 8 || cy < 8 ? (byte)40 : (((cx >> 3) + (cy >> 3)) & 1) == 0 ? (byte)210 : (byte)160;
                    }
                    // 加像素噪声：太规则的图 PNG 压得极小、解码飞快，测不出真实线扫图的解码耗时
                    int noise = (int)(((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(x * y * 83492791)) >> 27) - 16;
                    pixels[row + x] = (byte)Math.Clamp(v + noise, 0, 255);
                }
            });

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var bmp = BitmapSource.Create(n, n, 96, 96, PixelFormats.Gray8, null, pixels, n);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bmp));
            string tmp = path + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                encoder.Save(fs);
            File.Move(tmp, path, overwrite: true);
        }

        #endregion

        public ImageViewerDemoViewModel()
        {
            BrowseCommand = new DelegateCommand(() =>
            {
                if (OpenFileDialog.ShowDialog() == true)
                    ImageUri = new Uri(OpenFileDialog.FileName);
            });
            GenerateLargeCommand = new DelegateCommand(GenerateLarge);
            ClearDecodeCacheCommand = new DelegateCommand(() =>
            {
                var before = PF.UI.Controls.ImageViewer.DecodeCacheBytes;
                PF.UI.Controls.ImageViewer.ClearDecodeCache();
                LargeStatus = $"解码缓存已清空：释放约 {before / 1024 / 1024} MB（上限 {PF.UI.Controls.ImageViewer.DecodeCacheBudgetBytes / 1024 / 1024} MB）";
            });
            BrowseLargeCommand = new DelegateCommand(() =>
            {
                if (OpenFileDialog.ShowDialog() == true)
                {
                    LargeImageUri = new Uri(OpenFileDialog.FileName);
                    LargeStatus = OpenFileDialog.FileName;
                }
            });
        }

        public const string XamlBasic = @"<!-- ImageViewer — 图片浏览器 -->
<!-- Uri 属性接受本地路径或网络地址 -->
<pf:ImageViewer Uri=""{Binding ImageUri}""
                Height=""400""
                ShowToolBar=""True"" />

<!-- 鼠标悬停底部显示工具栏：缩放 / 旋转 / 保存 / 1:1 -->
<!-- 鼠标滚轮缩放，左键拖拽平移 -->
<!-- MoveGesture 可切换拖拽按键（默认 LeftClick）-->
<pf:ImageViewer Uri=""{Binding ImageUri}""
                MoveGesture=""MiddleClick"" />";

        public const string XamlNoToolBar = @"<!-- ShowToolBar=False 仅保留鼠标交互 -->
<pf:ImageViewer Uri=""{Binding ImageUri}""
                ShowToolBar=""False""
                Height=""300"" />";

        public const string XamlMiniMap = @"<!-- ShowImgMap=True 放大后右下角出现缩略图导航 -->
<!-- 可在缩略图上拖动查看区域框 -->
<pf:ImageViewer Uri=""{Binding ImageUri}""
                ShowImgMap=""True""
                Height=""400"" />";

        public const string XamlLarge = @"<!-- 大图模式：几千像素以上的图（线扫图等）设 DecodeMaxSide -->
<!-- 后台线程按长边上限等比降采样解码，解码中显示加载动画；最近看过的图缓存在内存 -->
<!-- 缩放比例与 1:1 仍按原图像素计；「保存」复制原图文件；「打开」用系统程序看原图 -->
<pf:ImageViewer Uri=""{Binding ImagePath}""
                DecodeMaxSide=""4096""
                ShowImgMap=""True""
                Height=""480"" />

<!-- DecodeMaxSide=0（默认）= 旧行为：UI 线程按原分辨率同步解码 -->";

        public const string XamlTip = @"<!-- TipElement 叠层内容 — 纯文本 -->
<!-- Placement 枚举：LeftTop/Left/LeftBottom/TopLeft/Top/TopRight/
                    RightTop/Right/RightBottom/BottomLeft/Bottom/BottomRight -->
<pf:ImageViewer Uri=""{Binding ImageUri}""
                pf:TipElement.Content=""图片说明文字""
                pf:TipElement.Placement=""BottomLeft""
                pf:TipElement.Visibility=""Visible"" />

<!-- 自定义 UIElement 叠层 -->
<pf:ImageViewer Uri=""{Binding ImageUri}""
                pf:TipElement.Placement=""TopRight""
                pf:TipElement.Visibility=""Visible"">
    <pf:TipElement.Content>
        <StackPanel>
            <TextBlock Text=""标题"" FontSize=""13"" FontWeight=""Bold""
                       Foreground=""{DynamicResource TextIconBrush}"" />
            <TextBlock Text=""副标题"" FontSize=""11""
                       Foreground=""{DynamicResource TextIconBrush}"" Opacity="".75"" />
        </StackPanel>
    </pf:TipElement.Content>
</pf:ImageViewer>";
    }
}

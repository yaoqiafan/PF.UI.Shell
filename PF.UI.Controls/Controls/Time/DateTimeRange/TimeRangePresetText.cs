using System.Windows;
using System.Windows.Controls;

namespace PF.UI.Controls
{
    /// <summary>
    ///     在 TextBlock 上显示快捷区间的名字：设了 Name 用 Name，否则按 NameKey 引用语言资源，切换语言时跟着变。运行中改 Name 需重新设置 Preset。
    ///     <code>&lt;TextBlock pf:TimeRangePresetText.Preset="{Binding}" /&gt;</code>
    /// </summary>
    public static class TimeRangePresetText
    {
        public static readonly DependencyProperty PresetProperty = DependencyProperty.RegisterAttached(
            "Preset", typeof(TimeRangePreset), typeof(TimeRangePresetText), new PropertyMetadata(null, OnPresetChanged));

        public static void SetPreset(DependencyObject element, TimeRangePreset value) => element.SetValue(PresetProperty, value);

        public static TimeRangePreset GetPreset(DependencyObject element) => (TimeRangePreset) element.GetValue(PresetProperty);

        private static void OnPresetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not TextBlock text) return;
            Apply(text, e.NewValue as TimeRangePreset);
        }

        private static void Apply(TextBlock text, TimeRangePreset preset)
        {
            if (preset == null)
            {
                text.ClearValue(TextBlock.TextProperty);
            }
            else if (!string.IsNullOrEmpty(preset.Name))
            {
                text.SetCurrentValue(TextBlock.TextProperty, preset.Name);
            }
            else if (!string.IsNullOrEmpty(preset.NameKey))
            {
                text.SetResourceReference(TextBlock.TextProperty, preset.NameKey);
            }
            else
            {
                text.SetCurrentValue(TextBlock.TextProperty, preset.Key);
            }
        }
    }
}

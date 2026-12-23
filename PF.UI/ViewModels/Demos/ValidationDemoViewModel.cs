using System;
using PF.UI.Shared.Data;
using PF.UI.Shared.Tools;
using Prism.Commands;

namespace PF.UI.ViewModels.Demos
{
    /// <summary>
    ///     校验页：RegexRule、NoBlankTextRule 边输入边校验，RegexJudgment 在代码里判断字符串。
    /// </summary>
    public class ValidationDemoViewModel : DemoViewModelBase
    {
        private string _lastResult = "在下面的输入框里填错，看红框和错误文字";
        public string LastResult
        {
            get => _lastResult;
            set => SetProperty(ref _lastResult, value);
        }

        public string RequiredText { get; set; } = "OP10";
        public string MailText { get; set; } = "ops@example.com";
        public string NumberText { get; set; } = "120";
        public string CodeText { get; set; } = "AB-1234";

        private string _ipText = "192.168.1.10";
        public string IpText
        {
            get => _ipText;
            set => SetProperty(ref _ipText, value);
        }

        public DelegateCommand CheckIpCommand => new(() =>
        {
            var text = IpText?.Trim() ?? "";
            if (!text.IsIp())
            {
                LastResult = $"“{text}” 不是合法的 IP 地址";
                return;
            }
            foreach (IpType type in Enum.GetValues(typeof(IpType)))
            {
                if (text.IsIp(type))
                {
                    LastResult = $"{text} 属于 {type} 类地址";
                    return;
                }
            }
            LastResult = $"{text} 是合法 IP，但不属于 IpType 列出的类别";
        });
    }
}

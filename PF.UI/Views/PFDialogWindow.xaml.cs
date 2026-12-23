using Prism.Dialogs;

namespace PF.UI.Views
{
    public partial class PFDialogWindow : PF.UI.Controls.Window, IDialogWindow
    {
        public IDialogAware ViewModel
        {
            get => (DataContext as IDialogAware)!;
            set => DataContext = value;
        }

        /// <summary>由 Prism 在关闭时赋值。</summary>
        public IDialogResult Result { get; set; } = null!;

        public PFDialogWindow()
        {
            InitializeComponent();
        }
    }
}

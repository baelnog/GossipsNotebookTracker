using ChecklistTracker.Config.Layout;
using ChecklistTracker.Controls.Click;
using ChecklistTracker.ViewModel;
using Microsoft.UI.Xaml.Controls;
using System.ComponentModel;

namespace ChecklistTracker.Controls
{
    public sealed partial class RewardControl : UserControl, INotifyPropertyChanged
    {
#pragma warning disable 67
        public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore 67

        internal LayoutParams Layout { get; private set; }

        internal RewardViewModel ViewModel { get; private set; }

        internal ITextStyle TextStyle { get; private set; }

        internal RewardControl(RewardViewModel viewModel, LayoutParams layout, ITextStyle textStyle)
        {
            InitializeComponent();

            ViewModel = viewModel;
            Layout = layout;
            TextStyle = textStyle;

            var callbacks = new ClickCallbacks
            {
                OnClick = ViewModel.OnClick,
                OnScroll = ViewModel.OnScroll
            };

            this.ConfigureClickHandler(callbacks);
        }
    }
}

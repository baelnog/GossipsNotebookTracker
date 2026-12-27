using ChecklistTracker.Config.Layout;
using ChecklistTracker.ViewModel;
using Microsoft.UI.Xaml.Controls;
using System.ComponentModel;

namespace ChecklistTracker.Controls;

public sealed partial class LabelControl : UserControl, INotifyPropertyChanged
{
#pragma warning disable 67
    public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore 67
    internal string Text { get; private set; }
    internal ITextStyle TextStyle { get; private set; }
    internal LayoutParams Layout { get; private set; }

    public LabelControl(string text, ITextStyle textStyle, LayoutParams layoutParams)
    {
        InitializeComponent();

        Text = text;
        TextStyle = textStyle;
        Layout = layoutParams;
    }
}

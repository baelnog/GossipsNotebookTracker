using ChecklistTracker.Config;
using ChecklistTracker.Controls.Click;
using ChecklistTracker.Layout;
using ChecklistTracker.ViewModel;
using CommunityToolkit.WinUI.Helpers;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.ComponentModel;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI;

namespace ChecklistTracker.Controls
{
    public sealed partial class HintTableControl : UserControl, IDropProvider<HintControl>, IRoutable, IAutoCompletable, INotifyPropertyChanged
    {
#pragma warning disable 67
        public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore 67

        private double HintHeight { get; set; }

        public int MaxColumns { get; set; }
        public double TableHeight { get; set; }
        public double TableWidth { get; set; }

        public ScrollingScrollMode HintScrollMode { get; set; }

        private readonly int MaxHints;

        private readonly int TotalWidth;
        private readonly int LeftItems;
        private readonly int RightItems;
        private readonly int ItemWidth;
        private readonly int ItemHeight;
        private readonly bool ShowCounter;

        private ITextStyle TextParams { get; set; }

        public Brush HintBackgroundColor { get; set; }
        private Color HintBackgroundColorRaw;
        public Brush TextColor { get; set; }
        private Color TextColorRaw;

        private readonly HintControl Entry;

        private string LeftIconSet { get; set; }
        private IDictionary<string, string>? LeftShortcuts { get; set; }

        private string RightIconSet { get; set; }

        internal HintTableControl(
            int hintCount,
            int hintColumns,
            int totalWidth,
            int leftItems,
            int rightItems,
            int itemWidth,
            int itemHeight,
            bool showCounter,
            Thickness padding,
            ITextStyle textParams,
            string rightIconSet,
            string leftIconSet,
            IDictionary<string, string>? leftShortcuts,
            string? labelSet,
            string[]? labelsFilter,
            bool allowOverflow = false,
            string placeholderText = "",
            ShortcutRouter? routedShortcuts = null)
        {
            InitializeComponent();

            HintScrollMode = allowOverflow ? ScrollingScrollMode.Auto : ScrollingScrollMode.Disabled;

            MaxColumns = hintColumns;

            Padding = padding;

            HintHeight = itemHeight + (padding.Top + padding.Bottom) * .5;

            TableWidth = MaxColumns * (totalWidth + padding.Left + padding.Right);
            TableHeight = Math.Ceiling((double)hintCount / MaxColumns) * (HintHeight);

            ScrollLayout.Height = TableHeight;

            MaxHints = hintCount;

            TotalWidth = totalWidth;
            LeftItems = leftItems;
            LeftIconSet = leftIconSet;
            LeftShortcuts = leftShortcuts;
            RightItems = rightItems;
            RightIconSet = rightIconSet;
            ItemWidth = itemWidth;
            ItemHeight = itemHeight;
            ShowCounter = showCounter;

            TextParams = textParams;
            HintBackgroundColorRaw = textParams.TextBackgroundColor?.ToColor() ?? Colors.Black;
            HintBackgroundColor = new SolidColorBrush(HintBackgroundColorRaw);
            TextColorRaw = textParams.TextColor?.ToColor() ?? Colors.White;
            TextColor = new SolidColorBrush(TextColorRaw);
            FontSize = textParams.FontSize ?? 12;

            Entry = new HintControl(
                    new HintViewModel(
                        CheckListViewModel.GlobalInstance!,
                        labelSet: labelSet,
                        labelsFilter: labelsFilter,
                        leftShortcuts: leftShortcuts,
                        isEntry: true,
                        routedShortcuts: routedShortcuts),
                    totalWidth: totalWidth,
                    itemLayout: new LayoutParams(itemWidth, itemHeight, new Thickness(0)),
                    padding: Padding,
                    textStyle: textParams,
                    placeholderText: placeholderText)
            {
                Padding = new Thickness(0)
            };

            Entry.GetEntryBox().QuerySubmitted += OnEnterLocation;

            var clickCallbacks = new ClickCallbacks
            {
                DropHintControlProvider = this
            };
            //clickCallbacks.OnDropHintControlCompleted = OnDropHint;
            this.ConfigureClickHandler(clickCallbacks);

            this.Layout.Children.Add(Entry);
        }

        HintControl OnDragHint(HintControl control, UIElement sender, MouseButton button)
        {
            if (button == MouseButton.Left)
            {
                RemoveHintControl(control);
            }
            return control;
        }

        void OnDropHint(UIElement sender, MouseButton button, HintControl dropped)
        {
            CopyHintControl(dropped);
        }

        void OnEnterLocation(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(sender.Text))
            {
                var text = sender.Text;
                sender.Text = "";
                if (this.Entry.ViewModel.RoutedShortcuts == null)
                {
                    AddHintControl(text);
                }
            }
        }

        void OnClick(UIElement sender, MouseButton button)
        {
            if (button == MouseButton.Middle && sender is HintControl view)
            {
                RemoveHintControl(view);
            }
        }

        void CopyHintControl(HintControl source)
        {
            var viewModel = new HintViewModel(
                CheckListViewModel.GlobalInstance!,
                leftItems: LeftItems,
                rightItems: RightItems,
                leftIconSet: LeftIconSet,
                rightIconSet: RightIconSet,
                showCounter: ShowCounter);

            viewModel.AdoptFrom(source.ViewModel);

            var hintControl = new HintControl(
                viewModel,
                totalWidth: TotalWidth,
                itemLayout: new LayoutParams(ItemWidth, ItemHeight, new Thickness(0)),
                padding: Padding,
                textStyle: TextParams);
            AddHintControl(hintControl);
        }

        void AddHintControl(string text)
        {
            var vm = new HintViewModel(
                CheckListViewModel.GlobalInstance!,
                leftItems: LeftItems,
                rightItems: RightItems,
                showCounter: ShowCounter,
                leftIconSet: LeftIconSet,
                rightIconSet: RightIconSet,
                text: text
            );
            if (LeftShortcuts != null && text.Contains(' '))
            {
                var key = text.Split(" ")[0].Trim();
                if (LeftShortcuts.TryGetValue(key, out string? leftItem))
                {
                    vm.LeftStones.First().CurrentImage = ResourceFinder.FindItem(leftItem, 1)!;

                    vm.Text = text[(text.IndexOf(' ') + 1)..];
                }
            }
            var hintControl = new HintControl(
                viewModel: vm,
                totalWidth: TotalWidth,
                itemLayout: new LayoutParams(ItemWidth, ItemHeight, new Thickness(0)),
                padding: Padding,
                textStyle: TextParams);
            AddHintControl(hintControl);
        }

        void AddHintControl(HintControl hintControl)
        {
            hintControl.Padding = new Thickness(0);
            hintControl.Width = TotalWidth;

            var callbacks = new ClickCallbacks
            {
                OnClick = (s, e) => OnClick(hintControl, e),
                DragHintControlProvider = new HintControlDragProvider
                {
                    Control = hintControl,
                    OnRemove = RemoveHintControl
                }
            };

            hintControl.ConfigureClickHandler(callbacks);

            this.Layout.Children.Insert(this.Layout.Children.Count - 1, hintControl);

            if (HintScrollMode == ScrollingScrollMode.Disabled && this.Layout.Children.Count > MaxHints)
            {
                Entry.Visibility = Visibility.Collapsed;
            }
        }

        void RemoveHintControl(HintControl hintControl)
        {
            this.Layout.Children.Remove(hintControl);

            if (this.Layout.Children.Count <= MaxHints)
            {
                Entry.Visibility = Visibility.Visible;
            }
        }

        public void OnDataDroppedTo(HintControl data)
        {
            CopyHintControl(data);
        }

        public void RouteText(string text)
        {
            AddHintControl(text);
        }

        public IList<object> GetAutoCompleteCandidates(string text)
        {
            return Entry.GetAutoCompleteCandidates(text);
        }

        public string GetCompletedText(string rawText, object selection, IList<object>? suggestions)
        {
            return Entry.GetCompletedText(rawText, selection, suggestions);
        }

        private class HintControlDragProvider : IDragProvider<HintControl>
        {
            internal required HintControl Control;
            internal required Action<HintControl> OnRemove;

            public HintControl GetDragData(MouseButton dragType)
            {
                return Control;
            }

            public void OnDataDraggedFrom(MouseButton dragType)
            {
                if (dragType == MouseButton.Left)
                {
                    OnRemove(Control);
                }
            }
        }
    }
}

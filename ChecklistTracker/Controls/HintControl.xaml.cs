using ChecklistTracker.Controls.Click;
using ChecklistTracker.Layout;
using ChecklistTracker.ViewModel;
using CommunityToolkit.WinUI.Helpers;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Windows.UI;
using static System.Net.Mime.MediaTypeNames;

namespace ChecklistTracker.Controls
{
    public sealed partial class HintControl : UserControl, IAutoCompletable, INotifyPropertyChanged
    {
#pragma warning disable 67
        public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore 67

        public double FullHeight { get; set; }
        public double TextWidth { get; set; }
        public double TextHeight { get; set; }
        public double CounterTextFontSize { get; set; }

        private List<Config.Label>? BaseLabelSet { get; set; }

        private bool IsEntry { get; set; }

        public UIElement TextBox { get { return IsEntry ? EntryBox : LabelBox; } }

        private ITextStyle TextStyle { get; set; }

        private List<HintStoneControl> LeftStones { get; set; }
        private List<HintStoneControl> RightStones { get; set; }

        internal HintViewModel ViewModel;

        internal HintControl(
            HintViewModel viewModel,
            int totalWidth,
            LayoutParams itemLayout,
            Thickness padding,
            ITextStyle textStyle,
            string placeholderText = "")
        {
            InitializeComponent();
            ViewModel = viewModel;

            LeftStones = new List<HintStoneControl>();
            RightStones = new List<HintStoneControl>();
            foreach (HintStoneViewModel stone in ViewModel.LeftStones)
            {
                var control = new HintStoneControl(stone, itemLayout);
                LeftStones.Add(control);
                this.LeftItemsLayout.Children.Add(control);
            }
            foreach (HintStoneViewModel stone in ViewModel.RightStones)
            {
                var control = new HintStoneControl(stone, itemLayout);
                RightStones.Add(control);
                this.RightItemsLayout.Children.Add(control);
            }

            Margin = new Thickness(padding.Left, padding.Top * .4, padding.Right, padding.Bottom * .4);
            TextWidth = totalWidth - (ViewModel.RightStones.Count + ViewModel.LeftStones.Count) * itemLayout.Width;
            Height = itemLayout.Height;
            TextHeight = itemLayout.Height;
            FullHeight = itemLayout.Height + padding.Bottom + padding.Top;

            TextStyle = textStyle;

            IsEntry = viewModel.IsEntry;
            if (IsEntry)
            {
                if (ViewModel.LabelSet != null)
                {
                    BaseLabelSet = ViewModel.BaseLabelSet;
                    EntryBox.ItemsSource = ViewModel.BaseLabelSet;
                    EntryBox.TextMemberPath = "name";
                    EntryBox.DisplayMemberPath = "name";
                }
                EntryBox.Visibility = Visibility.Visible;
                LabelBox.Visibility = Visibility.Collapsed;
                this.EntryBox.PlaceholderText = placeholderText;
            }
            else
            {
                EntryBox.Visibility = Visibility.Collapsed;
                LabelBox.Visibility = Visibility.Visible;
                LabelBox.Text = viewModel.Text;
            }

            CounterBox.ConfigureClickHandler(new ClickCallbacks
            {
                OnClick = ViewModel.OnClickCounter,
                OnScroll = ViewModel.OnScrollCounter,
            });
            CounterBox.Visibility = ViewModel.Counter.HasValue ? Visibility.Visible : Visibility.Collapsed;
            CounterTextFontSize = TextStyle.FontSize!.Value;

            CounterBox.Width = itemLayout.Width;
            CounterBox.Height = itemLayout.Height;
            CounterBox.VerticalAlignment = VerticalAlignment.Center;

            this.EntryBox.TextChanged += OnTextModified;
            this.EntryBox.QuerySubmitted += OnQuerySubmitted;
            this.EntryBox.SuggestionChosen += OnSuggestionChosen;
            this.Width = totalWidth;// TextWidth + (ViewModel.RightStones.Count + ViewModel.LeftStones.Count) * itemLayout.Width + itemLayout.Padding.Left + itemLayout.Padding.Right;
        }

        internal AutoSuggestBox GetEntryBox()
        {
            return EntryBox;
        }

        internal static double[]? MatchScore(string text, Config.Label label)
        {
            var aliasScores = label.alias.Select(alias =>
            {
                if (!alias.StartsWith(text, StringComparison.InvariantCultureIgnoreCase)) { return 0; }
                return 1.0 * text.Length / alias.Length;
            });
            var aliasScore = aliasScores.Any() ?
                aliasScores.Max() :
                0;

            var nameScore = -1;
            if (label.name.Contains(text, StringComparison.InvariantCultureIgnoreCase))
            {
                nameScore = label.name.IndexOf(text, StringComparison.InvariantCultureIgnoreCase);
            }

            if (nameScore == -1 && aliasScore == 0)
            {
                return null;
            }

            return [aliasScore, (double)0 - nameScore];
        }

        private IRoutable? GetRoute(ref string text)
        {
            if (ViewModel.RoutedShortcuts != null)
            {
                var route = text.Split(" ").First().Trim();
                text = text.Substring(route.Length).TrimStart();
                return ViewModel.RoutedShortcuts.GetRoute(route);
            }
            return null;
        }

        void OnTextModified(UIElement sender, AutoSuggestBoxTextChangedEventArgs e)
        {
            if (sender is AutoSuggestBox entry)
            {
                if (entry.Text.Length == 0)
                {
                    entry.IsSuggestionListOpen = false;
                }
                if (e.Reason != AutoSuggestionBoxTextChangeReason.UserInput || BaseLabelSet == null)
                {
                    return;
                }
                var text = entry.Text;
                var route = GetRoute(ref text);

                EntryBox.ItemsSource = (route as IAutoCompletable)?.GetAutoCompleteCandidates(text)
                                       ?? GetAutoCompleteCandidates(text);
            }
        }

        public IList<object> GetAutoCompleteCandidates(string text)
        {
            if (ViewModel.LeftShortcuts != null)
            {
                var key = text.Split(' ').First()?.Trim();
                if (key != null && ViewModel.LeftShortcuts.ContainsKey(key))
                {
                    text = text.Substring(int.Min(key.Length + 1, text.Length - 1));
                }
            }

            if (BaseLabelSet == null)
            {
                return new List<object>();
            }

            var items = BaseLabelSet
                .Select(label => (Label: label, Score: MatchScore(text, label)))
                .Where(label => label.Score != null)
                .ToList();

            items.Sort((label1, label2) =>
            {
                if (label1.Score![0] != label2.Score![0])
                {
                    return label2.Score[0].CompareTo(label1.Score[0]);
                }
                return label2.Score[1].CompareTo(label1.Score[1]);
            });

            return items.Select(label => label.Label).ToList<object>();
        }

        void OnQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs e)
        {
            var text = this.EntryBox.Text;
            var router = GetRoute(ref text);

            object selection = e.ChosenSuggestion;
            IList<object>? suggestions = null;
            if (sender.IsSuggestionListOpen && sender.ItemsSource is List<object> labels && labels.Count > 0)
            {
                suggestions = labels;
            }

            var result = (router as IAutoCompletable)?.GetCompletedText(text, selection, suggestions)
                ?? GetCompletedText(text, selection, suggestions);

            if (router != null)
            {
                router.RouteText(result);
                this.EntryBox.Text = "";
            }
            else
            {
                this.EntryBox.Text = result;
            }

            EntryBox.ItemsSource = null;
            EntryBox.IsFocusEngaged = false;
        }

        public string GetCompletedText(string rawText, object selection, IList<object>? suggestions)
        {
            var prefix = "";

            if (ViewModel.LeftShortcuts != null)
            {
                var key = rawText.Split(' ').First()?.Trim();
                if (key != null && ViewModel.LeftShortcuts.ContainsKey(key))
                {
                    prefix = key + " ";
                    rawText = rawText.Substring(int.Min(key.Length + 1, rawText.Length - 1));
                }
            }

            if (selection is Config.Label chosenLabel)
            {
                return prefix + chosenLabel.GetDisplay();
            }
            else if (suggestions?.Count > 0 && suggestions.First() is Config.Label label)
            {
                return prefix + label.GetDisplay();
            }
            return rawText;
        }

        private void OnSuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
        {
            var text = sender.Text;
            var origText = text;
            var router = GetRoute(ref text);
            var prefix = origText.Substring(0, origText.Length - text.Length);
            var selection = args.SelectedItem;

            var newText = prefix;
            if (router is IAutoCompletable autoRouter)
            {
                var afterPrefix = origText.Substring(origText.IndexOf(" ") + 1);
                newText += autoRouter.GetCompletedText(afterPrefix, selection, null);
            }
            else if(selection is Config.Label chosenLabel)
            {
                newText += GetCompletedText(origText, selection, null);
            }

            this.EntryBox.Text = newText;
        }

    }
}

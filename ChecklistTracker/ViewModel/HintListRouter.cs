using ChecklistTracker.Controls;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Text;
using static System.Net.Mime.MediaTypeNames;

namespace ChecklistTracker.ViewModel
{
    internal class HintListRouter : IRoutable, IAutoCompletable
    {
        private readonly IList<HintControl> Controls;

        internal HintListRouter(IList<HintControl> hints)
        {
            Controls = hints.ToList();
        }

        private HintControl? PickFreeControl()
        {
            return Controls.Where(hc => GetControlText(hc).IsWhiteSpace()).FirstOrDefault();
        }

        public IList<object> GetAutoCompleteCandidates(string text)
        {
            return Controls.First().GetAutoCompleteCandidates(text);
        }

        public string GetCompletedText(string rawText, object selection, IList<object>? suggestions)
        {
            return Controls.First().GetCompletedText(rawText, selection, suggestions);
        }

        private string GetControlText(HintControl control)
        {
            var tb = control.TextBox;
            if (tb is TextBox textBox)
            {
                return textBox.Text;
            }
            else if (tb is AutoSuggestBox autoBox)
            {
                return autoBox.Text;
            }
            return "";
        }

        private void SetControlText(HintControl control, string text)
        {
            var tb = control.TextBox;
            if (tb is TextBox textBox)
            {
                textBox.Text = text;
                control.ViewModel.Text = text;
            }
            else if (tb is AutoSuggestBox autoBox)
            {
                autoBox.Text = text;
                control.ViewModel.Text = text;
            }
        }

        public void RouteText(string text)
        {
            var control = PickFreeControl();
            if (control != null)
            {
                SetControlText(control, text);
            }
        }
    }
}

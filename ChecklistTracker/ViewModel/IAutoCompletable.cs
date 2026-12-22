using System;
using System.Collections.Generic;
using System.Text;

namespace ChecklistTracker.ViewModel
{
    internal interface IAutoCompletable
    {
        public IList<object> GetAutoCompleteCandidates(string text);

        public string GetCompletedText(string rawText, object selection, IList<object>? suggestions);
    }
}

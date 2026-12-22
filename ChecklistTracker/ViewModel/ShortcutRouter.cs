using System;
using System.Collections.Generic;
using System.Text;

namespace ChecklistTracker.ViewModel
{
    internal class ShortcutRouter
    {

        private readonly ISet<string> SupportedShortcuts;
        private readonly IDictionary<string, IRoutable> Routes;

        public ShortcutRouter(string[] supportedShortcuts, IDictionary<string, IRoutable> routes)
        {
            SupportedShortcuts = new HashSet<string>(supportedShortcuts);
            Routes = routes;
        }

        public static ShortcutRouter? Create(string[]? supportedShortcuts, IDictionary<string, IRoutable> routes)
        {
            if (supportedShortcuts == null)
            {
                return null;
            }
            return new ShortcutRouter(supportedShortcuts, routes);
        }

        public IRoutable? GetRoute(string text)
        {
            if (SupportedShortcuts.Contains(text) && Routes.ContainsKey(text))
            {
                return Routes[text];
            }
            return null;
        }

    }
}

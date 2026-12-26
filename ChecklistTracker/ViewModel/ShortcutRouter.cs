using System;
using System.Collections.Generic;
using System.Text;

namespace ChecklistTracker.ViewModel
{
    internal class ShortcutRouter(string[] supportedShortcuts, Dictionary<string, IRoutable> routes)
    {

        private readonly HashSet<string> SupportedShortcuts = [.. supportedShortcuts];
        private readonly Dictionary<string, IRoutable> Routes = routes;

        public static ShortcutRouter? Create(string[]? supportedShortcuts, Dictionary<string, IRoutable> routes)
        {
            if (supportedShortcuts == null)
            {
                return null;
            }
            return new ShortcutRouter(supportedShortcuts, routes);
        }

        public IRoutable? GetRoute(string text)
        {
            if (SupportedShortcuts.Contains(text) && Routes.TryGetValue(text, out IRoutable? route))
            {
                return route;
            }
            return null;
        }

    }
}

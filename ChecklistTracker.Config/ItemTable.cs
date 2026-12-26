using System.Collections.Generic;

namespace ChecklistTracker.Config
{
#pragma warning disable IDE1006 // Naming Styles
    public class ItemTable
    {
        public required Dictionary<string, List<Label>> labels { get; set; }
        public required Dictionary<string, List<string>> image_groups { get; set; }
        public required Dictionary<string, Item> items { get; set; }
    }
#pragma warning restore IDE1006 // Naming Styles
}

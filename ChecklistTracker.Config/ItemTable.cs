using System.Collections.Generic;

namespace ChecklistTracker.Config
{
    public class ItemTable
    {
        public required Dictionary<string, List<Label>> labels { get; set; }
        public required Dictionary<string, List<string>> image_groups { get; set; }
        public required Dictionary<string, Item> items { get; set; }
    }
}

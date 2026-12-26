namespace ChecklistTracker.Config
{
#pragma warning disable IDE1006 // Naming Styles
    public class Item
    {
        public CollectionType collection { get; set; } = CollectionType.Default;
        public ItemType type { get; set; } = ItemType.Default;
        public string[] images { get; set; } = [];
        public int? max_count { get; set; }
        public string? logic_name { get; set; }
    }
#pragma warning restore IDE1006 // Naming Styles
}

using ChecklistTracker.Config.Layout.GossipNotebook.Components;

namespace ChecklistTracker.Config.Layout;

#pragma warning disable IDE1006 // Naming Styles
public interface IRegion
{
    public Position position { get; }

    public Size size { get; }
}

using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

// TODO: Explore labeling these.
[ExposeFromVenus(null)]
public sealed class MenuTextLeaf : Leaf
{
    internal MenuTextLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId)
    {
    }

    public LocalizedData<string> LocalizedText { get; } = new();
}
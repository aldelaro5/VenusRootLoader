using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

// TODO: Explore labeling these, be wary of the fact the worm names are on there.
[ExposeFromVenus(null)]
public sealed class FishingTextLeaf : Leaf
{
    internal FishingTextLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId)
    {
    }

    public LocalizedData<string> LocalizedText { get; } = new();
}
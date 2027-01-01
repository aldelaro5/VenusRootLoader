using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

// TODO: Explore labeling these, consider moving RecipeLeaf to an ILeafList.
[ExposeFromVenus(null)]
public sealed class RecipeLibraryEntryLeaf : Leaf
{
    internal RecipeLibraryEntryLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId)
    {
    }

    internal bool OriginalEndsWithAtSymbol { get; set; }
    internal bool OriginalItemsHaveInvertedOrder { get; set; }
    public Branch<RecipeLeaf> Recipe { get; set; } = null!;

    [LeafInitializeFromNew]
    internal void InitializeFromNew(Branch<RecipeLeaf> recipe)
    {
        Recipe = recipe;
    }
}
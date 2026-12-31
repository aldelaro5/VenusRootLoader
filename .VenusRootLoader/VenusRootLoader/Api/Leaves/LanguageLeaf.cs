using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

// TODO: Properly implement custom languages
[ExposeFromVenus(null)]
public sealed class LanguageLeaf : Leaf
{
    internal LanguageLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId)
    {
    }
}
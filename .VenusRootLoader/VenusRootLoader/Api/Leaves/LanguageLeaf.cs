using VenusRootLoader.Api.BaseGameLeaves;
using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

// TODO: Properly implement custom languages
[ExposeFromVenus(typeof(Language))]
public sealed class LanguageLeaf : Leaf
{
    internal LanguageLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId)
    {
    }
}
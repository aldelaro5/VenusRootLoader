using VenusRootLoader.Api.BaseGameLeaves;
using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

[ExposeFromVenus(typeof(MedalFortuneTellerHint))]
public sealed class MedalFortuneTellerHintLeaf : Leaf
{
    internal MedalFortuneTellerHintLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId)
    {
    }

    public Branch<FlagLeaf> MedalObtainedFlag { get; set; } = null!;
    public LocalizedData<string> LocalizedHintText { get; } = new();

    [LeafInitializeFromNew]
    internal void InitializeFromNew(Branch<FlagLeaf> medalObtainedFlag)
    {
        MedalObtainedFlag = medalObtainedFlag;
    }
}
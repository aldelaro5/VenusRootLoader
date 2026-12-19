using VenusRootLoader.Api.Leaves.AnimId;
using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

[ExposeFromVenus]
public sealed class AnimIdLeaf : Leaf
{
    internal AnimIdLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId) { }

    public AnimIdAnimationRenderingScheme AnimationRenderingScheme { get; set; } = null!;

    public float BleepPitch { get; set; } = 1.0f;
    public Branch<DialogueBleepLeaf> Bleep { get; set; } = null!;

    internal sealed class AnimIdResourcePreload
    {
        internal string ResourcePath { get; set; } = "";
        internal bool PreloadOnlyDuringBattles { get; set; }
        internal bool IsSprite { get; set; }
    }

    internal bool OriginalIsModel { get; set; }

    internal bool IsModel => AnimationRenderingScheme is
        { DefaultAnimatorController: not null, ModelPrefabLoader: not null };

    internal bool OriginalObject { get; set; }

    internal bool Object =>
        AnimationRenderingScheme is { DefaultAnimatorController: null, ModelPrefabLoader: not null };

    internal List<AnimIdResourcePreload> PreloadResources { get; } = new();

    internal int UnusedBaseIdleAnimState { get; set; }
    internal int UnusedBaseWalkAnimState { get; set; }
    internal float UnusedStartingHeight { get; set; }

    [LeafInitializeFromNew]
    internal void InitializeFromNew(
        AnimIdAnimationRenderingScheme animationRenderingScheme,
        Branch<DialogueBleepLeaf> bleep)
    {
        AnimationRenderingScheme = animationRenderingScheme;
        Bleep = bleep;
    }
}
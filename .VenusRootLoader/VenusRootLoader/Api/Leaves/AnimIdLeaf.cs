using VenusRootLoader.Api.Leaves.AnimIdRendering;
using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

[ExposeFromVenus]
public sealed class AnimIdLeaf : Leaf
{
    internal AnimIdLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId) { }

    internal sealed class AnimIdResourcePreload
    {
        internal string ResourcePath { get; set; } = "";
        internal bool PreloadOnlyDuringBattles { get; set; }
        internal bool IsSprite { get; set; }
    }

    internal bool OriginalIsModel { get; set; }
    internal bool IsModel => RenderingScheme is { DefaultAnimatorController: not null, ModelPrefabLoader: not null };
    internal bool OriginalObject { get; set; }
    internal bool Object => RenderingScheme is { DefaultAnimatorController: null, ModelPrefabLoader: not null };
    internal List<AnimIdResourcePreload> PreloadResources { get; } = new();

    public AnimIdRenderingScheme RenderingScheme { get; set; } = null!;

    public float BleepPitch { get; set; } = 1.0f;
    public Branch<DialogueBleepLeaf> Bleep { get; set; } = null!;

    public float MinimumHeight { get; set; }
    public float StartingBobRange { get; set; }
    public float StartingBobSpeed { get; set; }

    public bool ShakeOnDrop { get; set; }
    public bool FallsOnDrop { get; set; } = true;

    public bool HasShadow { get; set; } = true;
    public float ShadowSize { get; set; } = 1.0f;
    public bool KeepShadowsUpdatedWhenInvisible { get; set; }

    public bool JumpsWhileMovingOnGround { get; set; }

    internal int UnusedBaseIdleAnimState { get; set; }
    internal int UnusedBaseWalkAnimState { get; set; }
    internal float UnusedStartingHeight { get; set; }

    [LeafInitializeFromNew]
    internal void InitializeFromNew(AnimIdRenderingScheme renderingScheme, Branch<DialogueBleepLeaf> bleep)
    {
        RenderingScheme = renderingScheme;
        Bleep = bleep;
    }
}
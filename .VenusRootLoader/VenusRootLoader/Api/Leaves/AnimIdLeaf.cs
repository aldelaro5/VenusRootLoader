using UnityEngine;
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
    internal bool IsModel => RenderingScheme is { Controller: not null, ModelPrefabLoader: not null };
    internal bool OriginalObject { get; set; }
    internal bool Object => RenderingScheme is { Controller: null, ModelPrefabLoader: not null };

    public AnimIdRenderingScheme RenderingScheme { get; set; } = null!;
    public bool ForceDisableBackAnimstateVariants { get; set; }

    public float ShadowSize { get; set; } = 1.0f;
    public Vector3 StartingScale { get; set; } = Vector3.one;
    public float BleepPitch { get; set; } = 1.0f;
    public Branch<DialogueBleepLeaf> Bleep { get; set; } = null!;
    public Vector3 ModelScale { get; set; }
    public Vector3 ModelOffset { get; set; }
    public Vector3 FreezeSize { get; set; }
    public Vector3 FreezeOffset { get; set; }
    public Vector3 EmoticonOffset { get; set; }
    internal List<AnimIdResourcePreload> PreloadResources { get; } = new();
    public bool ShakeOnDrop { get; set; }
    public bool HasDigAnimation { get; set; }
    public bool HasJumpAnimationOverride { get; set; } = true;
    public bool FallsOnDrop { get; set; } = true;
    public bool HasShadow { get; set; } = true;
    public EntityControl.WalkType WalkType { get; set; }
    internal int UnusedBaseIdleAnimState { get; set; }
    internal int UnusedBaseWalkAnimState { get; set; }
    public float MinimumHeight { get; set; }
    internal float UnusedStartingHeight { get; set; }
    public float StartingBobRange { get; set; }
    public float StartingBobSpeed { get; set; }
    public bool HasIceAnimation { get; set; }
    public bool HasFlyingAnimationOverride { get; set; }
    public bool KeepShadowsUpdatedWhenInvisible { get; set; }

    [LeafInitializeFromNew]
    internal void InitializeFromNew(AnimIdRenderingScheme renderingScheme, Branch<DialogueBleepLeaf> bleep)
    {
        RenderingScheme = renderingScheme;
        Bleep = bleep;
    }
}
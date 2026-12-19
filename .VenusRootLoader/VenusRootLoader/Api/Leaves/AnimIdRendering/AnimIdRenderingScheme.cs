using UnityEngine;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Api.Leaves.AnimIdRendering;

public closed class AnimIdRenderingScheme
{
    public AnimIdController? DefaultAnimatorController { get; set; }
    public IAssetLoader<GameObject>? ModelPrefabLoader { get; set; }

    public Vector3 StartingScale { get; set; } = Vector3.one;
    public Vector3 ModelPrefabLocalPosition { get; set; }

    public bool ChangeAnimstateToJumpOrFallWhenJumping { get; set; }
    public bool ChangeAnimstateWhileAirborne { get; set; } = true;
    public bool HasIceAnimstateVariants { get; set; }
    public bool ForceDisableBackAnimstateVariants { get; set; }

    public Vector3 FreezeSize { get; set; }
    public Vector3 FreezeOffset { get; set; }
    public Vector3 EmoticonOffset { get; set; }

    internal AnimIdRenderingScheme(
        AnimIdController? defaultAnimatorController,
        IAssetLoader<GameObject>? modelPrefabLoader)
    {
        DefaultAnimatorController = defaultAnimatorController;
        ModelPrefabLoader = modelPrefabLoader;
    }
}
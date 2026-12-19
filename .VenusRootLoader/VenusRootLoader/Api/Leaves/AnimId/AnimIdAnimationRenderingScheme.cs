using UnityEngine;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Api.Leaves.AnimId;

public sealed class AnimIdAnimationRenderingScheme
{
    public AnimIdController? DefaultAnimatorController { get; set; }
    public IAssetLoader<GameObject>? ModelPrefabLoader { get; set; }

    public Vector3 StartingScale { get; set; } = Vector3.one;
    public Vector3 ModelPrefabLocalPosition { get; set; }

    public bool ChangeAnimstateToJumpOrFallWhenJumping { get; set; }
    public bool ChangeAnimstateWhileAirborne { get; set; } = true;
    public bool HasIceAnimstateVariants { get; set; }
    public bool ForceDisableBackAnimstateVariants { get; set; }

    public float MinimumHeight { get; set; }
    public float StartingBobRange { get; set; }
    public float StartingBobSpeed { get; set; }

    public Vector3 IceCubeScaleWhenFrozen { get; set; }
    public Vector3 IceCubeLocalPositionWhenFrozen { get; set; }
    public Vector3 EmoticonLocalPosition { get; set; }

    public bool ShakeOnDrop { get; set; }
    public bool FallsOnDrop { get; set; } = true;

    public bool HasShadow { get; set; } = true;
    public float ShadowSize { get; set; } = 1.0f;
    public bool KeepShadowsUpdatedWhenInvisible { get; set; }

    public bool JumpsWhileMovingOnGround { get; set; }

    public AnimIdAnimationRenderingScheme(
        AnimIdController? defaultAnimatorController,
        IAssetLoader<GameObject>? modelPrefabLoader)
    {
        DefaultAnimatorController = defaultAnimatorController;
        ModelPrefabLoader = modelPrefabLoader;
    }

    public AnimIdAnimationRenderingScheme Clone()
    {
        return new(DefaultAnimatorController, ModelPrefabLoader)
        {
            StartingScale = StartingScale,
            ModelPrefabLocalPosition = ModelPrefabLocalPosition,
            ChangeAnimstateToJumpOrFallWhenJumping = ChangeAnimstateToJumpOrFallWhenJumping,
            ChangeAnimstateWhileAirborne = ChangeAnimstateWhileAirborne,
            HasIceAnimstateVariants = HasIceAnimstateVariants,
            ForceDisableBackAnimstateVariants = ForceDisableBackAnimstateVariants,
            IceCubeScaleWhenFrozen = IceCubeScaleWhenFrozen,
            IceCubeLocalPositionWhenFrozen = IceCubeLocalPositionWhenFrozen,
            EmoticonLocalPosition = EmoticonLocalPosition
        };
    }
}
using UnityEngine;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Api.Leaves.AnimIdRendering;

public sealed class AnimIdStandardRendering : AnimIdRenderingScheme
{
    public AnimIdStandardRendering(
        AnimIdController? defaultAnimatorController,
        IAssetLoader<GameObject>? modelPrefabLoader)
        : base(defaultAnimatorController, modelPrefabLoader)
    {
    }
}
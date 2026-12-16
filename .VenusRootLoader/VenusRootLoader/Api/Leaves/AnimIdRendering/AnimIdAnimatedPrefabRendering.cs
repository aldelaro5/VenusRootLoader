using UnityEngine;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Api.Leaves.AnimIdRendering;

public sealed class AnimIdAnimatedPrefabRendering : AnimIdRenderingScheme
{
    public AnimIdController AnimatorController
    {
        get => Controller!;
        set => Controller = value;
    }

    public IAssetLoader<GameObject> ModelPrefabLoader
    {
        get => ModelPrefab!;
        set => ModelPrefab = value;
    }

    public bool ForceDisableBackAnimstates
    {
        get => NoBackAnimstates;
        set => NoBackAnimstates = value;
    }

    public AnimIdAnimatedPrefabRendering(AnimIdController controller, IAssetLoader<GameObject> modelPrefabLoader)
        : base(controller, modelPrefabLoader)
    {
    }
}
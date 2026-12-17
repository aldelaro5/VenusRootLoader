using UnityEngine;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Api.Leaves.AnimIdRendering;

public closed class AnimIdRenderingScheme
{
    public AnimIdController? Controller { get; }
    public IAssetLoader<GameObject>? ModelPrefabLoader { get; }

    protected AnimIdRenderingScheme(AnimIdController? controller, IAssetLoader<GameObject>? modelPrefabLoader)
    {
        Controller = controller;
        ModelPrefabLoader = modelPrefabLoader;
    }
}
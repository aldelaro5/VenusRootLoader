using UnityEngine;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.Api.Unity.AnimatorController;

namespace VenusRootLoader.Api.Leaves.AnimIdRendering;

public closed class AnimIdRenderingScheme
{
    internal IAssetLoader<GameObject>? ModelPrefab { get; set; }
    internal AnimIdController? Controller { get; set; }

    protected AnimIdRenderingScheme(AnimIdController? controller, IAssetLoader<GameObject>? modelPrefab)
    {
        Controller = controller;
        ModelPrefab = modelPrefab;
    }
}
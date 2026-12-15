using UnityEngine;
using VenusRootLoader.Api.Unity;

namespace VenusRootLoader.Api.Leaves.AnimIdRendering;

public sealed class AnimIdObjectPrefabRendering : AnimIdRenderingScheme
{
    public IAssetLoader<GameObject> ModelPrefabLoader
    {
        get => ModelPrefab!;
        set => ModelPrefab = value;
    }

    public AnimIdObjectPrefabRendering(IAssetLoader<GameObject>? modelPrefab)
        : base(null, modelPrefab)
    {
    }
}
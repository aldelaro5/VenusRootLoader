using UnityEngine;
using VenusRootLoader.Api.Unity;

namespace VenusRootLoader.Api.Leaves.AnimIdRendering;

public sealed class AnimIdStaticSpriteRendering : AnimIdRenderingScheme
{
    public IAssetLoader<Sprite> StartingSpriteLoader { get; set; }

    public AnimIdStaticSpriteRendering(IAssetLoader<Sprite> startingSpriteLoader)
        : base(null, null)
    {
        StartingSpriteLoader = startingSpriteLoader;
    }
}
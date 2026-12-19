using UnityEngine;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Registry;
using VenusRootLoader.Utility;
using Object = UnityEngine.Object;

namespace VenusRootLoader.Patching.Resources.PrefabPatchers;

internal sealed class ObjectPrefabLeafPatcher : IPrefabPatcher
{
    private readonly ILeavesRegistry<AnimIdLeaf> _animIdsRegistry;

    public ObjectPrefabLeafPatcher(string[] subPaths, ILeavesRegistry<AnimIdLeaf> animIdsRegistry)
    {
        SubPaths = subPaths;
        _animIdsRegistry = animIdsRegistry;
    }

    public string[] SubPaths { get; }

    public Object PatchPrefab(string path, Object original)
    {
        string objectName = path
            .Replace(ResourcesPaths.PrefabsObjectsDirectory, string.Empty)
            .Replace("/", string.Empty);
        if (!_animIdsRegistry.TryGetByEffectiveId(objectName, out AnimIdLeaf? animIdLeaf)
            || animIdLeaf.AnimationRenderingScheme.ModelPrefabLoader is null)
        {
            return original;
        }

        GameObject modelPrefab = animIdLeaf.AnimationRenderingScheme.ModelPrefabLoader.LoadAsset();
        return modelPrefab;
    }
}
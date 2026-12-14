using VenusRootLoader.Utility;
using Object = UnityEngine.Object;

namespace VenusRootLoader.Patching.Resources.PrefabPatchers;

/// <summary>
/// An <see cref="IResourcesTypePatcher{TObject}"/> that patches prefabs assets (which are Unity <see cref="Object"/>).
/// It mainly dispatches the actual patching to any concerned <see cref="IPrefabPatcher"/> depending on the resource path.
/// </summary>
internal sealed class RootPrefabPatcher : IResourcesTypePatcher<Object>
{
    private readonly Dictionary<string, IPrefabPatcher> _prefabPatchers =
        new(StringComparer.OrdinalIgnoreCase);

    public RootPrefabPatcher(IEnumerable<IPrefabPatcher> prefabPatchers)
    {
        foreach (IPrefabPatcher textAssetPatcher in prefabPatchers)
        {
            foreach (string subPath in textAssetPatcher.SubPaths)
                _prefabPatchers.Add(subPath, textAssetPatcher);
        }
    }

    public Object PatchResource(string path, Object original)
    {
        if (!path.StartsWith(ResourcesPaths.RootPrefabsPathPrefix, StringComparison.OrdinalIgnoreCase))
            return original;

        string prefabSubpath = path[ResourcesPaths.RootPrefabsPathPrefix.Length..];
        if (_prefabPatchers.TryGetValue(prefabSubpath, out IPrefabPatcher specificPrefabPatcher))
            return specificPrefabPatcher.PatchPrefab(prefabSubpath, original);

        int lastIndexSlash = prefabSubpath.LastIndexOf('/');
        if (lastIndexSlash == -1)
            return original;

        string subpath = prefabSubpath[..lastIndexSlash];
        if (_prefabPatchers.TryGetValue(subpath, out IPrefabPatcher prefabPatcher))
            return prefabPatcher.PatchPrefab(prefabSubpath, original);

        return original;
    }
}
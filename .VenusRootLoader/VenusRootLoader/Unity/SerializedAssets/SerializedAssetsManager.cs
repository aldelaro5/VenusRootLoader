using AssetsTools.NET;
using AssetsTools.NET.Extra;
using System.IO.Abstractions;
using VenusRootLoader.Api;

namespace VenusRootLoader.Unity.SerializedAssets;

internal sealed partial class SerializedAssetsManager : ISerializedAssetsManager
{
    private readonly GameExecutionContext _gameExecutionContext;
    private readonly BudLoaderContext _budLoaderContext;
    private readonly IFileSystem _fileSystem;
    private readonly Crc32Cache _crc32Cache;

    public AssetsManager AssetsManager { get; } = new()
    {
        UseTemplateFieldCache = true,
        UseMonoTemplateFieldCache = true,
        UseRefTypeManagerCache = true,
        UseQuickLookup = true
    };

    public AssetsFileInstance ResourcesAssetsFileInstance { get; }
    public AssetsFileInstance GlobalManagersAssetsFileInstance { get; }

    public Dictionary<string, List<long>> ResourcesPathIdByResourcesPath { get; } =
        new(StringComparer.InvariantCultureIgnoreCase);

    public Dictionary<long, string> ResourcesPathByPathId { get; } = [];

    public SerializedAssetsManager(
        GameExecutionContext gameExecutionContext,
        BudLoaderContext budLoaderContext,
        IFileSystem fileSystem,
        Crc32Cache crc32Cache)
    {
        _gameExecutionContext = gameExecutionContext;
        _budLoaderContext = budLoaderContext;
        _fileSystem = fileSystem;
        _crc32Cache = crc32Cache;

        string gameBundlePath = _fileSystem.Path.Combine(_gameExecutionContext.DataDir, "data.unity3d");
        string gameManagedDirectoryPath = _fileSystem.Path.Combine(_gameExecutionContext.DataDir, "Managed");
        string classDataTpkPath = _fileSystem.Path.Combine(_budLoaderContext.LoaderPath, "classdata.tpk");
        AssetsManager.LoadClassPackage(classDataTpkPath);

        BundleFileInstance bundleInstance = AssetsManager.LoadBundleFile(gameBundlePath);
        ResourcesAssetsFileInstance = AssetsManager.LoadAssetsFileFromBundle(bundleInstance, "resources.assets");
        GlobalManagersAssetsFileInstance =
            AssetsManager.LoadAssetsFileFromBundle(bundleInstance, "globalgamemanagers.assets");
        AssetsFileInstance globalManagersFileInstance =
            AssetsManager.LoadAssetsFileFromBundle(bundleInstance, "globalgamemanagers");

        AssetsManager.LoadClassDatabaseFromPackage(globalManagersFileInstance.file.Metadata.UnityVersion);
        AssetsManager.MonoTempGenerator = new MonoCecilTempGenerator(gameManagedDirectoryPath);

        AssetFileInfo resourceManager =
            globalManagersFileInstance.file.GetAssetsOfType(AssetClassID.ResourceManager)[0];
        AssetTypeValueField resourceManagerBaseField =
            AssetsManager.GetBaseField(globalManagersFileInstance, resourceManager);
        AssetTypeValueField resourcesContainers = resourceManagerBaseField["m_Container.Array"];
        foreach (AssetTypeValueField resourceContainer in resourcesContainers)
        {
            string path = resourceContainer[0].AsString;
            AssetPPtr pPtr = AssetPPtr.FromField(resourceContainer[1]);
            if (ResourcesPathIdByResourcesPath.TryGetValue(path, out List<long> pathIds))
                pathIds.Add(pPtr.PathId);
            else
                ResourcesPathIdByResourcesPath[path] = [pPtr.PathId];

            ResourcesPathByPathId[pPtr.PathId] = path;
        }

        _crc32Cache.Init(AssetsManager, ResourcesAssetsFileInstance);
    }

    public void Dispose()
    {
        AssetsManager.UnloadAll(true);
    }
}
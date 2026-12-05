using AssetsTools.NET.Extra;
using System.IO.Abstractions;
using VenusRootLoader.Api;

namespace VenusRootLoader.Unity;

internal interface IGameAssetBundleManager
{
    AssetsManager AssetsManager { get; }
    AssetsFileInstance ResourcesAssetsFileInstance { get; }
    AssetsFileInstance GlobalManagersAssetsFileInstance { get; }
}

// TODO: UnloadAll when possible
internal sealed class GameAssetBundleManager : IGameAssetBundleManager
{
    private readonly GameExecutionContext _gameExecutionContext;
    private readonly BudLoaderContext _budLoaderContext;
    private readonly IFileSystem _fileSystem;

    public AssetsManager AssetsManager { get; } = new()
    {
        UseTemplateFieldCache = true,
        UseMonoTemplateFieldCache = true,
        UseRefTypeManagerCache = true,
        UseQuickLookup = true
    };

    public AssetsFileInstance ResourcesAssetsFileInstance { get; }
    public AssetsFileInstance GlobalManagersAssetsFileInstance { get; }

    public GameAssetBundleManager(
        GameExecutionContext gameExecutionContext,
        BudLoaderContext budLoaderContext,
        IFileSystem fileSystem)
    {
        _gameExecutionContext = gameExecutionContext;
        _budLoaderContext = budLoaderContext;
        _fileSystem = fileSystem;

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
    }
}
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using CommunityToolkit.Diagnostics;
using Microsoft.Extensions.Logging;
using System.IO.Abstractions;
using VenusRootLoader.Api;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Registry;
using VenusRootLoader.Utility;

namespace VenusRootLoader.Unity.SerializedAssets;

using AssetPPtrWithDependencies = (AssetPPtr mainAsset, HashSet<AssetPPtr> dependencies);

// This partial part handles anything that's not strictly related to assets serialization or deserialization logic.
internal sealed partial class SerializedAssetsManager : ISerializedAssetsManager
{
    // These were calculated from looking at the ones in the base game, and they were found to always match the real numbers.
    private const uint BaseControllerSize = 592;
    private const uint AnimstateWithClipSize = 296;
    private const uint AnimstateWithoutClipSize = 144;
    private const uint AnimationTransitionBaseSize = 80;
    private const uint AnimationTransitionConditionSize = 32;
    private const uint AnimationParameterBoolSize = 17;
    private const uint AnimationParameterNonBoolSize = 20;

    private const uint MuscleClipBaseSize = 2528;

    private const string ResourcesAssetsFileName = "resources.assets";
    private const string GeneratedAssetBundleFileName = "VenusRootLoader";
    private const string GeneratedAssetsFileName = "VenusRootLoader.assets";

    private Dictionary<AssetsFileInstance, int> ExternalsFileIds { get; } = [];

    private readonly BudLoaderContext _budLoaderContext;
    private readonly IFileSystem _fileSystem;
    private readonly ILogger<SerializedAssetsManager> _logger;
    private readonly MonoScriptCache _monoScriptCache;
    private readonly ILeavesRegistry<AnimIdLeaf> _animIdLeavesRegistry;

    private AssetsFileInstance VenusRootLoaderAssetsFileInstance { get; }
    private AssetBundleFile VenusRootLoaderAssetBundleFile { get; }

    // Used to easily create AnimatorControllers from scratch.
    private AssetTypeValueField ControllerPrototype { get; }

    // Used to easily create AnimationClips from scratch.
    private AssetTypeValueField ClipPrototype { get; }

    // Used as part of the creation of AnimationClips since only one of its field can change.
    private AssetTypeValueField BlendTreeConstantPrototype { get; }

    public AssetsManager AssetsManager { get; } = new()
    {
        UseTemplateFieldCache = true,
        UseMonoTemplateFieldCache = true,
        UseRefTypeManagerCache = true,
        UseQuickLookup = true
    };

    public Crc32Cache Crc32Cache { get; }

    public AssetsFileInstance ResourcesAssetsFileInstance { get; }
    private AssetsFileInstance GlobalManagersAssetsFileInstance { get; }

    public Dictionary<string, List<long>> ResourcesPathIdByResourcesPath { get; } =
        new(StringComparer.InvariantCultureIgnoreCase);

    public HashSet<string> ObjectPrefabsResourcesPaths { get; } = new(StringComparer.InvariantCultureIgnoreCase);

    // Similar mapping to ResourcesAssetsFileInstance, but for CAB's m_Container.
    private Dictionary<AssetsFileInstance, Dictionary<string, List<long>>> CustomAssetBundlesContainers { get; } = [];

    private Dictionary<long, string> ResourcesPathByPathId { get; } = [];

    // Holds for a given asset in the generated bundle, its main asset PPtr and dependencies PPtr so it can be used to finalize
    // the bundle on Dispose.
    private Dictionary<string, AssetPPtrWithDependencies> BundleContainer { get; } =
        new(StringComparer.InvariantCultureIgnoreCase);

    // 0 can't be used and 1 is reserved for the AssetBundle asset so it starts at 2.
    private long _nextPathId = 2;

    public SerializedAssetsManager(
        GameExecutionContext gameExecutionContext,
        BudLoaderContext budLoaderContext,
        IFileSystem fileSystem,
        ILogger<SerializedAssetsManager> logger,
        Crc32Cache crc32Cache,
        MonoScriptCache monoScriptCache,
        ILeavesRegistry<AnimIdLeaf> animIdLeavesRegistry)
    {
        _budLoaderContext = budLoaderContext;
        _fileSystem = fileSystem;
        _logger = logger;
        _monoScriptCache = monoScriptCache;
        _animIdLeavesRegistry = animIdLeavesRegistry;
        Crc32Cache = crc32Cache;

        _logger.LogInformation("Preparing AssetsTools.NET and the asset bundle...");

        string gameBundlePath = _fileSystem.Path.Combine(gameExecutionContext.DataDir, "data.unity3d");
        string gameManagedDirectoryPath = _fileSystem.Path.Combine(gameExecutionContext.DataDir, "Managed");
        string classDataTpkPath = _fileSystem.Path.Combine(_budLoaderContext.LoaderPath, "classdata.tpk");

        AssetsManager.LoadClassPackage(classDataTpkPath);

        BundleFileInstance bundleInstance = AssetsManager.LoadBundleFile(gameBundlePath);
        ResourcesAssetsFileInstance = AssetsManager.LoadAssetsFileFromBundle(bundleInstance, ResourcesAssetsFileName);
        GlobalManagersAssetsFileInstance =
            AssetsManager.LoadAssetsFileFromBundle(bundleInstance, "globalgamemanagers.assets");
        AssetsFileInstance globalManagersFileInstance =
            AssetsManager.LoadAssetsFileFromBundle(bundleInstance, "globalgamemanagers");

        AssetsManager.LoadClassDatabaseFromPackage(globalManagersFileInstance.file.Metadata.UnityVersion);
        AssetsManager.MonoTempGenerator = new MonoCecilTempGenerator(gameManagedDirectoryPath);

        // A lot of these fields takes dummy values for now, but will get filled later on write by AssetsTools.NET.
        AssetsFile newAssetsFile = new()
        {
            Header = new()
            {
                MetadataSize = 0,
                FileSize = 0,
                Version = ResourcesAssetsFileInstance.file.Header.Version,
                DataOffset = 0,
                Endianness = false
            },
            Metadata = new()
            {
                UnityVersion = ResourcesAssetsFileInstance.file.Metadata.UnityVersion,
                TargetPlatform = ResourcesAssetsFileInstance.file.Metadata.TargetPlatform,
                TypeTreeEnabled = ResourcesAssetsFileInstance.file.Metadata.TypeTreeEnabled,
                TypeTreeTypes =
                [
                    .. ResourcesAssetsFileInstance.file.Metadata.TypeTreeTypes
                        .Where(x => x.TypeId is (int)AssetClassID.AnimatorController
                            or (int)AssetClassID.AnimationClip),
                    ClassDatabaseToTypeTree.Convert(AssetsManager.ClassDatabase, (int)AssetClassID.AssetBundle)
                ],
                AssetInfos = [],
                ScriptTypes = [],
                Externals = [],
                RefTypes = ResourcesAssetsFileInstance.file.Metadata.RefTypes,
                UserInformation = ResourcesAssetsFileInstance.file.Metadata.UserInformation
            }
        };
        VenusRootLoaderAssetsFileInstance = AssetsManager.AddAssetsFile(newAssetsFile, GeneratedAssetsFileName);

        AddExternalFileToBundle(ResourcesAssetsFileInstance, false);
        AddExternalFileToBundle(GlobalManagersAssetsFileInstance, false);

        AssetBundleDirectoryInfo bundleDirectoryInfo = AssetBundleDirectoryInfo.Create(GeneratedAssetsFileName, true);
        bundleDirectoryInfo.SetNewData(newAssetsFile);

        VenusRootLoaderAssetBundleFile = new()
        {
            Header = new()
            {
                Signature = bundleInstance.file.Header.Signature,
                Version = bundleInstance.file.Header.Version,
                GenerationVersion = bundleInstance.file.Header.GenerationVersion,
                EngineVersion = bundleInstance.file.Header.EngineVersion,
                FileStreamHeader = new() { Flags = AssetBundleFSHeaderFlags.HasDirectoryInfo }
            },
            BlockAndDirInfo = new() { DirectoryInfos = [bundleDirectoryInfo] },
            DataIsCompressed = false
        };

        AssetFileInfo resourceManager =
            globalManagersFileInstance.file.GetAssetsOfType(AssetClassID.ResourceManager)[0];

        long pathIdBeeController = -1;
        long pathIdBeeIdleClip = -1;

        // This whole scheme pull the m_Container.Array field without pulling the rest of the ResourcesManager which
        // significantly increases performance.
        AssetTypeTemplateField templateField = AssetsManager.GetTemplateBaseField(
            globalManagersFileInstance,
            resourceManager);
        RefTypeManager refTypeManager = AssetsManager.GetRefTypeManager(globalManagersFileInstance);
        AssetsFileReader reader = GetReaderForAsset(globalManagersFileInstance, resourceManager);
        AssetTypeValueIterator iterator = new(templateField, reader, refTypeManager);
        iterator.ReadNext();
        iterator.ReadNext();
        AssetTypeValueField resourcesContainers = iterator.ReadValueField();

        foreach (AssetTypeValueField resourceContainer in resourcesContainers)
        {
            string path = resourceContainer[0].AsString;
            AssetPPtr pPtr = AssetPPtr.FromField(resourceContainer[1]);
            if (ResourcesPathIdByResourcesPath.TryGetValue(path, out List<long> pathIds))
                pathIds.Add(pPtr.PathId);
            else
                ResourcesPathIdByResourcesPath[path] = [pPtr.PathId];

            ResourcesPathByPathId[pPtr.PathId] = path;

            if (path.StartsWith(
                    $"{ResourcesPaths.RootPrefabsPathPrefix}{ResourcesPaths.PrefabsObjectsDirectory}",
                    StringComparison.InvariantCultureIgnoreCase))
            {
                ObjectPrefabsResourcesPaths.Add(path);
            }

            // We use these as templates for our prototypes. They are core enough to the game that they should always be there.
            if (path == "animationcontrollers/bee/bee")
                pathIdBeeController = pPtr.PathId;
            else if (path == "animationcontrollers/bee/idle")
                pathIdBeeIdleClip = pPtr.PathId;
        }

        AssetTypeValueField beeController = AssetsManager.GetBaseField(
            ResourcesAssetsFileInstance,
            pathIdBeeController);
        // Needs to be cloned so we don't modify the real one.
        AssetTypeValueField beeControllerClone = beeController.Clone();
        // Needs to be cloned so we don't modify the real one.
        BlendTreeConstantPrototype = MakeBlendTreeConstantPrototype(beeControllerClone).Clone();
        ControllerPrototype = MakeControllerPrototype(beeControllerClone);

        AssetTypeValueField beeIdleClipBaseField = AssetsManager.GetBaseField(
            ResourcesAssetsFileInstance,
            pathIdBeeIdleClip);
        // Needs to be cloned so we don't modify the real one.
        ClipPrototype = MakeClipPrototype(beeIdleClipBaseField.Clone());

        Crc32Cache.AddAssetsFileToCache(AssetsManager, ResourcesAssetsFileInstance);
        _monoScriptCache.Init(
            AssetsManager,
            GlobalManagersAssetsFileInstance,
            ExternalsFileIds[GlobalManagersAssetsFileInstance]);

        _logger.LogInformation("Done");
    }

    private static AssetsFileReader GetReaderForAsset(
        AssetsFileInstance assetsFileInstance,
        AssetFileInfo assetFileInfo)
    {
        Stream baseStream = assetsFileInstance.file.Reader.BaseStream;
        SegmentStream segStream = new(
            baseStream,
            assetFileInfo.GetAbsoluteByteOffset(assetsFileInstance.file),
            assetFileInfo.ByteSize);
        AssetsFileReader assetsFileReader = new(segStream);
        return assetsFileReader;
    }

    public AssetsFileInstance GetAssetsFileInstanceFromBundlePath(string bundlePath)
    {
        BundleFileInstance bundleFileInstance = AssetsManager.LoadBundleFile(bundlePath);
        return AssetsManager.LoadAssetsFileFromBundle(bundleFileInstance, 0);
    }

    public List<long> GetPathIdsFromNamedAssetInCab(
        AssetsFileInstance fileInstance,
        string assetPathInBundle)
    {
        if (!CustomAssetBundlesContainers.TryGetValue(
                fileInstance,
                out Dictionary<string, List<long>> containerMapping))
        {
            // This is an assumption done by Unity.
            AssetFileInfo assetBundleFile = fileInstance.file.GetAssetInfo(1);
            if (assetBundleFile.TypeId != (int)AssetClassID.AssetBundle)
            {
                ThrowHelper.ThrowFormatException(
                    $"The asset bundle at {fileInstance.parentBundle.path} is invalid because it does not contain an " +
                    $"AssetBundle asset at path id 1.");
            }

            AssetTypeValueField assetBundle = AssetsManager.GetBaseField(fileInstance, assetBundleFile);
            AssetTypeValueField container = assetBundle["m_Container"]["Array"];
            containerMapping = new(StringComparer.InvariantCultureIgnoreCase);
            foreach (AssetTypeValueField assetInBundle in container)
            {
                string path = assetInBundle["first"].AsString;
                long pathId = assetInBundle["second"]["asset"]["m_PathID"].AsLong;
                if (!containerMapping.TryGetValue(path, out List<long> pathIds))
                {
                    pathIds = [pathId];
                    containerMapping.Add(path, pathIds);
                }
                else
                {
                    pathIds.Add(pathId);
                }
            }

            CustomAssetBundlesContainers.Add(fileInstance, containerMapping);
        }

        if (!containerMapping.TryGetValue(assetPathInBundle, out List<long> assetPathIds))
        {
            ThrowHelper.ThrowArgumentException(
                nameof(assetPathInBundle),
                $"No such asset exists in this bundle at {assetPathInBundle}");
        }

        return assetPathIds;
    }

    private int AddExternalFileToBundle(AssetsFileInstance fileInstance, bool isCab)
    {
        int fileId = ExternalsFileIds.Count + 1;
        ExternalsFileIds.Add(fileInstance, fileId);
        // This is how Unity expects external paths to work.
        string externalName = isCab
            ? $"archive:/{fileInstance.parentBundle.file.BlockAndDirInfo.DirectoryInfos[0].Name}/{fileInstance.name}"
            : fileInstance.name;
        VenusRootLoaderAssetsFileInstance.file.Metadata.Externals.Add(
            new()
            {
                VirtualAssetPathName = "",
                Guid = default,
                Type = AssetsFileExternalType.Normal,
                PathName = externalName
            });

        return fileId;
    }

    private static AssetTypeValueField MakeBlendTreeConstantPrototype(AssetTypeValueField beeControllerClone)
    {
        return beeControllerClone["m_Controller"]["m_StateMachineArray"]["Array"][0]["data"]
            ["m_StateConstantArray"]["Array"][0]["data"]
            ["m_BlendTreeConstantArray"]["Array"][0];
    }

    private static AssetTypeValueField MakeControllerPrototype(AssetTypeValueField controllerBaseField)
    {
        controllerBaseField["m_Name"].AsString = "";
        controllerBaseField["m_TOS"]["Array"].Children.Clear();
        controllerBaseField["m_ControllerSize"].AsUInt = BaseControllerSize;
        AssetTypeValueField controller = controllerBaseField["m_Controller"];
        controller["m_Values"]["data"]["m_ValueArray"]["Array"].Children.Clear();
        AssetTypeValueField defaultValuesData = controller["m_DefaultValues"]["data"];
        defaultValuesData["m_FloatValues"]["Array"].Children.Clear();
        defaultValuesData["m_IntValues"]["Array"].Children.Clear();
        defaultValuesData["m_BoolValues"]["Array"].Children.Clear();
        controller["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"].Children.Clear();
        controllerBaseField["m_AnimationClips"]["Array"].Children.Clear();
        return controllerBaseField;
    }

    private static AssetTypeValueField MakeClipPrototype(AssetTypeValueField clipBaseField)
    {
        clipBaseField["m_Name"].AsString = "";
        clipBaseField["m_MuscleClipSize"].AsUInt = 0;
        clipBaseField["m_HasGenericRootTransform"].AsBool = false;
        clipBaseField["m_Events"]["Array"].Children.Clear();

        AssetTypeValueField clipBindings = clipBaseField["m_ClipBindingConstant"];
        clipBindings["genericBindings"]["Array"].Children.Clear();
        clipBindings["pptrCurveMapping"]["Array"].Children.Clear();

        AssetTypeValueField muscleClip = clipBaseField["m_MuscleClip"];
        AssetTypeValueField averageSpeed = muscleClip["m_AverageSpeed"];
        averageSpeed["x"].AsFloat = float.NaN;
        averageSpeed["y"].AsFloat = float.NaN;
        averageSpeed["z"].AsFloat = float.NaN;
        muscleClip["m_StopTime"].AsFloat = 0f;
        muscleClip["m_AverageAngularSpeed"].AsFloat = float.NaN;
        muscleClip["m_ValueArrayDelta"]["Array"].Children.Clear();
        muscleClip["m_LoopTime"].AsBool = true;

        AssetTypeValueField clipData = muscleClip["m_Clip"]["data"];
        AssetTypeValueField streamedClip = clipData["m_StreamedClip"];
        streamedClip["data"]["Array"].Children.Clear();
        streamedClip["curveCount"].AsUInt = 0;

        clipData["m_ConstantClip"]["data"]["Array"].Children.Clear();

        AssetTypeValueField denseClip = clipData["m_DenseClip"];
        denseClip["m_FrameCount"].AsInt = 0;
        denseClip["m_SampleRate"].AsFloat = 0;
        denseClip["m_BeginTime"].AsFloat = 0;
        return clipBaseField;
    }

    public void Dispose()
    {
        _logger.LogInformation("Serializing and finalizing the asset bundle...");
        SerializeAllControllersToAssetBundle();
        FinalizeAssetBundle();
        WriteFinalBundle(_fileSystem.Path.Combine(_budLoaderContext.LoaderPath, GeneratedAssetBundleFileName));
        _logger.LogInformation("Done");

        // This remove is needed because UnloadAll would throw instead since there's no reader associated as we never read from it.
        AssetsManager.Files.Remove(VenusRootLoaderAssetsFileInstance);
        AssetsManager.UnloadAll(true);
    }

    private void FinalizeAssetBundle()
    {
        AssetTypeValueField assetBundleAsset = AssetsManager.CreateValueBaseField(
            VenusRootLoaderAssetsFileInstance,
            (int)AssetClassID.AssetBundle);
        assetBundleAsset["m_Name"].AsString = GeneratedAssetBundleFileName;
        assetBundleAsset["m_RuntimeCompatibility"].AsUInt = 1;
        assetBundleAsset["m_AssetBundleName"].AsString = GeneratedAssetBundleFileName;
        assetBundleAsset["m_PathFlags"].AsInt = 7;

        AssetTypeValueField preloadTable = assetBundleAsset["m_PreloadTable"]["Array"];
        AssetTypeValueField container = assetBundleAsset["m_Container"]["Array"];
        int preloadIndex = 0;
        foreach (KeyValuePair<string, AssetPPtrWithDependencies> pathWithDependencies in BundleContainer)
        {
            AssetTypeValueField containerEntry = ValueBuilder.DefaultValueFieldFromArrayTemplate(container);
            containerEntry["first"].AsString = pathWithDependencies.Key.ToLowerInvariant();
            AssetTypeValueField assetInfo = containerEntry["second"];
            assetInfo["preloadIndex"].AsInt = preloadIndex;
            int preloadSize = pathWithDependencies.Value.dependencies.Count + 1;
            assetInfo["preloadSize"].AsInt = preloadSize;

            AssetPPtr pPtrMainAsset = pathWithDependencies.Value.mainAsset;
            AssetTypeValueField pPtrField = assetInfo["asset"];
            pPtrField["m_FileID"].AsInt = pPtrMainAsset.FileId;
            pPtrField["m_PathID"].AsLong = pPtrMainAsset.PathId;
            container.Children.Add(containerEntry);

            AssetTypeValueField mainPreloadTableEntry = ValueBuilder.DefaultValueFieldFromArrayTemplate(preloadTable);
            mainPreloadTableEntry["m_FileID"].AsInt = pPtrMainAsset.FileId;
            mainPreloadTableEntry["m_PathID"].AsLong = pPtrMainAsset.PathId;
            preloadTable.Children.Add(mainPreloadTableEntry);

            foreach (AssetPPtr pPtr in pathWithDependencies.Value.dependencies)
            {
                AssetTypeValueField dependencyPreloadTableEntry =
                    ValueBuilder.DefaultValueFieldFromArrayTemplate(preloadTable);
                dependencyPreloadTableEntry["m_FileID"].AsInt = pPtr.FileId;
                dependencyPreloadTableEntry["m_PathID"].AsLong = pPtr.PathId;
                preloadTable.Children.Add(dependencyPreloadTableEntry);
            }

            preloadIndex += preloadSize;
        }

        AssetFileInfo assetBundleAssetFile = AssetFileInfo.Create(
            VenusRootLoaderAssetsFileInstance.file,
            1,
            (int)AssetClassID.AssetBundle,
            AssetsManager.ClassDatabase);
        assetBundleAssetFile.SetNewData(assetBundleAsset);
        VenusRootLoaderAssetsFileInstance.file.AssetInfos.Add(assetBundleAssetFile);
    }

    private void WriteFinalBundle(string filePath)
    {
        AssetsFileWriter writer = new(filePath);
        VenusRootLoaderAssetBundleFile.Write(writer);
        writer.Close();
    }
}
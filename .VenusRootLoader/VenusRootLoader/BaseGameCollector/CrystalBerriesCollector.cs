using Microsoft.Extensions.Logging;
using MonoMod.Cil;
using MonoMod.Utils;
using System.Reflection;
using VenusRootLoader.Api.BaseGameLeaves;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Patching.Resources.TextAssetPatchers.Parsers;
using VenusRootLoader.Registry;
using VenusRootLoader.Utility;

namespace VenusRootLoader.BaseGameCollector;

internal sealed class CrystalBerriesCollector : IBaseGameCollector
{
    private readonly Dictionary<int, string[]> _fortuneTeller0LanguageData =
        RootCollector.ReadLocalizedTestAssetLines(
            ResourcesPaths.DataLocalizedCrystalBerryFortuneTellerHintsPathSuffix);

    private readonly ILogger<CrystalBerriesCollector> _logger;
    private readonly ILeavesRegistry<CrystalBerryLeaf> _crystalBerriesRegistry;
    private readonly ILocalizedTextAssetParser<CrystalBerryLeaf> _crystalBerryLanguageDataSerializer;

    public CrystalBerriesCollector(
        ILogger<CrystalBerriesCollector> logger,
        ILocalizedTextAssetParser<CrystalBerryLeaf> crystalBerryLanguageDataSerializer,
        ILeavesRegistry<CrystalBerryLeaf> crystalBerriesRegistry)
    {
        _logger = logger;
        _crystalBerryLanguageDataSerializer = crystalBerryLanguageDataSerializer;
        _crystalBerriesRegistry = crystalBerriesRegistry;
    }

    public void CollectBaseGameData()
    {
        int crystalBerriesAmount = CollectCrystalBerriesAmount();
        for (int i = 0; i < crystalBerriesAmount; i++)
        {
            CrystalBerry crystalBerry = (CrystalBerry)i;
            CrystalBerryLeaf crystalBerryLeaf = _crystalBerriesRegistry.RegisterExisting(i, crystalBerry.ToString());
            for (int j = 0; j < RootCollector.LanguageDisplayNames.Length; j++)
            {
                _crystalBerryLanguageDataSerializer.FromTextAssetSerializedString(
                    ResourcesPaths.DataLocalizedCrystalBerryFortuneTellerHintsPathSuffix,
                    j,
                    _fortuneTeller0LanguageData[j][i],
                    crystalBerryLeaf);
            }
        }

        RootCollector.LogCollectedAmount(_logger, _crystalBerriesRegistry, crystalBerriesAmount);
    }

    // The amount of crystal berries isn't straight forward to figure out because it's not declared in a dedicated way.
    // The best heuristic is to find the length that crystalbflags gets initalized at in SetVariables.
    private static int CollectCrystalBerriesAmount()
    {
        int crystalBerriesAmount = 0;

        MethodInfo setVariableMethod = typeof(MainManager).MethodByName(nameof(MainManager.SetVariables))!;
        using DynamicMethodDefinition dmd = new(setVariableMethod);
        ILContext context = new(dmd.Definition);
        ILCursor cursor = new(context);

        cursor
            .GotoNext(i => i.MatchStfld<MainManager>(nameof(MainManager.crystalbflags)))
            .GotoPrev(i => i.MatchLdcI4(out crystalBerriesAmount));
        return crystalBerriesAmount;
    }
}
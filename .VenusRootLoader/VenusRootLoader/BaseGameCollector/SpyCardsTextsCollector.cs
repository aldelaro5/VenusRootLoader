using Microsoft.Extensions.Logging;
using VenusRootLoader.Api.BaseGameLeaves;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Patching.Resources.TextAssetPatchers.Parsers;
using VenusRootLoader.Registry;
using VenusRootLoader.Utility;

namespace VenusRootLoader.BaseGameCollector;

internal sealed class SpyCardsTextsCollector : IBaseGameCollector
{
    private readonly Dictionary<int, string[]> _spyCardsTextsLanguageData =
        RootCollector.ReadLocalizedTestAssetLines(ResourcesPaths.DataLocalizedSpyCardsTextsPathSuffix);

    private readonly ILogger<SpyCardsTextsCollector> _logger;
    private readonly ILeavesRegistry<SpyCardsTextLeaf> _spyCardsTextsRegistry;
    private readonly ILocalizedTextAssetParser<SpyCardsTextLeaf> _spyCardsTextLocalizedTextAssetParser;

    public SpyCardsTextsCollector(
        ILogger<SpyCardsTextsCollector> logger,
        ILocalizedTextAssetParser<SpyCardsTextLeaf> spyCardsTextLocalizedTextAssetParser,
        ILeavesRegistry<SpyCardsTextLeaf> spyCardsTextsRegistry)
    {
        _logger = logger;
        _spyCardsTextLocalizedTextAssetParser = spyCardsTextLocalizedTextAssetParser;
        _spyCardsTextsRegistry = spyCardsTextsRegistry;
    }

    public void CollectBaseGameData()
    {
        int spyCardsTextsAmount = _spyCardsTextsLanguageData.Values.First().Length;
        for (int i = 0; i < spyCardsTextsAmount; i++)
        {
            SpyCardsText spyCardsText = (SpyCardsText)i;
            SpyCardsTextLeaf spyCardsTextLeaf = _spyCardsTextsRegistry.RegisterExisting(i, spyCardsText.ToString());
            for (int j = 0; j < RootCollector.LanguageDisplayNames.Length; j++)
            {
                _spyCardsTextLocalizedTextAssetParser.FromTextAssetSerializedString(
                    ResourcesPaths.DataLocalizedSpyCardsTextsPathSuffix,
                    j,
                    _spyCardsTextsLanguageData[j][i],
                    spyCardsTextLeaf);
            }
        }

        RootCollector.LogCollectedAmount(_logger, _spyCardsTextsRegistry, spyCardsTextsAmount);
    }
}
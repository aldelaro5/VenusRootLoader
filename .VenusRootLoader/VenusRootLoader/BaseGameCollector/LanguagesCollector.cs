using Microsoft.Extensions.Logging;
using VenusRootLoader.Api.BaseGameLeaves;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Registry;

namespace VenusRootLoader.BaseGameCollector;

internal sealed class LanguagesCollector : IBaseGameCollector
{
    private static readonly List<string> LanguagesDisplayNames = MainManager.languagenames.ToList();

    private readonly ILogger<LanguagesCollector> _logger;
    private readonly ILeavesRegistry<LanguageLeaf> _leavesRegistry;

    public LanguagesCollector(ILogger<LanguagesCollector> logger, ILeavesRegistry<LanguageLeaf> leavesRegistry)
    {
        _logger = logger;
        _leavesRegistry = leavesRegistry;
    }

    public void CollectBaseGameData()
    {
        for (int i = 0; i < LanguagesDisplayNames.Count; i++)
        {
            Language language = (Language)i;
            _leavesRegistry.RegisterExisting(i, language.ToString());
        }

        RootCollector.LogCollectedAmount(_logger, _leavesRegistry, LanguagesDisplayNames.Count);
    }
}
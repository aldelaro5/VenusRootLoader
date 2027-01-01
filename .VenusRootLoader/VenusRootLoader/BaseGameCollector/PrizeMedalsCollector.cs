using CommunityToolkit.Diagnostics;
using Microsoft.Extensions.Logging;
using Mono.Cecil;
using MonoMod.Cil;
using MonoMod.Utils;
using System.Reflection;
using VenusRootLoader.Api.BaseGameLeaves;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Registry;
using VenusRootLoader.Utility;

namespace VenusRootLoader.BaseGameCollector;

internal sealed class PrizeMedalsCollector : IBaseGameCollector
{
    private readonly ILogger<PrizeMedalsCollector> _logger;
    private readonly ILeavesRegistry<PrizeMedalLeaf> _prizeMedalsRegistry;
    private readonly ILeavesRegistry<MedalLeaf> _medalsRegistry;
    private readonly ILeavesRegistry<FlagvarLeaf> _flagvarsRegistry;
    private readonly IAssemblyCSharpDataCollector _assemblyCSharpDataCollector;

    public PrizeMedalsCollector(
        ILogger<PrizeMedalsCollector> logger,
        ILeavesRegistry<PrizeMedalLeaf> prizeMedalsRegistry,
        ILeavesRegistry<MedalLeaf> medalsRegistry,
        ILeavesRegistry<FlagvarLeaf> flagvarsRegistry,
        IAssemblyCSharpDataCollector assemblyCSharpDataCollector)
    {
        _logger = logger;
        _prizeMedalsRegistry = prizeMedalsRegistry;
        _medalsRegistry = medalsRegistry;
        _flagvarsRegistry = flagvarsRegistry;
        _assemblyCSharpDataCollector = assemblyCSharpDataCollector;
    }

    public void CollectBaseGameData()
    {
        IMetadataTokenProvider tokenPrizeIds = null!;
        IMetadataTokenProvider tokenPrizeFlags = null!;
        IMetadataTokenProvider tokenPrizeEnemyIds = null!;

        MethodInfo setVariableMethod = typeof(MainManager).MethodByName(nameof(MainManager.SetVariables))!;
        using DynamicMethodDefinition dmd = new(setVariableMethod);
        ILContext context = new(dmd.Definition);
        ILCursor cursor = new(context);

        cursor
            .GotoNext(i => i.MatchStfld<MainManager>(nameof(MainManager.prizeids)))
            .GotoPrev(i => i.MatchLdtoken(out tokenPrizeIds!))
            .Goto(0)
            .GotoNext(i => i.MatchStfld<MainManager>(nameof(MainManager.prizeflags)))
            .GotoPrev(i => i.MatchLdtoken(out tokenPrizeFlags!))
            .Goto(0)
            .GotoNext(i => i.MatchStfld<MainManager>(nameof(MainManager.prizeenemyids)))
            .GotoPrev(i => i.MatchLdtoken(out tokenPrizeEnemyIds!));

        FieldInfo prizeIdsField = ((FieldReference)tokenPrizeIds).ResolveReflection();
        FieldInfo prizeFlagsField = ((FieldReference)tokenPrizeFlags).ResolveReflection();
        FieldInfo prizeEnemyIdsField = ((FieldReference)tokenPrizeEnemyIds).ResolveReflection();
        // The medal game ids of the prize medals indexed by prize medal game id.
        int[] prizeIds =
            _assemblyCSharpDataCollector.ReadIntArrayFromPrivateImplementationDetailField(prizeIdsField);
        // The bound flag ids of the prize medals indexed by prize medal game id.
        int[] prizeFlags =
            _assemblyCSharpDataCollector.ReadIntArrayFromPrivateImplementationDetailField(prizeFlagsField);
        // The displayed enemy game ids of the prize medals indexed by prize medal game id.
        // NOTE: It's possible this is negative for the special "Explorer Duo" string
        int[] prizeEnemyIds =
            _assemblyCSharpDataCollector.ReadIntArrayFromPrivateImplementationDetailField(prizeEnemyIdsField);

        Guard.IsTrue(prizeIds.Length == prizeFlags.Length);
        Guard.IsTrue(prizeFlags.Length == prizeEnemyIds.Length);

        for (int i = 0; i < prizeIds.Length; i++)
        {
            PrizeMedal prizeMedal = (PrizeMedal)i;
            PrizeMedalLeaf prizeMedalLeaf = _prizeMedalsRegistry.RegisterExisting(i, prizeMedal.ToString());
            prizeMedalLeaf.Medal = _medalsRegistry.GetByGameId(prizeIds[i]);
            prizeMedalLeaf.Flagvar = _flagvarsRegistry.GetByGameId(prizeFlags[i]);
            prizeMedalLeaf.DisplayedEnemyGameId = prizeEnemyIds[i];
        }

        RootCollector.LogCollectedAmount(_logger, _prizeMedalsRegistry, prizeIds.Length);
    }
}
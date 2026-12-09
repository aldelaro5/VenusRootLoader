using Microsoft.Extensions.Logging;
using VenusRootLoader.Patching;
using VenusRootLoader.Unity.SerializedAssets;

// ReSharper disable UnusedMember.Global

namespace VenusRootLoader.Api;

/// <summary>
/// A class that allows each <see cref="Bud"/> to access key <see cref="VenusRootLoader"/> APIs. Each instance is tailored
/// to each specific bud for tracking purposes.
/// </summary>
public sealed partial class Venus
{
    internal readonly string BudId;
    internal readonly IGlobalMonoBehaviourExecution GlobalMonoBehaviourExecution;
    internal readonly ISerializedAssetsManager SerializedAssetsManager;
    internal readonly ILoggerFactory LoggerFactory;
    internal readonly ILogger<Venus> Logger;

    internal Venus(
        string budId,
        IGlobalMonoBehaviourExecution globalMonoBehaviourExecution,
        ISerializedAssetsManager serializedAssetsManager,
        ILoggerFactory loggerFactory,
        ILogger<Venus> logger)
    {
        BudId = budId;
        GlobalMonoBehaviourExecution = globalMonoBehaviourExecution;
        SerializedAssetsManager = serializedAssetsManager;
        LoggerFactory = loggerFactory;
        Logger = logger;
    }
}
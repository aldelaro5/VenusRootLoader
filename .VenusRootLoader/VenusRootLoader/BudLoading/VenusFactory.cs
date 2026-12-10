using Microsoft.Extensions.Logging;
using VenusRootLoader.Api;
using VenusRootLoader.Patching;
using VenusRootLoader.Unity.SerializedAssets;
using Venus = VenusRootLoader.Api.Venus;

namespace VenusRootLoader.BudLoading;

/// <summary>
/// A service to create <see cref="Venus"/> instances tailored to each <see cref="Bud"/>.
/// </summary>
internal interface IVenusFactory : IDisposable
{
    /// <summary>
    /// Creates a <see cref="Venus"/> instance tailored to a <see cref="Bud"/>.
    /// </summary>
    /// <param name="budId">The <see cref="Bud"/>'s unique identifier.</param>
    /// <returns>The <see cref="Venus"/> instance.</returns>
    Venus CreateVenusForBud(string budId);
}

/// <inheritdoc/>
internal sealed class VenusFactory : IVenusFactory
{
    private readonly IGlobalMonoBehaviourExecution _globalMonoBehaviourExecution;
    private readonly ISerializedAssetsManager _serializedAssetsManager;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<Venus> _logger;
    private readonly List<Venus> _createdVenuses = [];

    public VenusFactory(
        IGlobalMonoBehaviourExecution globalMonoBehaviourExecution,
        ISerializedAssetsManager serializedAssetsManager,
        ILoggerFactory loggerFactory,
        ILogger<Venus> logger)
    {
        _globalMonoBehaviourExecution = globalMonoBehaviourExecution;
        _serializedAssetsManager = serializedAssetsManager;
        _loggerFactory = loggerFactory;
        _logger = logger;
    }

    public Venus CreateVenusForBud(string budId)
    {
        Venus venusForBud = new(
            budId,
            _globalMonoBehaviourExecution,
            _serializedAssetsManager,
            _loggerFactory,
            _logger);
        _createdVenuses.Add(venusForBud);
        return venusForBud;
    }

    public void Dispose()
    {
        // Needs to do this to stop referencing it and free its memory since its API is unusable from now on.
        foreach (Venus venus in _createdVenuses)
            venus.SerializedAssetsManager = null!;
    }
}
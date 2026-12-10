using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using UnityEngine;
using VenusRootLoader.BaseGameCollector;
using VenusRootLoader.Logging;
using VenusRootLoader.Patching;

[assembly: InternalsVisibleTo("VenusRootLoader.Tests")]
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]

namespace VenusRootLoader;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Global
internal static class Entry
{
    private static GameExecutionContext? _gameExecutionContext;
    private static BootstrapFunctions.BootstrapLogFn _bootstrapLog = null!;
    private static string _basePath = null!;

    internal static void Main(nint bootstrapLogFunctionPtr, nint gameExecutionContextPtr, nint basePathPtr)
    {
        try
        {
            _bootstrapLog =
                Marshal.GetDelegateForFunctionPointer<BootstrapFunctions.BootstrapLogFn>(bootstrapLogFunctionPtr);
            _gameExecutionContext = Marshal.PtrToStructure<GameExecutionContext>(gameExecutionContextPtr);
            _basePath = Marshal.PtrToStringUni(basePathPtr)!;
            IServiceProvider host = Startup.BuildServiceProvider(
                _basePath,
                _gameExecutionContext,
                new() { BootstrapLog = _bootstrapLog });

            AppDomainEventsHandler appDomainEventsHandler = host.GetRequiredService<AppDomainEventsHandler>();
            appDomainEventsHandler.InstallHandlers();

            HarmonyLogger harmonyLogger = host.GetRequiredService<HarmonyLogger>();
            harmonyLogger.InstallHarmonyLogging();

            MonoDetourLogger monoDetourLogger = host.GetRequiredService<MonoDetourLogger>();
            monoDetourLogger.InstallMonoDetourLogger();

            UnityLogger unityLogger = host.GetRequiredService<UnityLogger>();
            unityLogger.InstallManagedUnityLogger();

            // Needs to be done before the collectors due to the EnumPatcher being needed early.
            MonoDetour.Interop.HarmonyX.HarmonyXInterop.Initialize();

            IServiceScope scope = host.CreateScope();

            RootCollector gameDataCollector = scope.ServiceProvider.GetRequiredService<RootCollector>();
            gameDataCollector.CollectAndRegisterBaseGameData();

            RootPatcher patcher = scope.ServiceProvider.GetRequiredService<RootPatcher>();
            patcher.RunAllTopLevelPatchers();

            scope.Dispose();
            Resources.UnloadUnusedAssets();
        }
        catch (Exception e)
        {
            _bootstrapLog(
                "An unhandled exception occured during the loader's entrypoint: " + e,
                $"{nameof(VenusRootLoader)}.{nameof(Entry)}",
                LogLevel.Critical);
        }
    }
}
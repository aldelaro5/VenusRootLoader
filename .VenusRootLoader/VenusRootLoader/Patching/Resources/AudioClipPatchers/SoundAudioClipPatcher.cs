using Microsoft.Extensions.Logging;
using UnityEngine;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Registry;
using VenusRootLoader.Utility;

namespace VenusRootLoader.Patching.Resources.AudioClipPatchers;

/// <summary>
/// An <see cref="IAudioClipPatcher"/> that handles patching sounds from the game using the <see cref="SoundLeaf"/> registry.
/// </summary>
internal sealed class SoundAudioClipPatcher : IAudioClipPatcher
{
    private readonly ILeavesRegistry<SoundLeaf> _soundsRegistry;
    private readonly ILogger<SoundAudioClipPatcher> _logger;

    public SoundAudioClipPatcher(
        string[] subPaths,
        ILeavesRegistry<SoundLeaf> soundsRegistry,
        ILogger<SoundAudioClipPatcher> logger)
    {
        SubPaths = subPaths;
        _soundsRegistry = soundsRegistry;
        _logger = logger;
    }

    public string[] SubPaths { get; }

    public AudioClip PatchAudioClip(string path, AudioClip original)
    {
        string effectiveId = path.Replace($"{ResourcesPaths.AudioSoundsDirectory}/", string.Empty);
        if (!_soundsRegistry.TryGetByEffectiveId(effectiveId, out SoundLeaf? soundLeaf))
        {
            // The base game does this so we don't want to log since it's normal and expected.
            if (effectiveId != "Hurt")
            {
                _logger.LogWarning(
                    "No SoundLeaf with an EffectiveId of {effectiveId} exists, null will be returned.",
                    effectiveId);
            }

            return null!;
        }

        AudioClip sound = soundLeaf.Sound.LoadAsset();
        // This is important because the game may use the name to discover what sound the AudioClip is playing.
        sound.name = effectiveId;
        return sound;
    }
}
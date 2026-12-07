using UnityEngine;
using Object = UnityEngine.Object;

namespace VenusRootLoader.Patching.Resources.AnimatorControllerPatchers;

/// <summary>
/// A patcher that handles patching specific prefabs (which are Unity <see cref="Object"/>) individually given that the
/// resources path starts with any strings among a list.
/// </summary>
internal interface IAnimatorControllerPatcher
{
    /// <summary>
    /// The list of subpaths that this patcher handles. Any resources path excluding <c>AnimationControllers/</c> that starts with any
    /// element of this array will be processed by this patcher.
    /// </summary>
    string[] SubPaths { get; }

    /// <summary>
    /// Patches the original animator controller given that the game requested to load it using the resources path
    /// <paramref name="path"/>.
    /// </summary>
    /// <param name="path">The resources path the game requested to load.</param>
    /// <param name="original">The original animator controller that would be returned if the patcher wasn't present.</param>
    /// <returns>The patched animator controller asset.</returns>
    RuntimeAnimatorController PatchAnimatorController(string path, RuntimeAnimatorController original);
}
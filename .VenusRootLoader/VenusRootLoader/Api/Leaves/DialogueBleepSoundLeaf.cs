using UnityEngine;
using VenusRootLoader.Api.BaseGameLeaves;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

[ExposeFromVenus(typeof(DialogueBleepSound))]
public sealed class DialogueBleepSoundLeaf : Leaf
{
    internal DialogueBleepSoundLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId) { }

    public IAssetLoader<AudioClip> AudioClipLoader { get; set; } = null!;

    [LeafInitializeFromNew]
    internal void InitializeFromNew(IAssetLoader<AudioClip> bleepSound)
    {
        AudioClipLoader = bleepSound;
    }
}
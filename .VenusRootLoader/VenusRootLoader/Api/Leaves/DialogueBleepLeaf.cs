using UnityEngine;
using VenusRootLoader.Api.Unity;
using VenusRootLoader.SourceGenerators;

namespace VenusRootLoader.Api.Leaves;

[ExposeFromVenus(null)]
public sealed class DialogueBleepLeaf : Leaf
{
    internal DialogueBleepLeaf(int gameId, string creatorId, string namedId) : base(gameId, creatorId, namedId) { }

    public IAssetLoader<AudioClip> AudioClipLoader { get; set; } = null!;

    [LeafInitializeFromNew]
    internal void InitializeFromNew(IAssetLoader<AudioClip> bleepSound)
    {
        AudioClipLoader = bleepSound;
    }
}
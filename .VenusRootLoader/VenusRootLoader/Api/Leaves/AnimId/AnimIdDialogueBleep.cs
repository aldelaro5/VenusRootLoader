namespace VenusRootLoader.Api.Leaves.AnimId;

public sealed class AnimIdDialogueBleep
{
    public float Pitch { get; set; } = 1.0f;
    public Branch<DialogueBleepLeaf> Sound { get; set; }

    public AnimIdDialogueBleep(Branch<DialogueBleepLeaf> sound)
    {
        Sound = sound;
    }

    public AnimIdDialogueBleep(Branch<DialogueBleepLeaf> sound, float pitch)
    {
        Sound = sound;
        Pitch = pitch;
    }

    public AnimIdDialogueBleep Clone() => new(Sound, Pitch);
}
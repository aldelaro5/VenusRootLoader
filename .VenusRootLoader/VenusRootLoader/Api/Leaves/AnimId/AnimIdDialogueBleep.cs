namespace VenusRootLoader.Api.Leaves.AnimId;

public sealed class AnimIdDialogueBleep
{
    public float Pitch { get; set; } = 1.0f;
    public Branch<DialogueBleepSoundLeaf> Sound { get; set; }

    public AnimIdDialogueBleep(Branch<DialogueBleepSoundLeaf> sound)
    {
        Sound = sound;
    }

    public AnimIdDialogueBleep(Branch<DialogueBleepSoundLeaf> sound, float pitch)
    {
        Sound = sound;
        Pitch = pitch;
    }

    public AnimIdDialogueBleep Clone() => new(Sound, Pitch);
}
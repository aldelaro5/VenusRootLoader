using System.Globalization;
using System.Text;
using UnityEngine;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Api.Unity.AnimatorController;
using VenusRootLoader.Registry;
using VenusRootLoader.Utility;

namespace VenusRootLoader.Patching.Resources.TextAssetPatchers.Parsers.GlobalData;

/// <inheritdoc/>
internal sealed class AnimIdTextAssetParser : ITextAssetParser<AnimIdLeaf>
{
    private readonly ILeavesRegistry<DialogueBleepSoundLeaf> _bleepsRegistry;

    public AnimIdTextAssetParser(ILeavesRegistry<DialogueBleepSoundLeaf> bleepsRegistry)
    {
        _bleepsRegistry = bleepsRegistry;
    }

    public string GetTextAssetSerializedString(string subPath, AnimIdLeaf leaf)
    {
        StringBuilder sb = new();

        sb.Append(leaf.AnimationRenderingScheme.ShadowSize);
        sb.Append(',');
        AppendVector3ToStringBuilder(sb, leaf.AnimationRenderingScheme.StartingScale);
        sb.Append(',');
        sb.Append(leaf.DialogueBleep.Pitch);
        sb.Append(',');
        sb.Append(leaf.DialogueBleep.Sound.Resolve().GameId);
        sb.Append(',');
        sb.Append(leaf.IsModel);
        sb.Append(',');
        // The modelscale is the starting localEulerAngles of the model prefab for ismodel animIds, but in practice, it
        // never has an effect because every animId in the base game has their angles already set to the same value or the
        // value is Vector3.one which cancels the effects. It's better to normalize everyone to Vector3.one so we don't
        // need to expose a very confusingly defined field (and buds can control this through the prefab anyway).
        AppendVector3ToStringBuilder(sb, Vector3.one);
        sb.Append(',');
        AppendVector3ToStringBuilder(sb, leaf.AnimationRenderingScheme.ModelPrefabLocalPosition);
        sb.Append(',');
        AppendVector3ToStringBuilder(sb, leaf.AnimationRenderingScheme.IceCubeScaleWhenFrozen);
        sb.Append(',');
        AppendVector3ToStringBuilder(sb, leaf.AnimationRenderingScheme.IceCubeLocalPositionWhenFrozen);
        sb.Append(',');
        AppendVector3ToStringBuilder(sb, leaf.AnimationRenderingScheme.EmoticonLocalPosition);
        sb.Append(',');

        IEnumerable<string> preloadResourcesStrings = leaf.PreloadResources
            .Select(FormatResourcePreload);
        sb.Append(string.Join("?", preloadResourcesStrings));

        sb.Append(',');
        sb.Append(leaf.AnimationRenderingScheme.ShakeOnDrop);
        sb.Append(',');
        sb.Append(AnimIdHasDiggingAnimstates(leaf));
        sb.Append(',');
        sb.Append(leaf.AnimationRenderingScheme.ChangeAnimstateToJumpOrFallWhenJumping);
        sb.Append(',');
        sb.Append(!leaf.AnimationRenderingScheme.FallsOnDrop);
        sb.Append(',');
        sb.Append(!leaf.AnimationRenderingScheme.HasShadow);
        sb.Append(',');
        sb.Append(
            leaf.AnimationRenderingScheme.JumpsWhileMovingOnGround
                ? (int)EntityControl.WalkType.Jump
                : (int)EntityControl.WalkType.Normal);
        sb.Append(',');
        sb.Append(leaf.UnusedBaseIdleAnimState);
        sb.Append(',');
        sb.Append(leaf.UnusedBaseWalkAnimState);
        sb.Append(',');
        sb.Append(leaf.AnimationRenderingScheme.MinimumHeight);
        sb.Append(',');
        sb.Append(leaf.UnusedStartingHeight);
        sb.Append(',');
        // Normally, it goes startbobspd then startbobfreq, but their semantics are backward.
        sb.Append(leaf.AnimationRenderingScheme.StartingBobRange);
        sb.Append(',');
        sb.Append(leaf.AnimationRenderingScheme.StartingBobSpeed);
        sb.Append(',');
        sb.Append(leaf.AnimationRenderingScheme.HasIceAnimstateVariants);
        sb.Append(',');
        sb.Append(!leaf.AnimationRenderingScheme.ChangeAnimstateWhileAirborne);
        sb.Append(',');
        sb.Append(leaf.AnimationRenderingScheme.KeepShadowsUpdatedWhenInvisible);
        sb.Append(',');
        sb.Append(leaf.Object);

        return sb.ToString();
    }

    private static bool AnimIdHasDiggingAnimstates(AnimIdLeaf leaf)
    {
        AnimstateCollection? animstates = leaf.AnimationRenderingScheme.DefaultAnimatorController?.Animstates;
        if (animstates is null)
            return false;
        if (animstates.ContainsKeyAnyVariant(MainManager.Animations.Dig))
            return true;
        if (animstates.ContainsKeyAnyVariant(MainManager.Animations.DigMove))
            return true;
        return false;
    }

    private static string FormatResourcePreload(AnimIdLeaf.AnimIdResourcePreload pr)
    {
        StringBuilder sbPreloadResource = new();
        if (pr.PreloadOnlyDuringBattles)
            sbPreloadResource.Append('$');
        if (pr.IsSprite)
            sbPreloadResource.Append('&');
        sbPreloadResource.Append(pr.ResourcePath);
        return sbPreloadResource.ToString();
    }

    public void FromTextAssetSerializedString(string subPath, string text, AnimIdLeaf leaf)
    {
        string[] fields = text.Split(StringUtils.CommaSplitDelimiter);
        // The controller and model prefab will be filled by the collector later.
        leaf.AnimationRenderingScheme = new(null, null);

        leaf.AnimationRenderingScheme.ShadowSize = float.Parse(fields[0], CultureInfo.InvariantCulture);
        leaf.AnimationRenderingScheme.StartingScale = ParseVector3(fields[1], fields[2], fields[3]);
        float bleepPitch = float.Parse(fields[4], CultureInfo.InvariantCulture);
        Branch<DialogueBleepSoundLeaf> dialogueBleep =
            new(_bleepsRegistry.GetByGameId(int.Parse(fields[5], CultureInfo.InvariantCulture)));
        leaf.DialogueBleep = new(dialogueBleep, bleepPitch);
        leaf.OriginalIsModel = bool.Parse(fields[6]);
        // We skip 7, 8 and 9 because that's the Vector3 for modelscale, see the comment above on the serialize side to learn more.
        leaf.AnimationRenderingScheme.ModelPrefabLocalPosition = ParseVector3(fields[10], fields[11], fields[12]);
        leaf.AnimationRenderingScheme.IceCubeScaleWhenFrozen = ParseVector3(fields[13], fields[14], fields[15]);
        leaf.AnimationRenderingScheme.IceCubeLocalPositionWhenFrozen = ParseVector3(fields[16], fields[17], fields[18]);
        leaf.AnimationRenderingScheme.EmoticonLocalPosition = ParseVector3(fields[19], fields[20], fields[21]);

        leaf.PreloadResources.Clear();
        string[] preloadResources = fields[22].Split(StringUtils.QuestionMarkSplitDelimiter);
        foreach (string resource in preloadResources)
        {
            AnimIdLeaf.AnimIdResourcePreload resourcePreload = new();

            StringBuilder sb = new(resource);
            if (sb.Length > 0 && sb[0] == '$')
            {
                resourcePreload.PreloadOnlyDuringBattles = true;
                sb.Remove(0, 1);
            }

            if (sb.Length > 0 && sb[0] == '&')
            {
                resourcePreload.IsSprite = true;
                sb.Remove(0, 1);
            }

            resourcePreload.ResourcePath = sb.ToString();
            leaf.PreloadResources.Add(resourcePreload);
        }

        leaf.AnimationRenderingScheme.ShakeOnDrop = bool.Parse(fields[23]);
        // We skip 24 because this is diganim which we dynamically compute, but don't need to read.
        leaf.AnimationRenderingScheme.ChangeAnimstateToJumpOrFallWhenJumping = bool.Parse(fields[25]);
        leaf.AnimationRenderingScheme.FallsOnDrop = !bool.Parse(fields[26]);
        leaf.AnimationRenderingScheme.HasShadow = !bool.Parse(fields[27]);
        EntityControl.WalkType walkType = (EntityControl.WalkType)int.Parse(fields[28], CultureInfo.InvariantCulture);
        leaf.AnimationRenderingScheme.JumpsWhileMovingOnGround = walkType == EntityControl.WalkType.Jump;
        leaf.UnusedBaseIdleAnimState = int.Parse(fields[29], CultureInfo.InvariantCulture);
        leaf.UnusedBaseWalkAnimState = int.Parse(fields[30], CultureInfo.InvariantCulture);
        leaf.AnimationRenderingScheme.MinimumHeight = float.Parse(fields[31], CultureInfo.InvariantCulture);
        leaf.UnusedStartingHeight = float.Parse(fields[32], CultureInfo.InvariantCulture);
        // Normally, it goes startbobspd then startbobfreq, but their semantics are backward.
        leaf.AnimationRenderingScheme.StartingBobRange = float.Parse(fields[33], CultureInfo.InvariantCulture);
        leaf.AnimationRenderingScheme.StartingBobSpeed = float.Parse(fields[34], CultureInfo.InvariantCulture);
        leaf.AnimationRenderingScheme.HasIceAnimstateVariants = bool.Parse(fields[35]);
        leaf.AnimationRenderingScheme.ChangeAnimstateWhileAirborne = !bool.Parse(fields[36]);
        leaf.AnimationRenderingScheme.KeepShadowsUpdatedWhenInvisible = bool.Parse(fields[37]);
        leaf.OriginalObject = bool.Parse(fields[38]);
    }

    private static void AppendVector3ToStringBuilder(StringBuilder sb, Vector3 vector)
    {
        sb.Append('(');
        sb.Append(FormatVectorComponent(vector.x));
        sb.Append(", ");
        sb.Append(FormatVectorComponent(vector.y));
        sb.Append(", ");
        sb.Append(FormatVectorComponent(vector.z));
        sb.Append(')');
    }

    // The base game formats these with no decimal places for whole numbers so we have to preserve this behavior.
    // This is still semantically equivalent.
    private static string FormatVectorComponent(float component) =>
        Math.Truncate(component).Equals(component)
            ? component.ToString("N1", CultureInfo.InvariantCulture)
            : component.ToString(CultureInfo.InvariantCulture);

    private Vector3 ParseVector3(string x, string y, string z)
    {
        string sanitizedX = x.Replace("(", "");
        string sanitizedY = y.Trim();
        string sanitizedZ = z.Trim().Replace(")", "");
        return new(
            float.Parse(sanitizedX, CultureInfo.InvariantCulture),
            float.Parse(sanitizedY, CultureInfo.InvariantCulture),
            float.Parse(sanitizedZ, CultureInfo.InvariantCulture));
    }
}
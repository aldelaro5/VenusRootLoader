using Mono.Cecil.Cil;
using MonoDetour.Cil;
using MonoMod.Cil;
using System.Reflection;
using UnityEngine;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Api.Leaves.AnimIdRendering;
using VenusRootLoader.Api.Unity.AnimatorController;
using VenusRootLoader.BaseGameCollector;
using VenusRootLoader.Extensions;
using VenusRootLoader.Patching.Resources.AnimatorControllerPatchers;
using VenusRootLoader.Registry;

namespace VenusRootLoader.Patching.Logic.LeavesSupport;

// TODO: Should we do something about the animid = -1 in CheckSpecialID, object logic to support rooted Animator?

/// <summary>
/// This patcher allows the <see cref="AnimIdLeaf"/> registry to function outside of the <see cref="RootAnimatorControllerPatcher"/>.
/// <p>
/// It patches the following:
/// <list type="bullet">
/// <item><see cref="EntityControl.CheckSpecialID"/>: Does multiple changes:
/// <list type="bullet">
/// <item>Change the artifacts animIds handling to add support for <see cref="AnimIdStaticSpriteRendering"/>.</item>
/// <item>Change the <see cref="EntityControl.CreateShadow"/> call so it does it if <see cref="EntityControl.hasshadow"/>
/// is true instead of <see cref="EntityControl.overrideshadow"/> since this isn't the purpose of this field and calling
/// it slightly earlier has no negative consequences.</item>
/// <item>Stop forcing <see cref="MainManager.AnimIDs.CoilyVine"/> to be object since we already made it object in the
/// collector.</item>
/// <item>Require the entity to not be an item entity for the object logic to happen which fixes <see cref="MainManager.AnimIDs.CrystalBerry"/>
/// and allows it to be object.</item>
/// <item>Removes the logic that sets <see cref="EntityControl.hasshadow"/>
/// to false when the animId is an object since we honor this default behavior for base game leaves. This gives leaves
/// more control on the presence of the shadows.</item>
/// <item>Stops overriding modeloffset of <see cref="MainManager.AnimIDs.TrappedMoth"/> because we already did it in the
/// <see cref="EnemiesCollector"/>.</item>
/// <item>Calls <see cref="EntityControl.SetAnimator"/> If the animId is a
/// model which will force the game to load any model animId controller from resources.</item>
/// </list></item>
/// <item><see cref="EntityControl.UpdateSprite"/>: Changes the hardcoded logic that determines if an animId is allowed
/// to have b (back) animstate variants being played automatically so it fits the leaves registry.</item>
/// </list>
/// </p>
/// </summary>
internal sealed class AnimIdTopLevelPatcher : ITopLevelPatcher
{
    private static readonly string[] BackAnimstateNames =
    [
        AnimstateCollection.MakeStringKeyFromStandardAnimationAndVariant(
            MainManager.Animations.Idle,
            AnimstateVariant.Back),
        AnimstateCollection.MakeStringKeyFromStandardAnimationAndVariant(
            MainManager.Animations.Idle,
            AnimstateVariant.BackInIce),
        AnimstateCollection.MakeStringKeyFromStandardAnimationAndVariant(
            MainManager.Animations.Walk,
            AnimstateVariant.Back),
        AnimstateCollection.MakeStringKeyFromStandardAnimationAndVariant(
            MainManager.Animations.Walk,
            AnimstateVariant.BackInIce),
        AnimstateCollection.MakeStringKeyFromStandardAnimationAndVariant(
            MainManager.Animations.Jump,
            AnimstateVariant.Back),
        AnimstateCollection.MakeStringKeyFromStandardAnimationAndVariant(
            MainManager.Animations.Jump,
            AnimstateVariant.BackInIce),
        AnimstateCollection.MakeStringKeyFromStandardAnimationAndVariant(
            MainManager.Animations.Fall,
            AnimstateVariant.Back),
        AnimstateCollection.MakeStringKeyFromStandardAnimationAndVariant(
            MainManager.Animations.Fall,
            AnimstateVariant.BackInIce)
    ];

    private static AnimIdTopLevelPatcher _instance = null!;

    private readonly ILeavesRegistry<AnimIdLeaf> _animIdsRegistry;

    public AnimIdTopLevelPatcher(ILeavesRegistry<AnimIdLeaf> animIdsRegistry)
    {
        _animIdsRegistry = animIdsRegistry;
        _instance = this;
    }

    public void Patch()
    {
        Md.EntityControl.CheckSpecialID.ILHook(PatchCheckSpecialId);
        Md.EntityControl.UpdateSprite.ILHook(PatchUpdateSprite);
    }

    private static void PatchCheckSpecialId(ILManipulationInfo info)
    {
        ILCursor cursor = new(info.Context);
        AnimIdLeaf coilyVineAnimId = _instance._animIdsRegistry.GetByEffectiveId(nameof(MainManager.AnimIDs.CoilyVine));
        AnimIdLeaf trappedMothAnimId =
            _instance._animIdsRegistry.GetByEffectiveId(nameof(MainManager.AnimIDs.TrappedMoth));
        FieldInfo entityControlItem = typeof(EntityControl).GetField(nameof(EntityControl.item));
        ConstructorInfo vector3Constructor =
            typeof(Vector3).GetConstructor([typeof(float), typeof(float), typeof(float)])!;

        // Add support for AnimIdStaticSpriteRendering. This is the artifacts animId switch.
        cursor.GotoNext(x => x.MatchSwitch(out _));
        int indexSwitch = cursor.Index;
        cursor.Index--;
        cursor.GotoPrev(x => x.MatchBranch(out _));
        cursor.Current.OpCode = OpCodes.Brfalse;
        cursor.Index--;
        while (!cursor.Current.MatchLdloc(out _))
        {
            cursor.Set(OpCodes.Nop);
            cursor.Index--;
        }

        cursor.Index++;
        cursor.SetToStaticDelegateCallAndAdvance(IsAnimIdStaticSpriteRendering);

        cursor.Index = indexSwitch;
        while (!cursor.Current.MatchLdloc(out _))
        {
            cursor.Set(OpCodes.Nop);
            cursor.Index--;
        }

        cursor.Index++;
        cursor.SetAndAdvance(OpCodes.Ldarg_0);
        cursor.SetToStaticDelegateCallAndAdvance(SetSpriteForStaticSpriteRendering);

        // Change the CreateShadow call so it does it if hasshadow is true instead of overrideshadow.
        cursor.GotoNext(x => x.MatchLdfld<EntityControl>(nameof(EntityControl.overrideshadow)));
        cursor.SetToStaticDelegateCallAndAdvance(ShouldCreateShadow);

        // Stop forcing CoilyVine to be object. This is the switch before model / object logic applies.
        cursor.GotoNext(x => x.MatchSwitch(out _));

        cursor.GotoNext(x => x.MatchLdcI4(coilyVineAnimId.GameId + 1));
        cursor.GotoNext(x => x.MatchStloc(out _));
        cursor.Set(OpCodes.Nop);
        cursor.GotoPrev(x => x.MatchLdcI4(1));
        cursor.Set(OpCodes.Nop);

        // Require the entity to not be item to get the object logic.
        cursor.GotoNext(x => x.MatchLdfld<MainManager.Entity_Data>(nameof(MainManager.Entity_Data.Object)));
        cursor.GotoPrev(x => x.MatchLdfld<EntityControl>(nameof(EntityControl.nomodel)));
        ILLabel labelSkipObjectLogic = null!;
        cursor.GotoNext(x => x.MatchBranch(out labelSkipObjectLogic!));
        cursor.Index++;
        cursor.EmitLdarg0();
        cursor.EmitLdfld(entityControlItem);
        cursor.EmitBrtrue(labelSkipObjectLogic);

        // Stop to set hasshadow to false.
        cursor.GotoNext(x => x.MatchLdfld<MainManager.Entity_Data>(nameof(MainManager.Entity_Data.Object)));
        cursor.GotoNext(x => x.MatchStfld<EntityControl>(nameof(EntityControl.hasshadow)));

        while (!cursor.Current.MatchLdarg0())
        {
            cursor.Set(OpCodes.Nop);
            cursor.Index--;
        }

        cursor.Set(OpCodes.Nop);

        // Stop overriding the modeloffset of TrappedMoth
        cursor.GotoNext(x => x.MatchLdcI4(trappedMothAnimId.GameId + 1));
        cursor.GotoPrev(x => x.MatchLdfld<EntityControl>(nameof(EntityControl.animid)));
        cursor.GotoPrev(x => x.MatchLdarg(0));

        while (!cursor.Current.MatchCallOrCallvirt(vector3Constructor))
            cursor.SetAndAdvance(OpCodes.Nop);
        cursor.SetAndAdvance(OpCodes.Nop);

        // Call SetAnimator for model animIds.
        cursor.GotoNext(x => x.MatchCall<EntityControl>(nameof(EntityControl.AddModel)));
        cursor.Index++;
        cursor.EmitLdarg0();
        cursor.EmitDelegate(CallSetAnimatorForModelAnimId);
    }

    private static bool IsAnimIdStaticSpriteRendering(MainManager.AnimIDs animId)
    {
        if (!_instance._animIdsRegistry.TryGetByEffectiveId(animId.ToString(), out AnimIdLeaf? animIdLeaf))
            return false;
        return animIdLeaf.RenderingScheme is AnimIdStaticSpriteRendering;
    }

    private static bool ShouldCreateShadow(EntityControl entity) => entity.shadow == null && entity.hasshadow;

    private static void SetSpriteForStaticSpriteRendering(MainManager.AnimIDs animId, EntityControl entity)
    {
        if (!_instance._animIdsRegistry.TryGetByEffectiveId(animId.ToString(), out AnimIdLeaf? animIdLeaf))
            return;
        AnimIdStaticSpriteRendering staticSpriteRendering = (AnimIdStaticSpriteRendering)animIdLeaf.RenderingScheme;
        entity.sprite.sprite = staticSpriteRendering.StartingSpriteLoader.LoadAsset();
    }

    private static void CallSetAnimatorForModelAnimId(EntityControl entity)
    {
        if (_instance._animIdsRegistry.GetByGameId(entity.animid).IsModel)
            entity.SetAnimator();
    }

    private static void PatchUpdateSprite(ILManipulationInfo info)
    {
        ILCursor cursor = new(info.Context);
        MethodInfo animatorRuntimeAnimatorControllerGetter = typeof(Animator)
            .GetProperty(nameof(Animator.runtimeAnimatorController))!
            .GetMethod;

        cursor.GotoNext(x => x.MatchCallOrCallvirt(animatorRuntimeAnimatorControllerGetter));
        cursor.GotoNext(x => x.MatchLdstr("b"));
        cursor.GotoPrev(x => x.MatchBranch(out _));
        int indexLastBranch = cursor.Index;
        cursor.GotoPrev(x => x.MatchLdfld<EntityControl>(nameof(EntityControl.animstate)));
        cursor.GotoNext(x => x.MatchBranch(out _));
        int indexFirstBranch = cursor.Index;
        cursor.Index++;
        ILLabel labelSetAnimCall = null!;
        cursor.GotoNext(x => x.MatchBranch(out labelSetAnimCall!));

        cursor.Index = indexLastBranch;
        cursor.Current.OpCode = OpCodes.Br;
        cursor.Index--;
        while (cursor.Index != indexFirstBranch)
        {
            cursor.Set(OpCodes.Nop);
            cursor.Index--;
        }

        cursor.Index++;
        cursor.SetAndAdvance(OpCodes.Ldarg_0);
        cursor.SetToStaticDelegateCallAndAdvance(DoesAnimIdHaveEnabledBackAnimstate);
        cursor.Set(OpCodes.Brtrue, labelSetAnimCall);
    }

    private static bool DoesAnimIdHaveEnabledBackAnimstate(EntityControl entity)
    {
        // Base game uses originalid, but this was accidentally working because it would diverge in case of recreating the
        // player entities and since all of them have back animstates, nothing bad happened. AnimId is only wrong in some
        // cases that do not apply for this check.
        if (entity.animid < 0)
            return false;
        AnimIdLeaf animIdLeaf = _instance._animIdsRegistry.GetByGameId(entity.animid);
        if (animIdLeaf.RenderingScheme.ForceDisableBackAnimstateVariants)
            return false;
        AnimstateCollection? animstates = animIdLeaf.RenderingScheme.DefaultAnimatorController?.Animstates;
        if (animstates is null)
            return false;

        foreach (string backAnimstateName in BackAnimstateNames)
        {
            if (animstates.ContainsKey(backAnimstateName))
                return true;
        }

        return false;
    }
}
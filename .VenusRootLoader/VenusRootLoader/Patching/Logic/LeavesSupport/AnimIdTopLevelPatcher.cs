using Mono.Cecil.Cil;
using MonoDetour.Cil;
using MonoMod.Cil;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Extensions;
using VenusRootLoader.Patching.Resources.AnimatorControllerPatchers;
using VenusRootLoader.Registry;

namespace VenusRootLoader.Patching.Logic.LeavesSupport;

/// <summary>
/// This patcher allows the <see cref="AnimIdLeaf"/> registry to function outside of the <see cref="RootAnimatorControllerPatcher"/>.
/// <p>
/// It patches the following:
/// <list type="bullet">
/// <item><see cref="EntityControl.CheckSpecialID"/>: Removes the logic that sets <see cref="EntityControl.hasshadow"/>
/// to false when the animId is an object since we honor this default behavior for base game leaves. This gives leaves
/// more control on the presence of the shadows. Also, calls <see cref="EntityControl.SetAnimator"/> If the animId is a
/// model which will force the game to load any model animId controller from resources.</item>
/// </list>
/// </p>
/// </summary>
internal sealed class AnimIdTopLevelPatcher : ITopLevelPatcher
{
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
    }

    private static void PatchCheckSpecialId(ILManipulationInfo info)
    {
        ILCursor cursor = new(info.Context);

        // First, stop to set hasshadow to false.
        cursor.GotoNext(x => x.MatchLdfld<MainManager.Entity_Data>(nameof(MainManager.Entity_Data.Object)));
        cursor.GotoNext(x => x.MatchStfld<EntityControl>(nameof(EntityControl.hasshadow)));

        while (!cursor.Current.MatchLdarg0())
        {
            cursor.Set(OpCodes.Nop);
            cursor.Index--;
        }

        cursor.Set(OpCodes.Nop);

        // Second, call SetAnimator for model animIds.
        cursor.GotoNext(x => x.MatchCall<EntityControl>(nameof(EntityControl.AddModel)));
        cursor.Index++;
        cursor.EmitLdarg0();
        cursor.EmitDelegate(CallSetAnimatorForModelAnimId);
    }

    private static void CallSetAnimatorForModelAnimId(EntityControl entity)
    {
        if (_instance._animIdsRegistry.GetByGameId(entity.animid).IsModelEntity)
            entity.SetAnimator();
    }
}
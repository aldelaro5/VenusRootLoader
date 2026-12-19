using MonoDetour.Cil;
using MonoMod.Cil;

namespace VenusRootLoader.Patching.Logic.BaseGameFixes;

/// <summary>
/// This patcher fixes a base game issue where the game assumes the presence of shadows on animIds during the follow logic.
/// <p>
/// It patches the following:
/// <list type="bullet">
/// <item><see cref="EntityControl.ReturnFromAction"/>: Add a condition to verify that the shadow exists before checking
/// if it is active.</item>
/// <item><see cref="EntityControl.Follow"/>: Add a condition to verify that the shadow exists before checking if it is
/// active when digging.</item>
/// </list>
/// </p>
/// </summary>
internal sealed class EntityFollowWithoutShadowTopLevelPatcher : ITopLevelPatcher
{
    public void Patch()
    {
        Md.EntityControl.ReturnFromAction.ILHook(PatchReturnFromAction);
        Md.EntityControl.Follow.ILHook(PatchFollow);
    }

    private static void PatchReturnFromAction(ILManipulationInfo info)
    {
        ILCursor cursor = new(info.Context);

        ILLabel labelAfterEnablingShadow = null!;
        cursor.GotoNext(x => x.MatchBranch(out labelAfterEnablingShadow!));
        cursor.Index = 0;
        cursor.EmitLdarg0();
        cursor.EmitDelegate(DoesShadowExists);
        cursor.EmitBrfalse(labelAfterEnablingShadow);
    }

    private static void PatchFollow(ILManipulationInfo info)
    {
        ILCursor cursor = new(info.Context);

        ILLabel labelAfterDisablingShadow = null!;
        cursor.GotoNext(x => x.MatchLdfld<EntityControl>(nameof(EntityControl.shadow)));
        cursor.GotoNext(x => x.MatchBranch(out labelAfterDisablingShadow!));
        cursor.GotoPrev(x => x.MatchLdarg(0));
        cursor.EmitLdarg0();
        cursor.EmitDelegate(DoesShadowExists);
        cursor.EmitBrfalse(labelAfterDisablingShadow);
    }

    private static bool DoesShadowExists(EntityControl entity) => entity.shadow != null;
}
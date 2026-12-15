using Mono.Cecil.Cil;
using MonoDetour.Cil;
using MonoMod.Cil;
using System.Reflection;
using UnityEngine;
using VenusRootLoader.Api.Leaves;
using VenusRootLoader.Extensions;
using VenusRootLoader.Patching.Resources.AnimatorControllerPatchers;

namespace VenusRootLoader.Patching.Logic.LeavesSupport;

/// <summary>
/// This patcher allows the <see cref="AnimIdLeaf"/> registry to function outside of the <see cref="RootAnimatorControllerPatcher"/>.
/// <p>
/// It patches the following:
/// <list type="bullet">
/// <item><see cref="EntityControl.AddModel"/>: Calls <see cref="EntityControl.SetAnimator"/> If the model prefab has a rooted
/// <see cref="Animator"/> which will force the game to load any model animId from resources. This heuristic works because
/// a model prefab with a rooted animator mostly implies a controller being available and the few cases where this isn't
/// true aren't model animId.</item>
/// <item><see cref="EntityControl.CheckSpecialID"/>: Removes the logic that sets <see cref="EntityControl.hasshadow"/>
/// to false when the animId is an object since we honor this default behavior for base game leaves. This gives leaves
/// more control on the presence of the shadows.</item>
/// </list>
/// </p>
/// </summary>
internal sealed class AnimIdTopLevelPatcher : ITopLevelPatcher
{
    public void Patch()
    {
        Md.EntityControl.AddModel.ILHook(PatchAddModel);
        Md.EntityControl.CheckSpecialID.ILHook(PatchCheckSpecialId);
    }

    private static void PatchAddModel(ILManipulationInfo info)
    {
        ILCursor cursor = new(info.Context);
        MethodInfo entityControlSetAnimator = typeof(EntityControl).GetMethod(nameof(EntityControl.SetAnimator))!;

        cursor.GotoNext(x => x.MatchStfld<EntityControl>(nameof(EntityControl.anim)));
        cursor.Index++;
        cursor.EmitLdarg0();
        cursor.EmitCall(entityControlSetAnimator);
    }

    private static void PatchCheckSpecialId(ILManipulationInfo info)
    {
        ILCursor cursor = new(info.Context);

        cursor.GotoNext(x => x.MatchLdfld<MainManager.Entity_Data>(nameof(MainManager.Entity_Data.Object)));
        cursor.GotoNext(x => x.MatchStfld<EntityControl>(nameof(EntityControl.hasshadow)));

        while (!cursor.Current.MatchLdarg0())
        {
            cursor.Set(OpCodes.Nop);
            cursor.Index--;
        }

        cursor.Set(OpCodes.Nop);
    }
}
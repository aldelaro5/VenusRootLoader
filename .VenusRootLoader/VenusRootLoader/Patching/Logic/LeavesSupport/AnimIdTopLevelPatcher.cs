using MonoDetour.Cil;
using MonoMod.Cil;
using System.Reflection;
using UnityEngine;
using VenusRootLoader.Api.Leaves;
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
/// </list>
/// </p>
/// </summary>
internal sealed class AnimIdTopLevelPatcher : ITopLevelPatcher
{
    public void Patch()
    {
        Md.EntityControl.AddModel.ILHook(PatchAddModel);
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
}
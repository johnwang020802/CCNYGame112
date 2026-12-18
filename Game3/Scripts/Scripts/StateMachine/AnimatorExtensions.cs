using UnityEngine;

/// <summary>
/// Sets animator parameters only if the controller actually has them,
/// so different characters' controllers don't spam "Parameter does not exist" warnings.
/// </summary>
public static class AnimatorExtensions
{
    public static bool HasParam(this Animator anim, string name, AnimatorControllerParameterType type)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return false;
        foreach (var p in anim.parameters)
        {
            if (p.type == type && p.name == name) return true;
        }
        return false;
    }

    public static void SafeSetBool(this Animator anim, string name, bool value)
    {
        if (anim.HasParam(name, AnimatorControllerParameterType.Bool)) anim.SetBool(name, value);
    }

    public static void SafeSetFloat(this Animator anim, string name, float value)
    {
        if (anim.HasParam(name, AnimatorControllerParameterType.Float)) anim.SetFloat(name, value);
    }

    public static void SafeSetTrigger(this Animator anim, string name)
    {
        if (anim.HasParam(name, AnimatorControllerParameterType.Trigger)) anim.SetTrigger(name);
    }

    public static void SafeResetTrigger(this Animator anim, string name)
    {
        if (anim.HasParam(name, AnimatorControllerParameterType.Trigger)) anim.ResetTrigger(name);
    }
}

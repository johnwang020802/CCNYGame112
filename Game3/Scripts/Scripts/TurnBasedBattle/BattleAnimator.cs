using System.Collections;
using UnityEngine;

/// <summary>
/// Plays battle animations on a combatant (attacks, hits, death) and moves it
/// for lunges/leaps. Added at runtime by BattleManager; loads its controller from Resources/Battle.
/// Every method is safe to call even if the model has no Animator.
/// </summary>
public class BattleAnimator : MonoBehaviour
{
    private Animator anim;
    private Vector3 homePos;
    private Quaternion homeRot;
    private Renderer[] renderers;

    public static BattleAnimator Attach(Combatant combatant, string controllerName)
    {
        if (combatant == null) return null;
        var ba = combatant.GetComponent<BattleAnimator>();
        if (ba == null) ba = combatant.gameObject.AddComponent<BattleAnimator>();
        ba.Init(controllerName);
        return ba;
    }

    private void Init(string controllerName)
    {
        anim = GetComponentInChildren<Animator>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
        var ctrl = Resources.Load<RuntimeAnimatorController>("Battle/" + controllerName);
        if (anim != null)
        {
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.speed = 1f;
        }
        MarkHome();
    }

    /// <summary>Call after the battle stage has been moved/snapped into place.</summary>
    public void MarkHome()
    {
        homePos = transform.position;
        homeRot = transform.rotation;
    }

    /// <summary>World-space middle of the model (for effects and damage numbers).</summary>
    public Vector3 Center
    {
        get
        {
            bool any = false;
            Bounds b = new Bounds(transform.position + Vector3.up, Vector3.one);
            foreach (var r in renderers)
            {
                if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b.center;
        }
    }

    public Vector3 Top => Center + Vector3.up * (Height * 0.5f);
    public float Height
    {
        get
        {
            float h = 0f;
            foreach (var r in renderers)
                if (r != null && r.enabled && !(r is ParticleSystemRenderer)) h = Mathf.Max(h, r.bounds.size.y);
            return h > 0.01f ? h : 2f;
        }
    }
    public Vector3 Feet => new Vector3(transform.position.x, homePos.y, transform.position.z);

    // --- Animation ---

    public void Play(string state, float speed = 1f, float fade = 0.12f)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;
        anim.speed = speed;
        anim.CrossFadeInFixedTime(state, fade, 0);
    }

    /// <summary>Plays a state and waits until <paramref name="fraction"/> of it has played.</summary>
    public IEnumerator PlayUntil(string state, float fraction = 1f, float speed = 1f, float fallbackSeconds = 0.6f)
    {
        if (anim == null || anim.runtimeAnimatorController == null)
        {
            yield return new WaitForSeconds(fallbackSeconds * fraction);
            yield break;
        }
        Play(state, speed);
        yield return null; // let the crossfade start
        AnimatorStateInfo info = anim.IsInTransition(0) ? anim.GetNextAnimatorStateInfo(0) : anim.GetCurrentAnimatorStateInfo(0);
        float length = info.length > 0.01f ? info.length : fallbackSeconds;
        yield return new WaitForSeconds(Mathf.Max(0f, length * fraction / Mathf.Max(0.01f, speed) - Time.deltaTime));
    }

    public void BackToIdle(float fade = 0.2f) => Play("Idle", 1f, fade);

    // --- Movement ---

    /// <summary>Slides toward a target point, stopping <paramref name="stopShort"/> metres before it.</summary>
    public IEnumerator LungeToward(Vector3 target, float stopShort, float time)
    {
        Vector3 start = transform.position;
        Vector3 flat = new Vector3(target.x, start.y, target.z);
        Vector3 dir = (flat - start);
        float dist = Mathf.Max(0f, dir.magnitude - stopShort);
        Vector3 end = start + dir.normalized * dist;
        yield return MoveRoutine(start, end, time, 0f);
    }

    /// <summary>Jumps in an arc toward a target point.</summary>
    public IEnumerator LeapToward(Vector3 target, float stopShort, float time, float height)
    {
        Vector3 start = transform.position;
        Vector3 flat = new Vector3(target.x, start.y, target.z);
        Vector3 dir = (flat - start);
        Vector3 end = start + dir.normalized * Mathf.Max(0f, dir.magnitude - stopShort);
        yield return MoveRoutine(start, end, time, height);
    }

    public IEnumerator ReturnHome(float time)
    {
        yield return MoveRoutine(transform.position, homePos, time, 0f);
        transform.rotation = homeRot;
    }

    public void SnapHome()
    {
        transform.position = homePos;
        transform.rotation = homeRot;
    }

    private void Face(Vector3 flatTarget)
    {
        Vector3 d = flatTarget - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
    }

    private IEnumerator MoveRoutine(Vector3 from, Vector3 to, float time, float arcHeight)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, time))
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            Vector3 p = Vector3.Lerp(from, to, e);
            p.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
            transform.position = p;
            yield return null;
        }
        transform.position = to;
    }
}

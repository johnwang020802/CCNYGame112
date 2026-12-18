using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Code-built battle effects (no extra assets needed): particle bursts, shockwave rings,
/// auras, slash streaks, floating damage numbers and camera shake.
/// </summary>
public static class BattleFX
{
    private static Material baseMaterial;
    private static Texture2D softDot;

    private static Material Mat
    {
        get
        {
            if (baseMaterial == null)
            {
                var src = Resources.Load<Material>("Battle/BattleFX");
                baseMaterial = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                if (softDot == null) softDot = MakeSoftDot(64);
                if (baseMaterial.HasProperty("_BaseMap")) baseMaterial.SetTexture("_BaseMap", softDot);
                if (baseMaterial.HasProperty("_MainTex")) baseMaterial.SetTexture("_MainTex", softDot);
                if (baseMaterial.HasProperty("_BaseColor")) baseMaterial.SetColor("_BaseColor", Color.white);
            }
            return baseMaterial;
        }
    }

    private static Texture2D MakeSoftDot(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
            float a = Mathf.Clamp01(1f - d);
            a = a * a * (3f - 2f * a);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        return tex;
    }

    // ---------- Core particle builder ----------

    public struct Spec
    {
        public Color color, colorEnd;
        public int count;              // burst count (0 = use rate)
        public float rate;             // particles per second over duration
        public float duration;
        public Vector2 speed, size, life;
        public float gravity;
        public ParticleSystemShapeType shape;
        public float radius;
        public float radiusThickness;  // 0 = emit from surface only
        public Vector3 shapeRotation;
        public float stretch;          // >0 -> stretched streaks
        public float orbitY;           // swirl around Y
        public float upward;           // extra upward velocity over lifetime
        public float drag;
        public bool shrink;
    }

    public static Spec Defaults(Color color)
    {
        return new Spec
        {
            color = color, colorEnd = new Color(color.r, color.g, color.b, 0f),
            count = 30, duration = 0.3f, speed = new Vector2(2f, 5f), size = new Vector2(0.1f, 0.3f),
            life = new Vector2(0.3f, 0.7f), shape = ParticleSystemShapeType.Sphere, radius = 0.2f,
            radiusThickness = 1f, shrink = true
        };
    }

    public static ParticleSystem Emit(Vector3 position, Spec s)
    {
        var go = new GameObject("BattleFX");
        go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.duration = Mathf.Max(0.05f, s.duration);
        main.startLifetime = new ParticleSystem.MinMaxCurve(s.life.x, s.life.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(s.speed.x, s.speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(s.size.x, s.size.y);
        main.startColor = s.color;
        main.gravityModifier = s.gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1000;
        main.playOnAwake = false;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var em = ps.emission;
        em.rateOverTime = s.rate;
        if (s.count > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)s.count) });

        var sh = ps.shape;
        sh.shapeType = s.shape;
        sh.radius = Mathf.Max(0.001f, s.radius);
        sh.radiusThickness = s.radiusThickness;
        sh.rotation = s.shapeRotation;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(s.colorEnd.r, s.colorEnd.g, s.colorEnd.b), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        if (s.shrink)
        {
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
        }

        if (Mathf.Abs(s.orbitY) > 0.001f || Mathf.Abs(s.upward) > 0.001f)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(s.upward);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(s.orbitY);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
        }

        if (s.drag > 0f)
        {
            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.drag = s.drag;
        }

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Mat;
        if (s.stretch > 0f)
        {
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = s.stretch;
            r.lengthScale = 1f;
        }
        else
        {
            r.renderMode = ParticleSystemRenderMode.Billboard;
        }

        ps.Play();
        return ps;
    }

    // ---------- Ready-made effects ----------

    /// <summary>Small bright impact spark.</summary>
    public static void HitSpark(Vector3 p, Color color, float scale = 1f)
    {
        var s = Defaults(color);
        s.count = Mathf.RoundToInt(25 * scale); s.speed = new Vector2(3f, 7f) * scale; s.size = new Vector2(0.08f, 0.25f) * scale;
        s.life = new Vector2(0.15f, 0.4f); s.stretch = 0.08f; s.drag = 2f;
        Emit(p, s);
        var flash = Defaults(Color.white);
        flash.count = 1; flash.speed = Vector2.zero; flash.size = new Vector2(1.2f, 1.4f) * scale; flash.life = new Vector2(0.12f, 0.15f);
        Emit(p, flash);
    }

    /// <summary>Fast silver streaks crossing the target.</summary>
    public static void Slash(Vector3 p, Color color, float angle)
    {
        var s = Defaults(color);
        s.count = 18; s.shape = ParticleSystemShapeType.Cone; s.radius = 0.05f;
        s.shapeRotation = new Vector3(0f, 90f, angle); s.speed = new Vector2(10f, 16f);
        s.size = new Vector2(0.06f, 0.12f); s.life = new Vector2(0.1f, 0.2f); s.stretch = 0.12f;
        Emit(p - Quaternion.Euler(0f, 0f, angle) * Vector3.right * 0.8f, s);
        HitSpark(p, color, 0.6f);
    }

    /// <summary>Flat expanding ring on the ground plus dust.</summary>
    public static void Shockwave(Vector3 ground, Color color, float scale = 1f)
    {
        var ring = Defaults(color);
        ring.count = Mathf.RoundToInt(90 * scale); ring.shape = ParticleSystemShapeType.Circle; ring.radius = 0.3f;
        ring.radiusThickness = 0f; ring.shapeRotation = new Vector3(90f, 0f, 0f);
        ring.speed = new Vector2(8f, 10f) * scale; ring.size = new Vector2(0.25f, 0.5f) * scale; ring.life = new Vector2(0.35f, 0.5f);
        ring.drag = 1.5f;
        Emit(ground + Vector3.up * 0.15f, ring);

        var dust = Defaults(new Color(0.55f, 0.42f, 0.3f, 0.8f));
        dust.count = Mathf.RoundToInt(40 * scale); dust.shape = ParticleSystemShapeType.Hemisphere; dust.radius = 1f * scale;
        dust.speed = new Vector2(1f, 4f); dust.size = new Vector2(0.3f, 0.8f) * scale; dust.life = new Vector2(0.5f, 1.1f);
        dust.gravity = 0.4f; dust.shrink = false; dust.drag = 1f;
        Emit(ground, dust);

        var rocks = Defaults(new Color(1f, 0.55f, 0.15f));
        rocks.count = Mathf.RoundToInt(20 * scale); rocks.shape = ParticleSystemShapeType.Hemisphere; rocks.radius = 0.5f;
        rocks.speed = new Vector2(4f, 9f); rocks.size = new Vector2(0.1f, 0.2f); rocks.life = new Vector2(0.5f, 0.9f); rocks.gravity = 2f;
        Emit(ground, rocks);
    }

    /// <summary>Glowing shell of particles around a character for a while (shield / charge-up).</summary>
    public static void Aura(Vector3 center, Color color, float radius, float seconds, float swirl = 0f)
    {
        var s = Defaults(color);
        s.count = 0; s.rate = 120f; s.duration = seconds; s.shape = ParticleSystemShapeType.Sphere;
        s.radius = radius; s.radiusThickness = 0f; s.speed = new Vector2(0f, 0.2f);
        s.size = new Vector2(0.15f, 0.35f); s.life = new Vector2(0.35f, 0.6f); s.orbitY = swirl;
        Emit(center, s);
    }

    /// <summary>Particles rising from the ground in a column (heal).</summary>
    public static void Rising(Vector3 ground, Color color, float radius, float seconds, float swirl = 0f)
    {
        var s = Defaults(color);
        s.count = 0; s.rate = 90f; s.duration = seconds; s.shape = ParticleSystemShapeType.Circle;
        s.shapeRotation = new Vector3(90f, 0f, 0f); s.radius = radius; s.radiusThickness = 0.2f;
        s.speed = new Vector2(0f, 0.3f); s.upward = 2.5f; s.orbitY = swirl;
        s.size = new Vector2(0.1f, 0.25f); s.life = new Vector2(0.6f, 1f);
        Emit(ground + Vector3.up * 0.1f, s);
    }

    /// <summary>Big swirling burst (magic).</summary>
    public static void MagicBurst(Vector3 p, Color color, float scale = 1f)
    {
        var s = Defaults(color);
        s.count = Mathf.RoundToInt(80 * scale); s.speed = new Vector2(2f, 6f) * scale; s.size = new Vector2(0.12f, 0.35f) * scale;
        s.life = new Vector2(0.5f, 1f); s.orbitY = 4f; s.drag = 1.2f;
        Emit(p, s);
        HitSpark(p, Color.white, 0.8f * scale);
    }

    /// <summary>Hard-edged shards flying outward (shield breaking).</summary>
    public static void Shatter(Vector3 p, Color color)
    {
        var s = Defaults(color);
        s.count = 40; s.speed = new Vector2(4f, 9f); s.size = new Vector2(0.12f, 0.3f);
        s.life = new Vector2(0.4f, 0.8f); s.gravity = 1.5f; s.stretch = 0.05f; s.shrink = false;
        Emit(p, s);
    }

    /// <summary>Grey dust puff (death).</summary>
    public static void DeathDust(Vector3 ground, float scale = 1f)
    {
        var s = Defaults(new Color(0.6f, 0.6f, 0.6f, 0.7f));
        s.count = Mathf.RoundToInt(50 * scale); s.shape = ParticleSystemShapeType.Hemisphere; s.radius = 1f * scale;
        s.speed = new Vector2(0.5f, 2f); s.size = new Vector2(0.4f, 1f) * scale; s.life = new Vector2(0.8f, 1.6f);
        s.upward = 0.6f; s.shrink = false;
        Emit(ground, s);
    }

    // ---------- Floating numbers ----------

    public static void FloatingText(Canvas canvas, Camera cam, Vector3 world, string text, Color color, float size = 44f)
    {
        if (canvas == null) return;
        var go = new GameObject("FloatingText", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(0, 0, 0, 220);
        ((RectTransform)go.transform).sizeDelta = new Vector2(400f, 80f);
        var mover = go.AddComponent<FloatingTextMover>();
        mover.Init(cam, world, canvas);
    }

    // ---------- Camera shake ----------

    public static void Shake(Camera cam, float strength, float seconds)
    {
        if (cam == null) return;
        var shaker = cam.GetComponent<CameraShaker>();
        if (shaker == null) shaker = cam.gameObject.AddComponent<CameraShaker>();
        shaker.Shake(strength, seconds);
    }
}

/// <summary>Moves a damage number up from a world point and fades it out.</summary>
public class FloatingTextMover : MonoBehaviour
{
    private Camera cam;
    private Vector3 world;
    private Canvas canvas;
    private TMP_Text text;
    private float t;
    private Vector3 drift;
    private const float Duration = 1.1f;

    public void Init(Camera c, Vector3 w, Canvas cv)
    {
        cam = c; world = w; canvas = cv;
        text = GetComponent<TMP_Text>();
        drift = new Vector3(Random.Range(-0.3f, 0.3f), 0f, 0f);
        UpdatePosition();
    }

    void Update()
    {
        t += Time.deltaTime;
        world += (Vector3.up * 1.2f + drift) * Time.deltaTime;
        UpdatePosition();
        float pop = t < 0.12f ? Mathf.Lerp(1.6f, 1f, t / 0.12f) : 1f;
        transform.localScale = Vector3.one * pop;
        if (text != null)
        {
            var c = text.color;
            c.a = Mathf.Clamp01(1f - (t - Duration * 0.6f) / (Duration * 0.4f));
            text.color = c;
        }
        if (t >= Duration) Destroy(gameObject);
    }

    private void UpdatePosition()
    {
        Camera c = cam != null ? cam : Camera.main;
        if (c == null) return;
        Vector3 sp = c.WorldToScreenPoint(world);
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) transform.position = sp;
        else
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)canvas.transform, sp, canvas.worldCamera, out var wp);
            transform.position = wp;
        }
    }
}

/// <summary>Short camera shake that always returns the camera to where it was.</summary>
public class CameraShaker : MonoBehaviour
{
    private float strength, timeLeft, total;
    private Vector3 applied;

    public void Shake(float s, float seconds)
    {
        strength = Mathf.Max(strength * (timeLeft > 0 ? 1f : 0f), s);
        timeLeft = total = Mathf.Max(timeLeft, seconds);
    }

    void LateUpdate()
    {
        transform.localPosition -= applied;
        applied = Vector3.zero;
        if (timeLeft <= 0f) return;
        timeLeft -= Time.deltaTime;
        float k = strength * Mathf.Clamp01(timeLeft / Mathf.Max(0.01f, total));
        applied = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * k;
        transform.localPosition += applied;
    }

    void OnDisable()
    {
        transform.localPosition -= applied;
        applied = Vector3.zero;
        timeLeft = 0f;
    }
}

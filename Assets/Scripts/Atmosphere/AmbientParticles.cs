using UnityEngine;

// Kamerayı takip eden atmosfer parçacıkları:
// - Rüzgârla süzülen sonbahar yaprakları (ışıktan etkilenir)
// - Geceleri yanıp sönen ateş böcekleri (kendi ışığıyla parlar)
public class AmbientParticles : MonoBehaviour
{
    public Texture2D leafSheet;          // FX/Particle/Leaf.png (6 kare)
    public float leavesPerSecond = 4f;
    public Vector2 wind = new Vector2(-0.9f, -0.35f);
    public bool fireflies = true;
    public bool snow;                    // kar yağışı (karlı dünya)
    public float snowPerSecond = 45f;
    public float firefliesAtNight = 14f;
    public Vector2 area = new Vector2(34f, 22f);

    ParticleSystem leaves;
    ParticleSystem flies;

    void Start()
    {
        var cam = Camera.main != null ? Camera.main.transform : transform;
        transform.SetParent(cam, false);
        transform.localPosition = new Vector3(0f, 0f, 10f);

        if (leafSheet != null) leaves = BuildLeaves();
        if (fireflies) flies = BuildFireflies();
        if (snow) BuildSnow();
    }

    void Update()
    {
        if (flies != null)
        {
            var em = flies.emission;
            em.rateOverTime = firefliesAtNight * Mathf.SmoothStep(0f, 1f, Atmosphere.Night);
        }
    }

    ParticleSystem Make(string name, Material mat, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = true;
        main.maxParticles = 300;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(area.x, area.y, 0.1f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.sortingOrder = order;
        return ps;
    }

    ParticleSystem BuildLeaves()
    {
        leafSheet.filterMode = FilterMode.Point;
        var mat = new Material(Mats.Lit);
        mat.mainTexture = leafSheet;
        var ps = Make("Leaves", mat, 40);

        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = 0f;
        main.startSize3D = true;
        main.startSizeX = 0.75f;
        main.startSizeY = 0.44f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.7f), Color.white);

        var em = ps.emission;
        em.rateOverTime = leavesPerSecond;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(wind.x * 0.7f, wind.x * 1.3f);
        vel.y = new ParticleSystem.MinMaxCurve(wind.y * 0.7f, wind.y * 1.4f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 0.4f;

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);

        var tsa = ps.textureSheetAnimation;
        tsa.enabled = true;
        tsa.numTilesX = 6;
        tsa.numTilesY = 1;
        tsa.animation = ParticleSystemAnimationType.WholeSheet;
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 5.99f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Fade(Color.white, 0.12f, 0.85f);

        ps.Play();
        return ps;
    }

    ParticleSystem BuildFireflies()
    {
        var tex = new Texture2D(3, 3);
        var px = new Color[9];
        for (int i = 0; i < 9; i++) px[i] = (i == 4) ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        px[0] = px[2] = px[6] = px[8] = new Color(1f, 1f, 1f, 0f);
        tex.SetPixels(px);
        tex.filterMode = FilterMode.Point;
        tex.Apply();
        var mat = new Material(Mats.Unlit);
        mat.mainTexture = tex;
        var ps = Make("Fireflies", mat, 41);

        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 1f, 0.45f), new Color(1f, 0.9f, 0.45f));

        var em = ps.emission;
        em.rateOverTime = 0f;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.9f;
        noise.frequency = 0.6f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Fade(Color.white, 0.25f, 0.6f);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1.2f), new Keyframe(0.5f, 0.7f), new Keyframe(0.75f, 1.1f), new Keyframe(1f, 0.5f)));

        ps.Play();
        return ps;
    }

    ParticleSystem BuildSnow()
    {
        var tex = new Texture2D(2, 2);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.filterMode = FilterMode.Point;
        tex.Apply();
        var mat = new Material(Mats.Unlit);
        mat.mainTexture = tex;
        var ps = Make("Snow", mat, 42);
        var shape = ps.shape;
        shape.scale = new Vector3(area.x * 1.3f, area.y * 1.3f, 0.1f);

        var main = ps.main;
        main.maxParticles = 600;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.6f), new Color(0.9f, 0.95f, 1f, 1f));

        var em = ps.emission;
        em.rateOverTime = snowPerSecond;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.6f, -0.1f);
        vel.y = new ParticleSystem.MinMaxCurve(-1.3f, -0.6f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 0.5f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Fade(Color.white, 0.1f, 0.85f);

        ps.Play();
        return ps;
    }

    static ParticleSystem.MinMaxGradient Fade(Color c, float inEnd, float outStart)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inEnd), new GradientAlphaKey(1f, outStart), new GradientAlphaKey(0f, 1f) });
        return new ParticleSystem.MinMaxGradient(g);
    }
}

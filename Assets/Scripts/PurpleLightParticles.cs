using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class PurpleLightParticles : MonoBehaviour
{
    // The rectangular prefab is 6 by 3 world units. Preserve its current density at that size.
    const float ReferenceArea = 18f;
    const float BaseParticlesPerSecond = 5f;
    const int BaseStartingParticles = 6;
    const int MaxActiveParticles = 200;
    const int SpawnAttempts = 20;

    [SerializeField] bool scaleEmissionWithArea = false;

    ParticleSystem particles;
    Collider2D lightArea;
    BoxCollider2D rectangle;
    ParticleSystem.Particle[] dots;
    float spawnProgress;
    int groundMask;

    void Start()
    {
        particles = GetComponent<ParticleSystem>();
        lightArea = GetComponentInParent<Collider2D>();
        if (lightArea == null)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Debug.LogWarning("Purple light particles need a parent light collider.", this);
            enabled = false;
            return;
        }

        rectangle = lightArea as BoxCollider2D;
        groundMask = LayerMask.GetMask("Ground");

        var main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.enabled = false;

        particles.Clear();
        particles.Play();
        dots = new ParticleSystem.Particle[Mathf.Min(main.maxParticles, MaxActiveParticles)];

        if (!CanEmit()) return;
        int startingCount = Mathf.Min(dots.Length, Mathf.RoundToInt(BaseStartingParticles * AreaMultiplier()));
        for (int i = 0; i < startingCount; i++) SpawnDot();
    }

    void OnDisable()
    {
        if (particles != null) particles.Clear();
        spawnProgress = 0f;
    }

    void LateUpdate()
    {
        if (!CanEmit())
        {
            if (particles.particleCount > 0) particles.Clear();
            spawnProgress = 0f;
            return;
        }

        int dotCount = particles.GetParticles(dots);
        for (int i = 0; i < dotCount; i++)
        {
            if (!InOpenLight(dots[i].position)) dots[i].remainingLifetime = -1f;
        }
        particles.SetParticles(dots, dotCount);

        spawnProgress += Time.deltaTime * BaseParticlesPerSecond * AreaMultiplier();
        int due = Mathf.FloorToInt(spawnProgress);
        spawnProgress -= due;
        int available = Mathf.Max(0, dots.Length - particles.particleCount);
        for (int i = 0; i < Mathf.Min(due, available); i++) SpawnDot();
    }

    bool CanEmit() => lightArea != null && lightArea.enabled && lightArea.gameObject.activeInHierarchy;

    float AreaMultiplier()
    {
        if (!scaleEmissionWithArea || rectangle == null) return 1f;
        Vector3 scale = rectangle.transform.lossyScale;
        float area = rectangle.size.x * rectangle.size.y * Mathf.Abs(scale.x * scale.y);
        return Mathf.Clamp(area / ReferenceArea, 0.25f, 8f);
    }

    void SpawnDot()
    {
        for (int i = 0; i < SpawnAttempts; i++)
        {
            Vector3 position;
            if (rectangle != null)
            {
                Vector2 half = rectangle.size * 0.5f;
                Vector2 local = rectangle.offset + new Vector2(
                    Random.Range(-half.x, half.x), Random.Range(-half.y, half.y));
                position = rectangle.transform.TransformPoint(new Vector3(local.x, local.y, 0f));
                position.z = transform.position.z;
            }
            else
            {
                Bounds bounds = lightArea.bounds;
                position = new Vector3(Random.Range(bounds.min.x, bounds.max.x),
                    Random.Range(bounds.min.y, bounds.max.y), transform.position.z);
            }

            if (!InOpenLight(position)) continue;
            var dot = new ParticleSystem.EmitParams { position = position };
            particles.Emit(dot, 1);
            return;
        }
    }

    bool InOpenLight(Vector2 point) =>
        lightArea.OverlapPoint(point) && !Physics2D.OverlapPoint(point, groundMask);
}

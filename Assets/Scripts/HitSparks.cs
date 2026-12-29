using UnityEngine;

// Throws a burst of sparks from a hit. Each burst is its own object, so it still plays when the worm dies.
public static class HitSparks
{
    const float Life = 0.5f;
    const float Spread = 75f;   // degrees either side of the direction
    const float Drag = 4f;

    public static void Play(Material material, Vector3 point, Vector3 away, Color color, int count, float speed, float size)
    {
        if (!material) return;

        // The camera looks straight down, so the sparks fan out flat along the floor.
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
        away.Normalize();

        ParticleSystem sparks = Create(material);
        for (int i = 0; i < count; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, Random.Range(-Spread, Spread), 0f) * away;
            sparks.Emit(new ParticleSystem.EmitParams
            {
                position = point + Vector3.up,   // above the cubes, so they aren't hidden
                velocity = direction * (speed * Random.Range(0.3f, 1f)),
                startColor = color,
                startSize = size * Random.Range(0.6f, 1f),
                startLifetime = Life * Random.Range(0.5f, 1f)
            }, 1);
        }
        sparks.Play();
        Object.Destroy(sparks.gameObject, Life + 0.1f);
    }

    static ParticleSystem Create(Material material)
    {
        var sparks = new GameObject("Hit Sparks").AddComponent<ParticleSystem>();
        sparks.Stop();

        var main = sparks.main;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = sparks.emission;
        emission.enabled = false;   // only the burst from Play

        var limit = sparks.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 1000f;        // no speed cap, just the drag below
        limit.drag = Drag;
        limit.multiplyDragByParticleSize = false;
        limit.multiplyDragByParticleVelocity = false;

        var shrink = sparks.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        // Stretched along their movement, so they read as streaks.
        var view = sparks.GetComponent<ParticleSystemRenderer>();
        view.sharedMaterial = material;
        view.renderMode = ParticleSystemRenderMode.Stretch;
        view.velocityScale = 0.06f;
        view.lengthScale = 1f;
        return sparks;
    }
}

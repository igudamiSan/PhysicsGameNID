using UnityEngine;

// Goes next to WormTail. Tiny specks pop off every tail ball, more of them when it moves fast.
public class TailEmbers : MonoBehaviour
{
    public Material emberMaterial;

    public float idlePerSecond = 1f;    // per ball
    public float fastPerSecond = 6f;   // per ball, from fullSpeed up
    public float fullSpeed = 25f;
    public float popSpeed = 4f;
    public float size = 0.2f;           // much smaller than the hit sparks
    public float life = 0.5f;
    public float ballRadius = 0.62f;

    WormTail worm;
    ParticleSystem embers;

    void Awake()
    {
        worm = GetComponent<WormTail>();
        embers = Create();
    }

    void Update()
    {
        foreach (GameObject block in worm.Blocks)
        {
            if (!block) continue;
            Vector3 velocity = block.GetComponent<Rigidbody>().linearVelocity;
            float rate = Mathf.Lerp(idlePerSecond, fastPerSecond, velocity.magnitude / fullSpeed);
            if (Random.value < rate * Time.deltaTime) Pop(block.transform.position, velocity);
        }
    }

    void Pop(Vector3 center, Vector3 velocity)
    {
        // The camera looks straight down, so they jump out sideways to be seen.
        Vector2 side = Random.insideUnitCircle.normalized;
        var out3 = new Vector3(side.x, 0f, side.y);

        embers.Emit(new ParticleSystem.EmitParams
        {
            position = center + out3 * ballRadius + Vector3.up * 0.3f,
            velocity = out3 * (popSpeed * Random.Range(0.4f, 1f)) + velocity * 0.2f,
            startColor = worm.playerColor,
            startSize = size * Random.Range(0.5f, 1f),
            startLifetime = life * Random.Range(0.5f, 1f)
        }, 1);
    }

    ParticleSystem Create()
    {
        var holder = new GameObject("Tail Embers");
        holder.transform.SetParent(transform.parent, false);   // outlives the head, which is switched off on death
        var system = holder.AddComponent<ParticleSystem>();

        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = system.emission;
        emission.enabled = false;   // only the ones from Pop

        var shrink = system.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        system.GetComponent<ParticleSystemRenderer>().sharedMaterial = emberMaterial;
        return system;
    }
}

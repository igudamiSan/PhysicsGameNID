using System.Collections.Generic;
using UnityEngine;

// Goes next to WormTail. Draws a small trail behind every tail cube that moves fast enough.
public class TailTrail : MonoBehaviour
{
    public Material trailMaterial;

    public float minSpeed = 8f;         // no trail below this
    public float fullSpeed = 25f;       // widest and brightest from here up
    public float minWidth = 0.1f;
    public float maxWidth = 0.4f;
    public float minBrightness = 0.2f;
    public float maxBrightness = 6f;    // above 1 makes Bloom glow
    [Min(1f)] public float brightnessPower = 4f;   // higher keeps it dim until closer to fullSpeed
    public float trailTime = 0.2f;
    public float easing = 12f;          // higher reacts faster to speed changes

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    class BlockTrail
    {
        public GameObject block;
        public Rigidbody body;
        public TrailRenderer line;
        public float strength;   // 0 at minSpeed, 1 at fullSpeed
    }

    readonly List<BlockTrail> trails = new List<BlockTrail>();
    readonly HashSet<GameObject> tracked = new HashSet<GameObject>();

    WormTail worm;
    MaterialPropertyBlock properties;

    void Awake()
    {
        worm = GetComponent<WormTail>();
        properties = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        // The tail grows and breaks during play, so keep one trail per cube that still exists.
        foreach (GameObject block in worm.Blocks)
            if (tracked.Add(block)) trails.Add(CreateTrail(block));

        for (int i = trails.Count - 1; i >= 0; i--)
        {
            if (trails[i].block)
            {
                UpdateTrail(trails[i]);
                continue;
            }
            tracked.Remove(trails[i].block);
            Destroy(trails[i].line.gameObject);
            trails.RemoveAt(i);
        }
    }

    // A separate object, so copying a cube to grow the tail doesn't copy its trail too.
    BlockTrail CreateTrail(GameObject block)
    {
        var holder = new GameObject("Tail Trail");
        holder.transform.SetParent(transform.parent, false);
        holder.transform.position = block.transform.position;

        var line = holder.AddComponent<TrailRenderer>();
        line.emitting = false;
        line.sharedMaterial = trailMaterial;
        line.time = trailTime;
        line.minVertexDistance = 0.2f;
        line.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);

        Color color = worm.playerColor;
        line.startColor = color;
        color.a = 0f;
        line.endColor = color;

        return new BlockTrail { block = block, body = block.GetComponent<Rigidbody>(), line = line };
    }

    void UpdateTrail(BlockTrail trail)
    {
        trail.line.transform.position = trail.block.transform.position;

        float speed = trail.body.linearVelocity.magnitude;
        float target = Mathf.InverseLerp(minSpeed, fullSpeed, speed);
        trail.strength = Mathf.Lerp(trail.strength, target, 1f - Mathf.Exp(-easing * Time.deltaTime));

        trail.line.emitting = speed > minSpeed;
        trail.line.widthMultiplier = Mathf.Lerp(minWidth, maxWidth, trail.strength);

        // Width grows evenly, but brightness stays low and climbs steeply near fullSpeed.
        float brightness = Mathf.Lerp(minBrightness, maxBrightness, Mathf.Pow(trail.strength, brightnessPower));
        properties.SetColor(BaseColor, new Color(brightness, brightness, brightness, 1f));
        trail.line.SetPropertyBlock(properties);
    }
}

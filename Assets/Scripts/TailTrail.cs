using System.Collections.Generic;
using UnityEngine;

// Goes next to WormTail. Draws a small trail behind every tail ball that moves fast enough,
// and makes the ball's lava glow brighter along with it.
public class TailTrail : MonoBehaviour
{
    public Material trailMaterial;

    public float minSpeed = 8f;         // no trail below this
    public float fullSpeed = 20f;       // widest and brightest from here up
    public float minWidth = 0.1f;
    public float maxWidth = 0.4f;
    public float minBrightness = 0.2f;
    public float maxBrightness = 6f;    // above 1 makes Bloom glow
    [Min(1f)] public float brightnessPower = 4f;   // higher keeps it dim until closer to fullSpeed
    public float trailTime = 0.2f;
    public float ballBoost = 8f;        // lava glow at fullSpeed, 1 = same as at rest
    [Min(1f)] public float ballPower = 6f;   // higher saves more of the glow for the last bit of speed

    // The head is the weak point, so a short tail never outshines it. A long tail may: that worm is safer.
    [Range(0f, 1f)] public float shortTailGlow = 0.3f;   // share of the speed glow a short tail's balls get
    public int shortTail = 4;           // this many balls or fewer
    public int longTail = 12;           // full glow from here up

    public float easing = 12f;          // higher reacts faster to speed changes

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int Boost = Shader.PropertyToID("_Boost");
    static readonly int Seed = Shader.PropertyToID("_Seed");

    class BlockTrail
    {
        public GameObject block;
        public Rigidbody body;
        public TrailRenderer line;
        public Renderer ball;
        public float seed;       // gives each ball its own lava pattern
        public float strength;   // 0 at minSpeed, 1 at fullSpeed
    }

    readonly List<BlockTrail> trails = new List<BlockTrail>();
    readonly HashSet<GameObject> tracked = new HashSet<GameObject>();

    WormTail worm;
    MaterialPropertyBlock properties;
    MaterialPropertyBlock ballProperties;

    void Awake()
    {
        worm = GetComponent<WormTail>();
        properties = new MaterialPropertyBlock();
        ballProperties = new MaterialPropertyBlock();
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

        return new BlockTrail { block = block, body = block.GetComponent<Rigidbody>(), line = line, ball = block.GetComponent<Renderer>(), seed = Random.Range(0f, 50f) };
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
        float glow = Mathf.Pow(trail.strength, brightnessPower);
        float brightness = Mathf.Lerp(minBrightness, maxBrightness, glow);
        properties.SetColor(BaseColor, new Color(brightness, brightness, brightness, 1f));
        trail.line.SetPropertyBlock(properties);

        // Only the balls dim on a short tail. The trails are thin enough not to outshine the head.
        float power = Mathf.Lerp(shortTailGlow, 1f, Mathf.InverseLerp(shortTail, longTail, worm.TailCount));
        ballProperties.SetFloat(Boost, Mathf.Lerp(1f, ballBoost, Mathf.Pow(trail.strength, ballPower) * power));
        ballProperties.SetFloat(Seed, trail.seed);
        trail.ball.SetPropertyBlock(ballProperties);
    }
}

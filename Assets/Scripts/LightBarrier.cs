using UnityEngine;

// The ring of light around the arena. Fits itself to the inside edges of the walls and flares where they are hit.
[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer))]
public class LightBarrier : MonoBehaviour
{
    const int MaxHits = 8;   // must match HITS in the shader

    public Collider[] walls;           // the Bounds cubes; they only need their colliders
    public float reach = 40f;          // how far past the walls the light may be drawn
    public float flareTime = 0.5f;     // seconds for a flare to settle
    public float fullHitSpeed = 20f;   // a hit this fast gives the strongest flare

    [Header("Attack surge")]
    public float surgeTime = 0.6f;     // seconds for the colour to race round and fade
    public float surgePower = 1.5f;    // how much brighter and longer the streaks get

    [Header("Life")]
    public float leadSpeed = 2.5f;     // how much faster the light moves when someone is far ahead
    public float leadFlares = 0.8f;    // random flare-ups per second from each fan when someone is far ahead
    public float winSpeed = 4f;        // the same two, once a round is won
    public float winFlares = 2.5f;
    public float winFlareSize = 1.6f;
    [Range(0f, 1f)] public float winRest = 0.35f;   // brightness between flare-ups after a win, so they stand out

    static readonly int ArenaId = Shader.PropertyToID("_Arena");
    static readonly int HitsId = Shader.PropertyToID("_Hits");

    static readonly int SurgeId = Shader.PropertyToID("_Surge");
    static readonly int SurgeColorId = Shader.PropertyToID("_SurgeColor");
    static readonly int LeadId = Shader.PropertyToID("_Lead");
    static readonly int ClockId = Shader.PropertyToID("_Clock");
    static readonly int BurstsId = Shader.PropertyToID("_Bursts");
    static readonly int RestId = Shader.PropertyToID("_Rest");
    static readonly int ReachId = Shader.PropertyToID("_Reach");

    const int Fans = 8;   // two from each corner
    readonly float[] heat = new float[Fans];     // jumps up when a fan flares, then dies down
    readonly float[] bursts = new float[Fans];   // follows heat, so flares swell instead of popping
    float rest = 1f;
    float clock;   // the light's own time, so it can speed up without jumping

    readonly Vector4[] hits = new Vector4[MaxHits];
    MaterialPropertyBlock block;
    int next;
    Vector3 surgePoint;
    Color surgeColor;
    float surgeAge = 1f;   // 0 to 1; 1 means no surge
    bool surgeHeld;
    Vector4 lead;          // colour, and how strongly it shows

    // The age where the colour has just reached the far side of the arena, before it fades much.
    const float HeldAge = 0.45f;

    void Start()
    {
        if (!Application.isPlaying) return;
        foreach (Collider wall in walls)
            if (wall) wall.gameObject.AddComponent<BarrierWall>().barrier = this;
    }

    public void Hit(Vector3 point, float speed)
    {
        hits[next] = new Vector4(point.x, point.z, Mathf.Clamp(speed / fullHitSpeed, 0.35f, 1f), 0f);
        next = (next + 1) % MaxHits;
    }

    // Sweeps a colour around the arena, starting at the wall nearest the point.
    // With hold, the colour stays until the scene reloads, and later surges are ignored.
    public void Surge(Color color, Vector3 point, bool hold = false)
    {
        if (surgeHeld) return;
        surgeHeld = hold;

        surgeColor = Vivid(color);
        surgePoint = point;
        surgeAge = 0f;
    }

    // Colours the accents of the light. Strength 0 leaves it white.
    public void SetLead(Color color, float strength)
    {
        lead = Vivid(color);
        lead.w = strength;
    }

    // Stronger than the player's own colour, which would look washed out against the white.
    static Color Vivid(Color color)
    {
        Color.RGBToHSV(color, out float hue, out _, out _);
        return Color.HSVToRGB(hue, 0.95f, 1f).linear;
    }

    void LateUpdate()
    {
        if (walls == null || walls.Length == 0) return;

        if (Application.isPlaying)
        {
            // Fades to about 2% over flareTime.
            float keep = Mathf.Exp(-4f * Time.deltaTime / flareTime);
            for (int i = 0; i < MaxHits; i++) hits[i].z *= keep;
            surgeAge = Mathf.Min(surgeHeld ? HeldAge : 1f, surgeAge + Time.deltaTime / Mathf.Max(0.01f, surgeTime));
            Live(Time.deltaTime);
        }

        Rect arena = InsideWalls();
        transform.position = new Vector3(arena.center.x, transform.position.y, arena.center.y);
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        transform.localScale = new Vector3(arena.width + reach * 2f, arena.height + reach * 2f, 1f);

        block ??= new MaterialPropertyBlock();
        block.SetVector(ArenaId, new Vector4(arena.center.x, arena.center.y, arena.width / 2f, arena.height / 2f));
        block.SetVectorArray(HitsId, hits);
        Vector2 start = NearestEdge(arena, surgePoint);
        block.SetVector(SurgeId, new Vector4(start.x, start.y, surgeAge, surgePower));
        block.SetVector(SurgeColorId, surgeColor);
        block.SetVector(LeadId, lead);
        block.SetFloat(ClockId, clock);
        block.SetFloat(RestId, rest);
        block.SetFloat(ReachId, reach);
        block.SetFloatArray(BurstsId, bursts);
        GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }

    // A bigger lead makes the light quicker and more restless. A win makes it erupt.
    void Live(float dt)
    {
        clock += dt * (surgeHeld ? winSpeed : Mathf.Lerp(1f, leadSpeed, lead.w));
        float rate = surgeHeld ? winFlares : leadFlares * lead.w;
        float size = surgeHeld ? winFlareSize : 0.8f * lead.w;

        // The first sweep of the winner's colour stays at full strength.
        if (surgeHeld && surgeAge >= HeldAge) rest = Mathf.MoveTowards(rest, winRest, 2f * dt);

        for (int i = 0; i < Fans; i++)
        {
            if (Random.value < rate * dt) heat[i] = Mathf.Max(heat[i], size * Random.Range(0.5f, 1.2f));
            heat[i] *= Mathf.Exp(-4f * dt);
            bursts[i] = Mathf.Lerp(bursts[i], heat[i], 1f - Mathf.Exp(-18f * dt));
        }
    }

    static Vector2 NearestEdge(Rect arena, Vector3 point)
    {
        float left = point.x - arena.xMin, right = arena.xMax - point.x;
        float low = point.z - arena.yMin, high = arena.yMax - point.z;
        float nearest = Mathf.Min(left, right, low, high);

        if (nearest == left) return new Vector2(arena.xMin, point.z);
        if (nearest == right) return new Vector2(arena.xMax, point.z);
        return new Vector2(point.x, nearest == low ? arena.yMin : arena.yMax);
    }

    // The space between the walls, seen from above. Long along z means a left or right wall, and the reverse.
    Rect InsideWalls()
    {
        Vector3 middle = Vector3.zero;
        int count = 0;
        foreach (Collider wall in walls)
            if (wall) { middle += wall.bounds.center; count++; }
        middle /= Mathf.Max(1, count);

        Vector2 min = new Vector2(middle.x - 500f, middle.z - 500f), max = new Vector2(middle.x + 500f, middle.z + 500f);
        foreach (Collider wall in walls)
        {
            if (!wall) continue;
            Bounds b = wall.bounds;
            if (b.size.z > b.size.x)
            {
                if (b.center.x < middle.x) min.x = Mathf.Max(min.x, b.max.x);
                else max.x = Mathf.Min(max.x, b.min.x);
            }
            else
            {
                if (b.center.z < middle.z) min.y = Mathf.Max(min.y, b.max.z);
                else max.y = Mathf.Min(max.y, b.min.z);
            }
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}

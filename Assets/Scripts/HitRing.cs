using UnityEngine;

// A ring that spreads out and fades. It is its own object, so it still plays when the worm dies.
public class HitRing : MonoBehaviour
{
    const int Points = 40;
    const float Duration = 0.4f;
    const float Width = 0.5f;

    static Material material;

    LineRenderer line;
    Color color;
    float size, age;

    public static void Spawn(Vector3 position, Color color, float size)
    {
        var ring = new GameObject("Hit Ring").AddComponent<HitRing>();
        ring.transform.position = position + Vector3.up;   // above the cubes, so it isn't hidden
        ring.color = color;
        ring.size = size;
    }

    void Start()
    {
        if (!material) material = new Material(Shader.Find("Sprites/Default"));

        line = gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = Points;
        Draw(0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= Duration) Destroy(gameObject);
        else Draw(age / Duration);
    }

    void Draw(float t)
    {
        float radius = size * (1f - (1f - t) * (1f - t));   // fast at first, then slows
        for (int i = 0; i < Points; i++)
        {
            float angle = i * Mathf.PI * 2f / Points;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
        }

        line.widthMultiplier = Width * (1f - t);
        Color faded = color;
        faded.a = 1f - t;
        line.startColor = line.endColor = faded;
    }
}

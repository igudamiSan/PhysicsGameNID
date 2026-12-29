using UnityEngine;

// Put this on "Washing machine". Pushes the clothes outward as the drum spins.
[RequireComponent(typeof(Rigidbody2D))]
public class CentrifugalForce : MonoBehaviour
{
    [SerializeField] float strength = 1f;   // 1 = realistic, higher = exaggerated
    [SerializeField] float swirl = 1f;      // how strongly clothes are dragged around
    [SerializeField] float radius = 3.2f;   // only affects clothes inside the drum

    Rigidbody2D drum;
    Rigidbody2D[] clothes;

    void Awake()
    {
        drum = GetComponent<Rigidbody2D>();

        // Every piece of clothing has a BallPhysics script
        var items = FindObjectsByType<BallPhysics>(FindObjectsSortMode.None);
        clothes = new Rigidbody2D[items.Length];
        for (int i = 0; i < items.Length; i++)
            clothes[i] = items[i].GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        float omega = drum.angularVelocity * Mathf.Deg2Rad;   // the formula needs radians

        foreach (var rb in clothes)
        {
            if (rb == null) continue;   // destroyed during play

            Vector2 offset = rb.position - drum.position;
            if (offset.magnitude > radius) continue;

            // Outward push: m * w^2 * r
            rb.AddForce(offset * (rb.mass * omega * omega * strength));

            // Drag towards the speed the drum is moving at this point
            Vector2 drumVelocity = new Vector2(-offset.y, offset.x) * omega;
            rb.AddForce((drumVelocity - rb.linearVelocity) * (rb.mass * swirl * Mathf.Abs(omega)));
        }
    }
}

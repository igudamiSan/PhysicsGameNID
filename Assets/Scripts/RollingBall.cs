using UnityEngine;

public class RollingBall : MonoBehaviour
{
    bool used;

    void OnCollisionEnter(Collision collision)
    {
        if (used) return;   // a ball touching two things at once still counts once

        // White cube = has a WormTail. Tail cubes = have a TailBlock.
        if (collision.gameObject.TryGetComponent<WormTail>(out var worm))
        {
            used = true;
            worm.HitHead(collision.GetContact(0).point);
            Destroy(gameObject);
        }
        else if (collision.gameObject.TryGetComponent<TailBlock>(out var block))
        {
            used = true;
            block.owner.AddTailBlock();
            Destroy(gameObject);
        }
        // The arena walls, matched by name so copies like "Bounds (4)" work too.
        else if (collision.gameObject.name.StartsWith("Bounds"))
            Destroy(gameObject);
    }
}

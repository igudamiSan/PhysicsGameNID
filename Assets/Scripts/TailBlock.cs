using UnityEngine;

// Added to each tail cube by WormTail when the game starts.
public class TailBlock : MonoBehaviour
{
    [HideInInspector] public WormTail owner;

    void OnCollisionEnter(Collision collision)
    {
        // Both tails get this call, so a clash costs each worm a block.
        if (collision.gameObject.TryGetComponent<TailBlock>(out var other) && other.owner != owner)
        {
            ContactPoint contact = collision.GetContact(0);
            owner.LoseTailBlock(gameObject, contact.point, -contact.normal);
        }
    }
}

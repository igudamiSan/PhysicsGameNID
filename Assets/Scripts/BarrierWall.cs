using UnityEngine;

// Added to each wall by LightBarrier. Tells it where a player strikes; rolling balls are ignored.
public class BarrierWall : MonoBehaviour
{
    [HideInInspector] public LightBarrier barrier;

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.TryGetComponent<RollingBall>(out _)) return;
        if (barrier) barrier.Hit(collision.GetContact(0).point, collision.relativeVelocity.magnitude);
    }
}

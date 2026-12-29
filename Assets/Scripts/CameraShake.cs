using System.Collections;
using UnityEngine;

// Goes on the camera. MatchManager calls Shake when a player dies.
public class CameraShake : MonoBehaviour
{
    public float duration = 0.5f;
    public float strength = 2f;   // world units at the start, fading to 0

    Vector3 home;

    void Awake()
    {
        home = transform.position;
    }

    public void Shake()
    {
        StopAllCoroutines();
        StartCoroutine(ShakeRoutine());
    }

    IEnumerator ShakeRoutine()
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            Vector2 offset = Random.insideUnitCircle * (strength * (1f - t / duration));
            transform.position = home + transform.right * offset.x + transform.up * offset.y;
            yield return null;
        }
        transform.position = home;
    }
}

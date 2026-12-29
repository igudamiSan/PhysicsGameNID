using System.Collections;
using UnityEngine;

// Goes next to WormTail. Local feedback: the head flashes and a ring spreads from the hit.
public class HitFlash : MonoBehaviour
{
    public Color flashColor = Color.red;
    public float flashTime = 0.3f;
    public float headRingSize = 6f;
    public float blockRingSize = 3f;

    WormTail worm;
    Renderer head;
    Material normalMaterial, flashMaterial;

    void Awake()
    {
        worm = GetComponent<WormTail>();
        head = GetComponent<Renderer>();
        normalMaterial = head.sharedMaterial;
        // The head's own material has no colour setting, so the flash swaps the whole material.
        flashMaterial = new Material(Shader.Find("Sprites/Default")) { color = flashColor };
    }

    void OnEnable()
    {
        worm.HeadHit += OnHeadHit;
        worm.BlockBroken += OnBlockBroken;
    }

    void OnDisable()
    {
        worm.HeadHit -= OnHeadHit;
        worm.BlockBroken -= OnBlockBroken;
    }

    void OnDestroy()
    {
        Destroy(flashMaterial);
    }

    void OnHeadHit(Vector3 point)
    {
        HitRing.Spawn(point, worm.playerColor, headRingSize);
        StopAllCoroutines();
        StartCoroutine(Flash());
    }

    void OnBlockBroken(Vector3 point)
    {
        HitRing.Spawn(point, worm.playerColor, blockRingSize);
    }

    IEnumerator Flash()
    {
        head.sharedMaterial = flashMaterial;
        yield return new WaitForSeconds(flashTime);
        head.sharedMaterial = normalMaterial;
    }
}

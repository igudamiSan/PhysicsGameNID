using System.Collections;
using UnityEngine;

// Goes next to WormTail. Local feedback: the head flashes and sparks fly from the hit.
public class HitFlash : MonoBehaviour
{
    public Color flashColor = Color.red;
    public float flashTime = 0.3f;

    [Header("Sparks")]
    public Material sparkMaterial;
    public int headSparks = 40;
    public int clashSparks = 15;
    public int blockSparks = 8;
    public float sparkSpeed = 30f;
    public float sparkSize = 0.3f;

    WormTail worm;
    Renderer head;
    Material normalMaterial, flashMaterial;

    void Awake()
    {
        worm = GetComponent<WormTail>();
        head = GetComponent<Renderer>();
        normalMaterial = head.sharedMaterial;
        // Swapping the whole material works whatever shader the head uses.
        flashMaterial = new Material(Shader.Find("Sprites/Default")) { color = flashColor };
    }

    void OnEnable()
    {
        worm.HeadHit += OnHeadHit;
        worm.BlockBroken += OnBlockBroken;
        worm.BallBlocked += OnBallBlocked;
    }

    void OnDisable()
    {
        worm.HeadHit -= OnHeadHit;
        worm.BlockBroken -= OnBlockBroken;
        worm.BallBlocked -= OnBallBlocked;
    }

    void OnDestroy()
    {
        Destroy(flashMaterial);
    }

    void OnHeadHit(Vector3 point, Vector3 away)
    {
        Sparks(point, away, headSparks);
        StopAllCoroutines();
        StartCoroutine(Flash());
    }

    void OnBlockBroken(Vector3 point, Vector3 away) => Sparks(point, away, clashSparks);

    void OnBallBlocked(Vector3 point, Vector3 away) => Sparks(point, away, blockSparks);

    void Sparks(Vector3 point, Vector3 away, int count)
    {
        HitSparks.Play(sparkMaterial, point, away, worm.playerColor, count, sparkSpeed, sparkSize);
    }

    IEnumerator Flash()
    {
        head.sharedMaterial = flashMaterial;
        yield return new WaitForSeconds(flashTime);
        head.sharedMaterial = normalMaterial;
    }
}

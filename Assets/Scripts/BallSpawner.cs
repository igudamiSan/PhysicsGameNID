using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

// Rolls balls at the players in turn. MatchManager turns it off when a round ends.
public class BallSpawner : MonoBehaviour
{
    public WormTail[] players;
    public Collider floor;
    public Material ballMaterial;      // optional

    public Material sparkMaterial;     // for the warning; without it balls still wait, but show no sparks
    public float warningTime = 0.7f;   // seconds of sparks before a ball appears

    public float spawnInterval = 1.5f;
    public int ballsPerSpawn = 1;
    public int lowTail = 2;                 // this many blocks or fewer counts as a low tail
    [FormerlySerializedAs("extraBallsPerLostTail")]
    public int extraBallsPerLowTail = 1;    // added for each player with a low tail
    public float spawnRadius = 30f;
    public float minPlayerDistance = 10f;   // never spawn closer than this to either player
    public float ballSize = 1.5f;
    public float ballSpeed = 10f;
    public float aimSpread = 25f;      // degrees off a direct hit
    public float ballLifetime = 12f;

    float timer;
    int nextTarget;   // players take turns being aimed at
    MaterialPropertyBlock look;

    // The round ended, so balls still being warned about must not appear.
    void OnDisable() => StopAllCoroutines();

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < spawnInterval) return;
        timer = 0f;

        int count = ballsPerSpawn + LowTails() * extraBallsPerLowTail;
        for (int i = 0; i < count; i++) SpawnBall();
    }

    int LowTails()
    {
        int low = 0;
        foreach (WormTail p in players)
            if (p.TailCount <= lowTail) low++;
        return low;
    }

    void SpawnBall()
    {
        WormTail player = players[nextTarget];
        Vector3 target = player.transform.position;
        Bounds area = floor.bounds;
        float radius = ballSize / 2f;

        // Near an edge, part of the circle is off the floor, so try a few angles.
        for (int i = 0; i < 30; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 pos = target
                + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * spawnRadius;
            pos.y = area.max.y + radius;

            if (pos.x < area.min.x || pos.x > area.max.x ||
                pos.z < area.min.z || pos.z > area.max.z) continue;
            if (TooClose(pos)) continue;
            // Skip spots that overlap a wall, a tail or another ball. Raised a little to clear the floor.
            if (Physics.CheckSphere(pos + Vector3.up * 0.1f, radius)) continue;

            StartCoroutine(WarnThenLaunch(player, pos));
            nextTarget = (nextTarget + 1) % players.Length;
            return;
        }
    }

    IEnumerator WarnThenLaunch(WormTail player, Vector3 pos)
    {
        if (warningTime > 0f) yield return SpawnWarning.Play(sparkMaterial, pos, warningTime);

        // Something may have moved onto the spot during the warning.
        float radius = ballSize / 2f;
        if (!player || Physics.CheckSphere(pos + Vector3.up * 0.1f, radius)) yield break;

        SpawnWarning.Burst(sparkMaterial, pos);
        Launch(player.transform.position, pos, radius);
    }

    void Launch(Vector3 target, Vector3 pos, float radius)
    {
        Vector3 dir = target - pos;
        dir.y = 0f;
        dir = Quaternion.Euler(0f, Random.Range(-aimSpread, aimSpread), 0f) * dir.normalized;

        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Ball";
        ball.transform.position = pos;
        ball.transform.localScale = Vector3.one * ballSize;
        Renderer view = ball.GetComponent<Renderer>();
        if (ballMaterial) view.sharedMaterial = ballMaterial;
        look ??= new MaterialPropertyBlock();
        look.SetFloat("_Seed", Random.value * 50f);   // so no two balls have the same pattern
        view.SetPropertyBlock(look);

        Rigidbody rb = ball.AddComponent<Rigidbody>();
        rb.mass = 0.05f;               // same as a chain cube, so hits don't fling the chain
        rb.angularDamping = 0f;
        rb.maxAngularVelocity = 50f;   // the default of 7 is too slow for this roll
        rb.linearVelocity = dir * ballSpeed;
        rb.angularVelocity = Vector3.Cross(Vector3.up, dir) * (ballSpeed / radius);

        ball.AddComponent<RollingBall>();
        if (TryGetComponent<BallEmbers>(out var embers)) embers.Track(ball.transform);
        Destroy(ball, ballLifetime);
    }

    bool TooClose(Vector3 pos)
    {
        foreach (WormTail p in players)
            if (Vector3.Distance(p.transform.position, pos) < minPlayerDistance) return true;
        return false;
    }
}

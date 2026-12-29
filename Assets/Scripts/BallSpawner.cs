using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class BallSpawner : MonoBehaviour
{
    public Movement[] players;
    public Collider floor;
    public Material ballMaterial;      // optional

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
    public float restartDelay = 1f;

    float timer;
    int nextTarget;   // players take turns being aimed at
    bool dead;

    void Update()
    {
        if (dead) return;
        timer += Time.deltaTime;
        if (timer < spawnInterval) return;
        timer = 0f;

        int count = ballsPerSpawn + LowTails() * extraBallsPerLowTail;
        for (int i = 0; i < count; i++) SpawnBall();
    }

    int LowTails()
    {
        int low = 0;
        foreach (Movement p in players)
            if (p.TailCount <= lowTail) low++;
        return low;
    }

    void SpawnBall()
    {
        Vector3 target = players[nextTarget].transform.position;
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

            Vector3 dir = target - pos;
            dir.y = 0f;
            dir = Quaternion.Euler(0f, Random.Range(-aimSpread, aimSpread), 0f) * dir.normalized;

            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            ball.transform.position = pos;
            ball.transform.localScale = Vector3.one * ballSize;
            if (ballMaterial) ball.GetComponent<Renderer>().sharedMaterial = ballMaterial;

            Rigidbody rb = ball.AddComponent<Rigidbody>();
            rb.mass = 0.05f;               // same as a chain cube, so hits don't fling the chain
            rb.angularDamping = 0f;
            rb.maxAngularVelocity = 50f;   // the default of 7 is too slow for this roll
            rb.linearVelocity = dir * ballSpeed;
            rb.angularVelocity = Vector3.Cross(Vector3.up, dir) * (ballSpeed / radius);

            ball.AddComponent<RollingBall>();
            Destroy(ball, ballLifetime);
            nextTarget = (nextTarget + 1) % players.Length;
            return;
        }
    }

    bool TooClose(Vector3 pos)
    {
        foreach (Movement p in players)
            if (Vector3.Distance(p.transform.position, pos) < minPlayerDistance) return true;
        return false;
    }

    public void PlayerDied(Movement loser)
    {
        if (dead) return;
        dead = true;
        loser.gameObject.SetActive(false);
        Invoke(nameof(Restart), restartDelay);
    }

    void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
}

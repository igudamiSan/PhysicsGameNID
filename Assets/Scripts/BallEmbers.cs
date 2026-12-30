using System.Collections.Generic;
using UnityEngine;

// Goes next to BallSpawner. Red and blue specks pop off every rolling ball.
public class BallEmbers : MonoBehaviour
{
    public Material emberMaterial;
    // The material glows strongly, so these stay low to keep the balls dimmer than the heads.
    public Color red = new Color(0.5f, 0.03f, 0.03f);
    public Color blue = new Color(0.03f, 0.12f, 0.6f);

    public float perSecond = 16f;   // per ball
    public float popSpeed = 4f;
    public float size = 0.3f;
    public float life = 0.6f;

    readonly List<Transform> balls = new List<Transform>();
    ParticleSystem embers;

    void Awake() => embers = Create();

    public void Track(Transform ball) => balls.Add(ball);

    void Update()
    {
        balls.RemoveAll(ball => !ball);   // destroyed since last frame
        foreach (Transform ball in balls)
            if (Random.value < perSecond * Time.deltaTime) Pop(ball);
    }

    void Pop(Transform ball)
    {
        // The camera looks straight down, so they jump out sideways to be seen.
        float angle = Random.Range(0f, Mathf.PI * 2f);
        var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        embers.Emit(new ParticleSystem.EmitParams
        {
            position = ball.position + side * (ball.localScale.x / 2f) + Vector3.up * 0.3f,
            velocity = side * (popSpeed * Random.Range(0.4f, 1f)),
            startColor = Random.value < 0.5f ? red : blue,
            startSize = size * Random.Range(0.5f, 1f),
            startLifetime = life * Random.Range(0.5f, 1f)
        }, 1);
    }

    ParticleSystem Create()
    {
        var system = new GameObject("Ball Embers").AddComponent<ParticleSystem>();

        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = system.emission;
        emission.enabled = false;   // only the ones from Pop

        var shrink = system.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        system.GetComponent<ParticleSystemRenderer>().sharedMaterial = emberMaterial;
        return system;
    }
}

using System.Collections;
using UnityEngine;

// Flickers small sparks where a ball is about to appear, faster and bigger as the time runs out.
public static class SpawnWarning
{
    // Spark materials glow strongly, so this stays low to keep the warning dimmer than the heads.
    static readonly Color Dim = new Color(0.08f, 0.09f, 0.1f);

    public static IEnumerator Play(Material material, Vector3 point, float seconds)
    {
        float start = Time.time;
        while (Time.time - start < seconds)
        {
            float progress = (Time.time - start) / seconds;
            Vector2 side = Random.insideUnitCircle;
            HitSparks.Play(material, point, new Vector3(side.x, 0f, side.y), Dim,
                Random.Range(1, 4), Mathf.Lerp(4f, 9f, progress), Mathf.Lerp(0.15f, 0.28f, progress));
            yield return new WaitForSeconds(Mathf.Lerp(0.12f, 0.04f, progress));
        }
    }

    // A ring of sparks as the ball arrives.
    public static void Burst(Material material, Vector3 point)
    {
        HitSparks.Play(material, point, Vector3.forward, Dim, 5, 9f, 0.25f);
        HitSparks.Play(material, point, Vector3.back, Dim, 5, 9f, 0.25f);
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Shifts the volume's Split Toning towards the player with the longer tail.
// Expects blue in Shadows and red in Highlights: low balance favours Shadows, high favours Highlights.
public class LeadTint : MonoBehaviour
{
    public Volume volume;
    public WormTail red;
    public WormTail blue;

    [Range(0f, 100f)] public float maxBalance = 50f;   // +this when red dominates, -this when blue does
    public float smoothTime = 0.25f;

    SplitToning splitToning;
    float balance, velocity;

    void Start()
    {
        // .profile is a copy for this scene, so the saved volume asset isn't changed.
        if (volume.profile.TryGet(out splitToning))
            splitToning.balance.overrideState = true;
        else
            enabled = false;
    }

    void Update()
    {
        // 0 when level, 1 when the other player has nothing left. Twice as long gives 0.5.
        int longer = Mathf.Max(red.TailCount, blue.TailCount, 1);
        float lead = (red.TailCount - blue.TailCount) / (float)longer;

        balance = Mathf.SmoothDamp(balance, lead * maxBalance, ref velocity, smoothTime);
        splitToning.balance.value = balance;
    }
}

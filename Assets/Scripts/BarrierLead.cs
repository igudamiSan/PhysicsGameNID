using UnityEngine;

// Goes next to LightBarrier. Colours the light's accents for whoever has the longer tail; they are white when level.
[RequireComponent(typeof(LightBarrier))]
public class BarrierLead : MonoBehaviour
{
    public WormTail red;
    public WormTail blue;

    [Range(0.05f, 1f)] public float fullLead = 0.5f;   // 0.5 = full colour once one tail is twice as long
    public float smoothTime = 0.25f;

    LightBarrier barrier;
    float lead, velocity;   // 1 = Red far ahead, -1 = Blue far ahead

    void Awake() => barrier = GetComponent<LightBarrier>();

    void Update()
    {
        int longer = Mathf.Max(red.TailCount, blue.TailCount, 1);
        float target = (red.TailCount - blue.TailCount) / (float)longer / fullLead;
        lead = Mathf.SmoothDamp(lead, Mathf.Clamp(target, -1f, 1f), ref velocity, smoothTime);

        // Goes through white when the lead changes hands, so red and blue never mix.
        barrier.SetLead(lead > 0f ? red.playerColor : blue.playerColor, Mathf.Abs(lead));
    }
}

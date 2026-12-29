using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Crawls the worm using its hinge joint motors.
// Left/A or Right/D: that half bends down, its tip grips and pulls the body in, then the worm stretches out.
// Hold Up/W: both ends lift into a U and charge a lunge, which the next Left/Right push spends.
public class WormCurl : MonoBehaviour
{
    [Tooltip("In order along the worm, left to right.")]
    public HingeJoint2D[] joints;

    [Header("Bending")]
    public float bendAngle = 35f;     // per joint (keep inside the joint limits)
    public float response = 6f;       // how sharply it closes in on the angle
    public float maxSpeed = 90f;      // degrees per second
    public float motorTorque = 100f;  // must be enough to lift the worm's own weight

    [Header("Up boost")]
    public float chargeTime = 0.8f;   // seconds of Up for a full charge
    public float chargeKeep = 0.5f;   // seconds a full charge lasts after letting go of Up
    public float lungeSpeed = 8f;     // extra speed from a full charge

    [Header("Grip")]
    public float gripFriction = 1.5f;
    public float slipFriction = 0.05f;

    enum Phase { Idle, Land, Push, Stretch }

    Phase phase;
    float phaseTime, charge, boost;
    int dir = 1;

    bool upHeld;
    int held, pressed;

    Rigidbody2D[] bodies;
    Collider2D[] colliders;
    PhysicsMaterial2D grip, slip;
    readonly List<Collider2D> touching = new List<Collider2D>();

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) { upHeld = false; held = 0; return; }

        upHeld = kb.upArrowKey.isPressed || kb.wKey.isPressed;
        held = 0;
        if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) held -= 1;
        if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) held += 1;

        // Remembered until the next physics step, so a very quick tap isn't missed.
        if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) pressed = -1;
        if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) pressed = 1;
    }

    void FixedUpdate()
    {
        Step(upHeld, held, pressed, Time.fixedDeltaTime);
        // A press made mid-stroke only counts if the key is still down when the stroke ends.
        if (phase != Phase.Idle && (phase == Phase.Land || held != pressed)) pressed = 0;
    }

    // One physics step. held = direction key down now, pressed = direction key newly pressed (-1, 0, 1).
    public void Step(bool up, int held, int pressed, float dt)
    {
        if (bodies == null) Setup();
        phaseTime += dt;

        if (phase == Phase.Idle)
        {
            float rate = up ? dt / Mathf.Max(chargeTime, 0.01f) : -dt / Mathf.Max(chargeKeep, 0.01f);
            charge = Mathf.Clamp01(charge + rate);
            if (pressed != 0)
            {
                dir = pressed;
                boost = charge;
                charge = 0f;
                Enter(Phase.Land);
            }
        }

        // Wait for the worm to be down before pushing, or the push only skids.
        if (phase == Phase.Land && ((MaxBend() < 12f && Grounded(Leading(0)) && Grounded(bodies.Length / 2)) || phaseTime > 1f))
            Enter(Phase.Push);

        // Always finish the bend, so quick taps still give a full push.
        if (phase == Phase.Push && held != dir && (LeadBend() > bendAngle * 0.8f || phaseTime > 0.8f))
        {
            Enter(Phase.Stretch);
            foreach (var body in bodies) body.linearVelocity += Vector2.right * (dir * boost * lungeSpeed);
        }

        if (phase == Phase.Stretch && (MaxBend() < 5f || phaseTime > 1f))
        {
            boost = 0f;
            Enter(Phase.Idle);
        }

        DriveJoints(up);
        SetGrip();
    }

    void DriveJoints(bool up)
    {
        float speed = phase == Phase.Land ? maxSpeed * 2f : maxSpeed;
        for (int i = 0; i < joints.Length; i++)
        {
            // Negative angles lift the ends, positive angles press them down.
            float target = 0f;
            if (phase == Phase.Idle && up) target = -bendAngle;
            else if (phase == Phase.Push && IsLeadJoint(i)) target = bendAngle;

            var motor = joints[i].motor;
            motor.motorSpeed = Mathf.Clamp((target - joints[i].jointAngle) * response, -speed, speed);
            motor.maxMotorTorque = motorTorque;
            joints[i].motor = motor;
            joints[i].useMotor = true;
        }
    }

    // Moving needs one end to hold while the other slides; equal friction just rocks in place.
    void SetGrip()
    {
        for (int i = 0; i < colliders.Length; i++)
        {
            int fromTip = dir > 0 ? colliders.Length - 1 - i : i;
            bool grips = true;
            if (phase == Phase.Push) grips = fromTip < 2;
            else if (phase == Phase.Stretch) grips = fromTip > 2 && boost <= 0.05f; // a lunge glides on every block

            var material = grips ? grip : slip;
            if (colliders[i].sharedMaterial != material) colliders[i].sharedMaterial = material;
        }
    }

    void Setup()
    {
        bodies = new Rigidbody2D[joints.Length + 1];
        colliders = new Collider2D[bodies.Length];
        bodies[0] = joints[0].connectedBody;
        for (int i = 0; i < joints.Length; i++) bodies[i + 1] = joints[i].attachedRigidbody;
        for (int i = 0; i < bodies.Length; i++) colliders[i] = bodies[i].GetComponent<Collider2D>();

        grip = new PhysicsMaterial2D("Worm grip") { friction = gripFriction, bounciness = 0f, frictionCombine = PhysicsMaterialCombine2D.Maximum };
        slip = new PhysicsMaterial2D("Worm slip") { friction = slipFriction, bounciness = 0f, frictionCombine = PhysicsMaterialCombine2D.Minimum };
    }

    void OnDestroy()
    {
        if (grip != null) DestroyImmediate(grip);
        if (slip != null) DestroyImmediate(slip);
    }

    void Enter(Phase next)
    {
        phase = next;
        phaseTime = 0f;
    }

    int Leading(int fromTip) => dir > 0 ? bodies.Length - 1 - fromTip : fromTip;

    bool IsLeadJoint(int i) => dir > 0 ? i >= joints.Length / 2 : i < joints.Length / 2;

    bool Grounded(int block)
    {
        colliders[block].GetContacts(touching);
        foreach (var other in touching)
            if (System.Array.IndexOf(colliders, other) < 0) return true;
        return false;
    }

    float MaxBend()
    {
        float max = 0f;
        foreach (var joint in joints) max = Mathf.Max(max, Mathf.Abs(joint.jointAngle));
        return max;
    }

    float LeadBend()
    {
        float sum = 0f;
        int count = 0;
        for (int i = 0; i < joints.Length; i++)
            if (IsLeadJoint(i)) { sum += joints[i].jointAngle; count++; }
        return count > 0 ? sum / count : 0f;
    }
}

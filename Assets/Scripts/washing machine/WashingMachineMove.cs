using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class WashingMachineMove : MonoBehaviour
{
    [SerializeField] float torque = 10f;
    [SerializeField] float maxSpeed = 180f;   // degrees per second
    Rigidbody2D rb;
    float input;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // In 2D, negative rotation is clockwise
        input = 0f;
        if (Input.GetKey(KeyCode.Q)) input -= 1f;   // clockwise
        if (Input.GetKey(KeyCode.E)) input += 1f;   // anticlockwise
    }

    void FixedUpdate()
    {
        // Only push while below the limit in the pressed direction, so the opposite key can always brake.
        // No key = no torque, so the drum coasts (Angular Damping on the Rigidbody2D slows it).
        if (input != 0f && rb.angularVelocity * input < maxSpeed)
            rb.AddTorque(input * torque);
    }
}

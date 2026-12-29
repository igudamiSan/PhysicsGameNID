using UnityEngine;
using UnityEngine.InputSystem;

// Moves a worm's white cube from the keyboard. Tail and health are in WormTail.
public class Movement : MonoBehaviour
{
    public enum Controls { WASD, Arrows }

    public Controls controls;
    public float speed = 10;

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        // The project uses the Input System package only, so the old Input.GetAxis throws.
        Vector2 move = Vector2.zero;

        var kb = Keyboard.current;
        if (kb != null)
        {
            bool wasd = controls == Controls.WASD;
            if ((wasd ? kb.aKey : kb.leftArrowKey).isPressed) move.y += 1;
            if ((wasd ? kb.dKey : kb.rightArrowKey).isPressed) move.y -= 1;
            if ((wasd ? kb.sKey : kb.downArrowKey).isPressed) move.x -= 1;
            if ((wasd ? kb.wKey : kb.upArrowKey).isPressed) move.x += 1;
        }

        move = Vector2.ClampMagnitude(move, 1f);
        rb.AddForce(new Vector3(move.x, 0, move.y) * Time.deltaTime * speed, ForceMode.Impulse);
    }
}

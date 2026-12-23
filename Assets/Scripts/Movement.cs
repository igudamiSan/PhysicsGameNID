using UnityEngine;
using UnityEngine.InputSystem;

public class Movement : MonoBehaviour
{
    public float speed = 10;

    void Update()
    {
        // The project uses the Input System package only, so the old Input.GetAxis throws.
        // Read WASD / arrow keys (and a gamepad left stick if one is connected) instead.
        Vector2 move = Vector2.zero;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.y += 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.y -= 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.x -= 1;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.x += 1;
        }

        var pad = Gamepad.current;
        if (pad != null) move += pad.leftStick.ReadValue();

        move = Vector2.ClampMagnitude(move, 1f);
        transform.Translate(new Vector3(move.x, 0, move.y) * Time.deltaTime * speed);
    }
}

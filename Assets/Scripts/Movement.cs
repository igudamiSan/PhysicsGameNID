using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Goes on a worm's white cube. The worm's tail cubes are its siblings that have a SpringJoint.
// The tail is the worm's health: it dies when no blocks are left.
public class Movement : MonoBehaviour
{
    public enum Controls { WASD, Arrows }

    public Controls controls;
    public float speed = 10;
    [Range(1, 16)] public int tailLength = 9;   // blocks at the start of a round, applied on Play
    [Min(0)] public int maxTailLength = 20;     // blocking balls can't grow the tail past this
    public BallSpawner spawner;
    public float tailLossCooldown = 1f;   // seconds before another clash can cost a block
    public float headHitCooldown = 1f;    // seconds before another head hit can halve the tail

    readonly List<GameObject> tail = new List<GameObject>();   // white cube's end first
    float nextTailLoss;
    float nextHeadHit;

    public int TailCount => tail.Count;

    void Awake()
    {
        foreach (var joint in transform.parent.GetComponentsInChildren<SpringJoint>())
            tail.Add(joint.gameObject);

        SetTailLength();

        foreach (var block in tail)
            block.AddComponent<TailBlock>().owner = this;
    }

    // Trims the tail placed in the scene, or copies its last block, to match tailLength.
    void SetTailLength()
    {
        while (tail.Count > tailLength)
        {
            Destroy(tail[tail.Count - 1]);
            tail.RemoveAt(tail.Count - 1);
        }

        while (tail.Count > 0 && tail.Count < tailLength)
        {
            GameObject last = tail[tail.Count - 1];
            GameObject previous = tail.Count > 1 ? tail[tail.Count - 2] : gameObject;

            GameObject block = Instantiate(last, last.transform.parent);
            block.name = "f (" + (tail.Count + 1) + ")";
            block.transform.position += last.transform.position - previous.transform.position;
            block.GetComponent<SpringJoint>().connectedBody = last.GetComponent<Rigidbody>();
            tail.Add(block);
        }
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
        //transform.Translate(new Vector3(move.x, 0, move.y) * Time.deltaTime * speed, Space.World);
        GetComponent<Rigidbody>().AddForce(new Vector3(move.x, 0, move.y) * Time.deltaTime * speed, ForceMode.Impulse);
    }

    void OnCollisionEnter(Collision collision)
    {
        // The enemy's tail hit this white cube. Our own tail is harmless.
        if (collision.gameObject.TryGetComponent<TailBlock>(out var block) && block.owner != this)
            HitHead();
    }

    // A ball or the enemy's tail hit the white cube: lose half the tail, rounded so the last block can go too.
    public void HitHead()
    {
        if (Time.time < nextHeadHit) return;
        nextHeadHit = Time.time + headHitCooldown;

        int keep = tail.Count / 2;
        while (tail.Count > keep)
        {
            Destroy(tail[tail.Count - 1]);
            tail.RemoveAt(tail.Count - 1);
        }
        DieIfNoTail();
    }

    void DieIfNoTail()
    {
        if (tail.Count == 0) spawner.PlayerDied(this);
    }

    // Grows the tail by one block at the tip. Called when the tail blocks a ball.
    public void AddTailBlock()
    {
        if (tail.Count == 0 || tail.Count >= maxTailLength) return;

        GameObject last = tail[tail.Count - 1];
        GameObject previous = tail.Count > 1 ? tail[tail.Count - 2] : gameObject;
        Vector3 step = (last.transform.position - previous.transform.position).normalized * 1.5f;
        step.y = 0f;   // keep it level with the floor

        // The copy keeps the last block's TailBlock, so it already has the right owner.
        GameObject block = Instantiate(last, last.transform.parent);
        block.name = "f (" + (tail.Count + 1) + ")";
        block.transform.position = last.transform.position + step;

        Rigidbody lastBody = last.GetComponent<Rigidbody>();
        block.GetComponent<SpringJoint>().connectedBody = lastBody;
        block.GetComponent<Rigidbody>().linearVelocity = lastBody.linearVelocity;   // moves with the tail
        tail.Add(block);
    }

    // Removes the block that was hit and links its neighbours together.
    public void LoseTailBlock(GameObject hit)
    {
        int i = tail.IndexOf(hit);
        if (i < 0 || Time.time < nextTailLoss) return;
        nextTailLoss = Time.time + tailLossCooldown;

        if (i < tail.Count - 1)
        {
            // The next block takes over the removed block's link, so it springs into the gap.
            SpringJoint removed = hit.GetComponent<SpringJoint>();
            SpringJoint next = tail[i + 1].GetComponent<SpringJoint>();
            Vector3 anchor = removed.connectedAnchor;

            next.autoConfigureConnectedAnchor = false;   // or Unity would keep the gap as the new spacing
            next.connectedBody = removed.connectedBody;
            next.connectedAnchor = anchor;
        }

        tail.RemoveAt(i);
        Destroy(hit);
        DieIfNoTail();
    }
}

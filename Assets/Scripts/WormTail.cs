using System;
using System.Collections.Generic;
using UnityEngine;

// Goes on a worm's white cube. The tail cubes are its siblings that have a SpringJoint.
// The tail is the worm's health: it dies when no blocks are left.
public class WormTail : MonoBehaviour
{
    public string playerName = "Red";
    public Color playerColor = Color.red;

    [Range(1, 16)] public int tailLength = 9;   // blocks at the start of a round, applied on Play
    [Min(0)] public int maxTailLength = 20;     // blocking balls can't grow the tail past this
    public float tailLossCooldown = 1f;         // seconds before another clash can cost a block
    public float headHitCooldown = 1f;          // seconds before another head hit can halve the tail

    // Feedback, scoring and (later) sound listen to these.
    // The hits pass the contact point and the direction pointing out from this worm.
    public event Action<Vector3, Vector3> HeadHit;
    public event Action<Vector3, Vector3> BlockBroken;
    public event Action<Vector3, Vector3> BallBlocked;
    public event Action<WormTail, Vector3> Attacked;   // the enemy whose tail hit this head, and where
    public event Action<WormTail> Died;

    public int TailCount => tail.Count;
    public IReadOnlyList<GameObject> Blocks => tail;
    public bool Invulnerable { get; set; }      // set on the winner once a round is over

    readonly List<GameObject> tail = new List<GameObject>();   // white cube's end first
    float nextTailLoss;
    float nextHeadHit;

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
        while (tail.Count > tailLength) RemoveTip();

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

    void OnCollisionEnter(Collision collision)
    {
        // The enemy's tail hit this white cube. Our own tail is harmless.
        if (collision.gameObject.TryGetComponent<TailBlock>(out var block) && block.owner != this)
        {
            ContactPoint contact = collision.GetContact(0);
            if (HitHead(contact.point, -contact.normal)) Attacked?.Invoke(block.owner, contact.point);
        }
    }

    // A ball or the enemy's tail hit the white cube: lose half the tail, rounded so the last block can go too.
    // False if the hit didn't count.
    public bool HitHead(Vector3 point, Vector3 away)
    {
        if (Invulnerable || Time.time < nextHeadHit) return false;
        nextHeadHit = Time.time + headHitCooldown;

        int keep = tail.Count / 2;
        while (tail.Count > keep) RemoveTip();

        HeadHit?.Invoke(point, away);
        DieIfNoTail();
        return true;
    }

    // A ball hit the tail: grow by one block.
    public void BlockBall(Vector3 point, Vector3 away)
    {
        BallBlocked?.Invoke(point, away);
        AddTailBlock();
    }

    // Grows the tail by one block at the tip.
    void AddTailBlock()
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
    public void LoseTailBlock(GameObject hit, Vector3 point, Vector3 away)
    {
        int i = tail.IndexOf(hit);
        if (i < 0 || Invulnerable || Time.time < nextTailLoss) return;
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
        BlockBroken?.Invoke(point, away);
        DieIfNoTail();
    }

    void RemoveTip()
    {
        Destroy(tail[tail.Count - 1]);
        tail.RemoveAt(tail.Count - 1);
    }

    void DieIfNoTail()
    {
        if (tail.Count > 0) return;
        Died?.Invoke(this);
        gameObject.SetActive(false);
    }
}

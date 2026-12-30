using UnityEngine;

// Goes next to LightBarrier. The walls surge in a player's colour when their tail hits the enemy's head,
// and in the winner's colour when a player dies, whatever killed them. That one stays until the next round.
[RequireComponent(typeof(LightBarrier))]
public class AttackSurge : MonoBehaviour
{
    public WormTail[] players;

    LightBarrier barrier;

    void Awake() => barrier = GetComponent<LightBarrier>();

    void OnEnable()
    {
        foreach (WormTail p in players)
        {
            p.Attacked += OnAttacked;
            p.Died += OnDied;
        }
    }

    void OnDisable()
    {
        foreach (WormTail p in players)
        {
            if (!p) continue;
            p.Attacked -= OnAttacked;
            p.Died -= OnDied;
        }
    }

    void OnAttacked(WormTail attacker, Vector3 point) => barrier.Surge(attacker.playerColor, point);

    void OnDied(WormTail loser)
    {
        WormTail winner = players[0] == loser ? players[1] : players[0];
        barrier.Surge(winner.playerColor, loser.transform.position, hold: true);
    }
}

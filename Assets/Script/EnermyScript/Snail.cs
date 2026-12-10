using UnityEngine;

public class Snail : Enemy
{
    [Header("Movement")]
    [Tooltip("Distance moved left every physics step. Very slow.")]
    public float moveSpeed = 0.008f;

    [Header("Shell Defense")]
    public bool hasShell = true;
    [Tooltip("Multiplier applied to incoming damage while the shell is up (0.5 = half damage).")]
    public float shellDamageReduction = 0.5f;

    private void Reset()
    {
        maxHealth = 60; // tanky
        enemyType = "Snail";
    }

    private void FixedUpdate()
    {
        if (IsDead) return;

        transform.position -= new Vector3(moveSpeed * UnitScale, 0, 0);
        CheckReachedEnd();
    }

    protected override int ModifyDamage(int damage)
    {
        // Always deal at least 1 damage so weak attacks can't be fully blocked.
        return hasShell ? Mathf.Max(1, Mathf.RoundToInt(damage * shellDamageReduction)) : damage;
    }
}

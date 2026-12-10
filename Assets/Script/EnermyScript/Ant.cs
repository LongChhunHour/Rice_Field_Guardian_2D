using UnityEngine;

public class Ant : Enemy
{
    [Header("Movement")]
    [Tooltip("Distance moved left every physics step.")]
    public float speed = 0.004f;

    private void Reset()
    {
        maxHealth = 30;
        enemyType = "Ant";
    }

    private void FixedUpdate()
    {
        if (IsDead) return;

        transform.position -= new Vector3(speed * UnitScale, 0, 0);
        CheckReachedEnd();
    }
}

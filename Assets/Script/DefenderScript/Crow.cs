using UnityEngine;

public class Crow : MonoBehaviour
{
    [Header("Crow Stats")]
    public float attackRange = 1.5f;      // Slightly longer than frog
    public float attackRate = 0.7f;       // Attacks per second
    public int peckDamage = 20;           // Medium damage (not instant kill)

    [Header("Detection Settings")]
    public float detectionRangeY = 0.3f;  // Strict same lane detection

    private float nextAttackTime;
    private Animator animator;
    private Canvas screenCanvas; // ranges are in canvas units for UI defenders

    private void Start()
    {
        animator = GetComponent<Animator>();
        screenCanvas = VisualUtil.FindScreenCanvas(this);
    }

    private void Update()
    {
        if (Time.time < nextAttackTime) return;

        // The crow can peck any insect, on either side of it.
        float scale = VisualUtil.UnitScale(screenCanvas);
        Enemy target = Enemy.FindClosestInLane(transform.position, attackRange * scale, detectionRangeY * scale);
        if (target == null) return;

        VisualUtil.TrySetTrigger(animator, "Attack");
        target.TakeDamage(peckDamage);
        nextAttackTime = Time.time + 1f / Mathf.Max(0.01f, attackRate);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(transform.position, new Vector3(attackRange * 2f, detectionRangeY * 2f, 0f));

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.2f);
    }
}

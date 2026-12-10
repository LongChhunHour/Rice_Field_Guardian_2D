using System.Collections.Generic;
using UnityEngine;

public class Frog : MonoBehaviour
{
    [Header("Frog Stats")]
    public float attackRange = 1.2f;      // Close range for eating
    public int biteDamage = 100;          // Instant kill damage

    [Header("Digestion System")]
    [Tooltip("Seconds the frog needs to digest before it can eat again.")]
    public float digestionTime = 3f;
    public Color digestingTint = new Color(0.7f, 1f, 0.7f); // Light green

    [Header("Target Types")]
    public List<string> canEat = new List<string> { "Ant", "Grasshopper" };

    [Header("Detection Settings")]
    public float detectionRangeY = 0.3f;  // Strict same lane detection

    private bool isDigesting;
    private float digestionEndTime;
    private Animator animator;
    private Canvas screenCanvas; // ranges are in canvas units for UI defenders
    private Tintable tint;

    public bool IsDigesting => isDigesting;

    private void Start()
    {
        animator = GetComponent<Animator>();
        screenCanvas = VisualUtil.FindScreenCanvas(this);
        tint = new Tintable(gameObject);
    }

    private void Update()
    {
        if (isDigesting)
        {
            if (Time.time < digestionEndTime) return;
            FinishDigestion();
        }

        float scale = VisualUtil.UnitScale(screenCanvas);
        Enemy food = Enemy.FindClosestInLane(transform.position, attackRange * scale, detectionRangeY * scale,
                                             filter: e => canEat.Contains(e.enemyType));
        if (food != null)
        {
            EatEnemy(food);
        }
    }

    private void EatEnemy(Enemy enemy)
    {
        VisualUtil.TrySetTrigger(animator, "Attack");
        enemy.TakeDamage(biteDamage);
        StartDigestion();
    }

    private void StartDigestion()
    {
        isDigesting = true;
        digestionEndTime = Time.time + digestionTime;
        tint.Set(digestingTint);
    }

    private void FinishDigestion()
    {
        isDigesting = false;
        tint.Reset();
        VisualUtil.TrySetTrigger(animator, "Burp");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isDigesting ? Color.gray : Color.green;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = isDigesting ? Color.gray : Color.cyan;
        Gizmos.DrawWireCube(transform.position, new Vector3(attackRange * 2f, detectionRangeY * 2f, 0f));

        Gizmos.color = isDigesting ? Color.yellow : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.2f);

#if UNITY_EDITOR
        // UnityEditor is not available in player builds, so this must stay inside the #if.
        if (isDigesting)
        {
            UnityEditor.Handles.Label(transform.position + Vector3.up,
                "DIGESTING: " + (digestionEndTime - Time.time).ToString("F1") + "s");
        }
#endif
    }
}

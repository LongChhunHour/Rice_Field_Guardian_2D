using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared behaviour for every insect that attacks the rice field
/// (health, damage, death, reaching the field). Ant, Grasshopper and Snail
/// only add their own movement on top of this.
/// </summary>
public abstract class Enemy : MonoBehaviour
{
    private static readonly List<Enemy> active = new List<Enemy>();

    /// <summary>All living enemies in the scene. Used by defenders instead of FindGameObjectsWithTag every frame.</summary>
    public static IReadOnlyList<Enemy> Active => active;

    [Header("Health")]
    public int maxHealth = 30;

    [Header("Type")]
    public string enemyType = "Enemy"; // "Ant", "Grasshopper", "Snail"

    [Header("Rice Field")]
    [Tooltip("When the enemy moves left of this X position it reaches the rice field and the level is lost.")]
    public float endPositionX = -10f;

    protected int currentHealth;
    protected Animator animator;

    private Tintable tint;
    private Coroutine flashRoutine;
    private Canvas screenCanvas;

    /// <summary>Screen pixels per canvas unit (1 for world-space enemies). Multiply movement by this.</summary>
    protected float UnitScale => VisualUtil.UnitScale(screenCanvas);

    public bool IsDead { get; private set; }
    public int CurrentHealth => currentHealth;

    protected virtual void Awake()
    {
        animator = GetComponent<Animator>();
        tint = new Tintable(gameObject);
        screenCanvas = VisualUtil.FindScreenCanvas(this);
        currentHealth = maxHealth;
    }

    protected virtual void OnEnable()
    {
        if (!IsDead && !active.Contains(this)) active.Add(this);
    }

    protected virtual void OnDisable()
    {
        active.Remove(this);
    }

    /// <summary>Lets subclasses change incoming damage (e.g. the snail's shell).</summary>
    protected virtual int ModifyDamage(int damage) => damage;

    public void TakeDamage(int damage)
    {
        if (IsDead) return;

        currentHealth -= ModifyDamage(damage);

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRed());

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private IEnumerator FlashRed()
    {
        tint.Set(Color.red);
        yield return new WaitForSeconds(0.1f);
        tint.Reset();
        flashRoutine = null;
    }

    protected virtual void Die()
    {
        if (IsDead) return;
        IsDead = true;
        active.Remove(this);

        // Stop projectiles from hitting a corpse during the death animation.
        foreach (Collider2D col in GetComponents<Collider2D>())
        {
            col.enabled = false;
        }

        VisualUtil.TrySetTrigger(animator, "Die");
        Destroy(gameObject, 0.2f);
    }

    /// <summary>Call after moving. Ends the level if this enemy reached the rice field.</summary>
    protected void CheckReachedEnd()
    {
        if (IsDead || transform.position.x >= endPositionX) return;

        IsDead = true;
        active.Remove(this);
        Destroy(gameObject);
        GameFlow.LoadLoseScene();
    }

    /// <summary>
    /// Finds the closest living enemy in the same lane.
    /// </summary>
    /// <param name="from">Position of the defender.</param>
    /// <param name="range">Maximum distance.</param>
    /// <param name="laneHalfHeight">How far above/below the defender still counts as "same lane".</param>
    /// <param name="rightOnly">Only consider enemies to the right, measuring X distance (used by the spider).</param>
    /// <param name="filter">Optional extra condition, e.g. what a frog can eat.</param>
    public static Enemy FindClosestInLane(Vector3 from, float range, float laneHalfHeight,
                                          bool rightOnly = false, Predicate<Enemy> filter = null)
    {
        Enemy closest = null;
        float closestDistance = range;

        foreach (Enemy enemy in active)
        {
            if (enemy == null || enemy.IsDead) continue;

            Vector3 pos = enemy.transform.position;
            if (Mathf.Abs(pos.y - from.y) > laneHalfHeight) continue;

            float distance;
            if (rightOnly)
            {
                distance = pos.x - from.x;
                if (distance <= 0f) continue;
            }
            else
            {
                distance = Vector3.Distance(from, pos);
            }

            if (distance >= closestDistance) continue;
            if (filter != null && !filter(enemy)) continue;

            closest = enemy;
            closestDistance = distance;
        }

        return closest;
    }
}

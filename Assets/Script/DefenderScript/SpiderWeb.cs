using UnityEngine;

public class SpiderWeb : MonoBehaviour
{
    [Header("Projectile Settings")]
    public float speed = 8f;
    public int damage = 10;
    [Tooltip("Seconds before a web that hit nothing disappears.")]
    public float lifetime = 3f;

    private Vector3 direction = Vector3.right;
    private bool hasHit;

    private void Awake()
    {
        // Kinematic trigger body so OnTriggerEnter2D fires without physics pushing anything.
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.3f;
            col = circle;
        }
        col.isTrigger = true;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sortingOrder = 10; // Draw on top of the field
        }
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    public void Initialize(Transform enemyTarget, int webDamage)
    {
        damage = webDamage;

        if (enemyTarget != null)
        {
            direction = (enemyTarget.position - transform.position).normalized;
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    private void Update()
    {
        transform.position += direction * speed * Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy == null || enemy.IsDead) return;

        hasHit = true; // A web only damages one insect
        enemy.TakeDamage(damage);
        Destroy(gameObject);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.3f);
    }
}

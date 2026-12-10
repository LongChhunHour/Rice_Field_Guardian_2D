using UnityEngine;

public class Spider : MonoBehaviour
{
    [Header("Spider Stats")]
    public float attackRange = 8f;        // Shoots enemies up to this far to the right
    public float attackRate = 1f;         // Shots per second
    public int webDamage = 10;

    [Header("Projectile Setup")]
    public GameObject spiderWebPrefab;    // Drag SpiderWeb prefab here
    public Transform shootPoint;          // Where the web spawns from

    [Header("Detection Settings")]
    public float detectionRangeY = 0.3f;  // Straight lane: very narrow Y detection

    private float nextAttackTime;
    private Animator animator;
    private Canvas screenCanvas; // ranges are in canvas units for UI defenders

    private void Start()
    {
        animator = GetComponent<Animator>();
        screenCanvas = VisualUtil.FindScreenCanvas(this);

        if (shootPoint == null)
        {
            GameObject shootObj = new GameObject("ShootPoint");
            shootObj.transform.SetParent(transform, false);
            shootObj.transform.localPosition = new Vector3(0.5f, 0f, 0f);
            shootPoint = shootObj.transform;
        }

        if (spiderWebPrefab == null)
        {
            Debug.LogWarning("Spider: spiderWebPrefab is not assigned, the spider cannot shoot.", this);
        }
    }

    private void Update()
    {
        if (spiderWebPrefab == null || Time.time < nextAttackTime) return;

        float scale = VisualUtil.UnitScale(screenCanvas);
        Enemy target = Enemy.FindClosestInLane(transform.position, attackRange * scale, detectionRangeY * scale, rightOnly: true);
        if (target == null) return;

        ShootWeb(target);
        nextAttackTime = Time.time + 1f / Mathf.Max(0.01f, attackRate);
    }

    private void ShootWeb(Enemy target)
    {
        VisualUtil.TrySetTrigger(animator, "Attack");

        Vector3 spawnPosition = shootPoint.position;
        spawnPosition.z = 0f; // Keep it in front of the camera

        GameObject web = Instantiate(spiderWebPrefab, spawnPosition, Quaternion.identity);

        SpiderWeb webScript = web.GetComponent<SpiderWeb>();
        if (webScript != null)
        {
            webScript.Initialize(target.transform, webDamage);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 start = transform.position;
        Vector3 end = start + Vector3.right * attackRange;

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(start + Vector3.right * attackRange * 0.5f,
                            new Vector3(attackRange, detectionRangeY * 2f, 0f));

        Gizmos.color = Color.red;
        Gizmos.DrawLine(start, end);
    }
}

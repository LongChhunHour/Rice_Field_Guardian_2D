using UnityEngine;

public class Grasshopper : Enemy
{
    [Header("Movement")]
    [Tooltip("Distance walked left every physics step between jumps.")]
    public float moveSpeed = 0.03f;
    [Tooltip("How fast a jump completes (1 = one second per jump, 2 = half a second).")]
    public float jumpSpeed = 0.08f;
    public float jumpDistance = 1.5f;
    public float jumpInterval = 2f;
    public float jumpHeight = 0.5f;

    private float nextJumpTime;
    private bool isJumping;
    private Vector3 jumpStartPos;
    private Vector3 jumpTargetPos;
    private float jumpProgress;

    private void Reset()
    {
        maxHealth = 20;
        enemyType = "Grasshopper";
    }

    private void Start()
    {
        nextJumpTime = Time.time + Random.Range(0.5f, jumpInterval);
    }

    // FixedUpdate (instead of Update) so walking speed no longer depends on the frame rate.
    private void FixedUpdate()
    {
        if (IsDead) return;

        if (isJumping)
        {
            PerformJump();
        }
        else
        {
            transform.position -= new Vector3(moveSpeed * UnitScale, 0, 0);

            if (Time.time >= nextJumpTime)
            {
                StartJump();
            }
        }

        CheckReachedEnd();
    }

    private void StartJump()
    {
        isJumping = true;
        jumpProgress = 0f;
        jumpStartPos = transform.position;
        jumpTargetPos = jumpStartPos + new Vector3(-jumpDistance * UnitScale, 0, 0);

        VisualUtil.TrySetTrigger(animator, "Jump");
    }

    private void PerformJump()
    {
        jumpProgress += jumpSpeed * Time.fixedDeltaTime;

        if (jumpProgress >= 1f)
        {
            transform.position = jumpTargetPos;
            isJumping = false;
            nextJumpTime = Time.time + jumpInterval;
            return;
        }

        // Move along a parabola-like arc: up, then back down to the lane.
        float xPos = Mathf.Lerp(jumpStartPos.x, jumpTargetPos.x, jumpProgress);
        float yPos = jumpStartPos.y + Mathf.Sin(jumpProgress * Mathf.PI) * jumpHeight * UnitScale;
        transform.position = new Vector3(xPos, yPos, transform.position.z);
    }
}

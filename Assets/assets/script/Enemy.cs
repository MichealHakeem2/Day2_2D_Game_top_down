using System.Collections;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public int maxHealth = 3;
    public float moveSpeed = 2f;
    public float chaseRange = 5.5f;
    public float stopDistance = 0.05f;
    public float patrolDistance = 2.5f;
    public bool patrolHorizontal = true;

    public int contactDamage = 1;
    public float knockbackForce = 8f;
    public float knockbackTime = 0.2f;
    public float hurtFlashTime = 0.15f;
    public float destroyDelay = 1.2f;

    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public Rigidbody2D body;
    public Collider2D bodyCollider;

    public int CurrentHealth;
    public bool IsDead;
    public int KnockbackCount;
    public Vector2 LastKnockbackVelocity;

    Transform target;
    PlayerHealth targetHealth;
    Vector2 startPosition;
    int patrolDirection = 1;
    float knockbackTimer;
    Vector2 knockbackVelocity;
    Coroutine flashRoutine;

    public bool IsKnockedBack
    {
        get { return knockbackTimer > 0f; }
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (bodyCollider == null)
            bodyCollider = GetComponent<Collider2D>();
    }

    void Start()
    {
        startPosition = transform.position;
        CurrentHealth = maxHealth;
        IsDead = false;

        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;
    }

    void FixedUpdate()
    {
        if (IsDead)
            return;

        if (knockbackTimer > 0f)
        {
            knockbackTimer = knockbackTimer - Time.fixedDeltaTime;
            body.linearVelocity = knockbackVelocity;

            if (animator != null)
                animator.SetFloat("Speed", 0f);

            return;
        }

        if (target == null)
            FindPlayer();

        Vector2 velocity = Vector2.zero;

        if (target != null)
        {
            Vector2 toTarget = (Vector2)target.position - (Vector2)transform.position;
            float distance = toTarget.magnitude;
            bool playerAlive = true;

            if (targetHealth != null)
                playerAlive = !targetHealth.IsDead;

            if (playerAlive && distance <= chaseRange && distance > stopDistance)
                velocity = toTarget.normalized * moveSpeed;
        }

        if (velocity == Vector2.zero && patrolDistance > 0f)
        {
            float offset = transform.position.x - startPosition.x;

            if (!patrolHorizontal)
                offset = transform.position.y - startPosition.y;

            if (offset > patrolDistance)
                patrolDirection = -1;
            else if (offset < -patrolDistance)
                patrolDirection = 1;

            float patrolSpeed = moveSpeed * 0.6f;

            if (patrolHorizontal)
                velocity = new Vector2(patrolDirection * patrolSpeed, 0f);
            else
                velocity = new Vector2(0f, patrolDirection * patrolSpeed);
        }

        if (spriteRenderer != null && Mathf.Abs(velocity.x) > 0.01f)
            spriteRenderer.flipX = velocity.x < 0f;

        body.linearVelocity = velocity;

        if (animator != null)
            animator.SetFloat("Speed", velocity.magnitude);
    }

    void FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
            return;

        target = player.transform;
        targetHealth = player.GetComponent<PlayerHealth>();
    }

    public void TakeDamage(int amount)
    {
        Vector2 direction = Vector2.right;

        if (target != null)
            direction = (Vector2)transform.position - (Vector2)target.position;

        TakeDamage(amount, direction);
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (IsDead || amount <= 0)
            return;

        CurrentHealth = CurrentHealth - amount;

        if (CurrentHealth < 0)
            CurrentHealth = 0;

        Debug.Log("Enemy health: " + CurrentHealth + "/" + maxHealth);

        if (CurrentHealth <= 0)
        {
            Die();
            return;
        }

        if (hitDirection.sqrMagnitude < 0.0001f)
            hitDirection = Vector2.right;

        knockbackVelocity = hitDirection.normalized * knockbackForce;
        LastKnockbackVelocity = knockbackVelocity;
        knockbackTimer = knockbackTime;
        KnockbackCount = KnockbackCount + 1;
        body.linearVelocity = knockbackVelocity;

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(HurtFlash());
    }

    IEnumerator HurtFlash()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 1f);

        yield return new WaitForSeconds(hurtFlashTime);

        if (spriteRenderer != null && !IsDead)
            spriteRenderer.color = Color.white;

        flashRoutine = null;
    }

    void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        CurrentHealth = 0;
        knockbackTimer = 0f;
        Debug.Log("Enemy defeated");

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = new Color(0.6f, 0.6f, 0.6f, 1f);

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        if (bodyCollider != null)
            bodyCollider.enabled = false;

        if (animator != null)
            animator.SetTrigger("Dead");

        Destroy(gameObject, destroyDelay);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamagePlayer(collision.collider);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.collider);
    }

    void TryDamagePlayer(Collider2D other)
    {
        if (IsDead || other == null || !other.CompareTag("Player"))
            return;

        PlayerHealth health = other.GetComponent<PlayerHealth>();

        if (health == null)
            health = other.GetComponentInParent<PlayerHealth>();

        if (health != null)
            health.TakeDamage(contactDamage, transform.position);
    }
}

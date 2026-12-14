using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public class Enemy : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 10;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float chaseRange = 5.5f;
    public float stopDistance = 0.05f;

    [Header("Combat")]
    public int contactDamage = 1;

    [Header("Death")]
    public float destroyDelay = 1.2f;

    [Header("References")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public Rigidbody2D body;
    public Collider2D bodyCollider;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int DeadHash = Animator.StringToHash("Dead");

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    Transform target;
    PlayerHealth targetHealth;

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
        CurrentHealth = Mathf.Max(1, maxHealth);
        IsDead = false;
    }

    void FixedUpdate()
    {
        if (IsDead)
            return;

        if (target == null)
        {
            FindPlayer();
            if (target == null)
                return;
        }

        Vector2 toTarget = (Vector2)target.position - (Vector2)transform.position;
        float distance = toTarget.magnitude;
        Vector2 velocity = Vector2.zero;

        bool playerAlive = targetHealth == null || !targetHealth.IsDead;

        if (playerAlive && distance <= chaseRange && distance > stopDistance)
        {
            velocity = toTarget.normalized * moveSpeed;

            if (spriteRenderer != null)
                spriteRenderer.flipX = velocity.x < 0f;
        }

        body.linearVelocity = velocity;

        if (animator != null)
            animator.SetFloat(SpeedHash, velocity.magnitude);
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
        if (IsDead || amount <= 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);

        if (CurrentHealth <= 0)
            Die();
    }

    void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        CurrentHealth = 0;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        if (bodyCollider != null)
            bodyCollider.enabled = false;

        if (animator != null)
            animator.SetTrigger(DeadHash);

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
            health.TakeDamage(contactDamage);
    }
}

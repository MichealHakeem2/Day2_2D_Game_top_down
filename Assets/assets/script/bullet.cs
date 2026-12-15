using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float lifeTime = 3f;
    public int damage = 1;

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || other.isTrigger)
            return;

        if (other.CompareTag("Player"))
            return;

        if (other.GetComponentInParent<PlayerHealth>() != null)
            return;

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            Vector2 direction = body != null && body.linearVelocity.sqrMagnitude > 0.01f
                ? body.linearVelocity.normalized
                : (Vector2)transform.right;
            enemy.TakeDamage(damage, direction);
        }

        Destroy(gameObject);
    }
}

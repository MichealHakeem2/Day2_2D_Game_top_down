using UnityEngine;

public class WaterZone : MonoBehaviour
{
    public float slowFactor = 0.5f;
    public Vector2 carryVelocity = new Vector2(0f, -1.2f);
    public int damage = 1;
    public float damageInterval = 1f;

    float nextDamageTime;

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();

        if (movement != null)
            movement.SetWater(slowFactor, carryVelocity);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();

        if (movement == null)
            return;

        movement.SetWater(slowFactor, carryVelocity);

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();

        if (health != null && !health.IsDead && Time.time >= nextDamageTime)
        {
            nextDamageTime = Time.time + damageInterval;
            health.TakeDamage(damage, transform.position, false);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();

        if (movement != null)
            movement.ClearWater();
    }
}

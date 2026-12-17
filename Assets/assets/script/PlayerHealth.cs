using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 5;
    public float invincibilityTime = 1f;

    public float knockbackForce = 9f;
    public float knockbackLockTime = 0.22f;

    public Animator animator;
    public PlayerMovement movement;
    public Rigidbody2D body;
    public SpriteRenderer spriteRenderer;

    public int CurrentHealth;
    public bool IsDead;
    public float LastDamageTime = -10f;
    public int DamageTakenCount;
    public Vector3 LastDamageSource;
    public event Action<int, int> HealthChanged;

    float invincibleUntil;
    Coroutine flashRoutine;

    public bool IsInvincible
    {
        get { return Time.time < invincibleUntil; }
    }

    void Awake()
    {
        CurrentHealth = maxHealth;
        body = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (movement == null)
            movement = GetComponent<PlayerMovement>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        CurrentHealth = maxHealth;
        IsDead = false;
        invincibleUntil = 0f;

        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;

        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        TakeDamage(amount, transform.position, false);
    }

    public void TakeDamage(int amount, Vector2 sourcePosition)
    {
        TakeDamage(amount, sourcePosition, true);
    }

    public void TakeDamage(int amount, Vector2 sourcePosition, bool applyKnockback)
    {
        if (IsDead || amount <= 0 || IsInvincible)
            return;

        invincibleUntil = Time.time + invincibilityTime;
        LastDamageTime = Time.time;
        LastDamageSource = sourcePosition;
        DamageTakenCount = DamageTakenCount + 1;
        CurrentHealth = CurrentHealth - amount;

        if (CurrentHealth < 0)
            CurrentHealth = 0;

        Debug.Log("Player health: " + CurrentHealth + "/" + maxHealth);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0)
        {
            Die();
            return;
        }

        if (animator != null)
            animator.SetTrigger("Hurt");

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(HurtFlash());

        if (applyKnockback && movement != null)
        {
            Vector2 direction = (Vector2)transform.position - sourcePosition;

            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector2.down;

            movement.ApplyKnockback(direction.normalized * knockbackForce, knockbackLockTime);
        }
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;

        CurrentHealth = CurrentHealth + amount;

        if (CurrentHealth > maxHealth)
            CurrentHealth = maxHealth;

        Debug.Log("Player healed. Health: " + CurrentHealth + "/" + maxHealth);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    IEnumerator HurtFlash()
    {
        if (spriteRenderer == null)
        {
            flashRoutine = null;
            yield break;
        }

        spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 1f);
        yield return new WaitForSeconds(0.12f);

        while (Time.time < invincibleUntil && !IsDead)
        {
            spriteRenderer.color = new Color(1f, 1f, 1f, 0.45f);
            yield return new WaitForSeconds(0.07f);
            spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(0.07f);
        }

        spriteRenderer.color = Color.white;
        flashRoutine = null;
    }

    void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        CurrentHealth = 0;
        Debug.Log("Game Over");

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;

        if (movement != null)
        {
            if (movement.weaponPivot != null)
                movement.weaponPivot.gameObject.SetActive(false);

            movement.enabled = false;
        }

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        if (animator != null)
            animator.SetTrigger("Death");

        StartCoroutine(LoadGameOver());
    }

    IEnumerator LoadGameOver()
    {
        yield return new WaitForSecondsRealtime(1.2f);
        SceneManager.LoadScene("Assets/Scenes/GameOver.unity");
    }
}

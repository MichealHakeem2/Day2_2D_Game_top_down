using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(Rigidbody2D))]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 1;

    [Header("Death")]
    public string deathStateName = "Death";
    [Min(0f)] public float deathExitDelay = 0.25f;

    [Header("References")]
    public Animator animator;
    public PlayerMovement movement;
    public Rigidbody2D body;

    static readonly int DeathHash = Animator.StringToHash("Death");

    public static bool suppressAutoExit;
    public static bool AutoExitRequested { get; private set; }
    public static int AutoExitRequestCount { get; private set; }

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }
    public bool DeathAnimationFinished { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        suppressAutoExit = false;
        AutoExitRequested = false;
        AutoExitRequestCount = 0;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (animator == null)
            animator = GetComponent<Animator>();
        if (movement == null)
            movement = GetComponent<PlayerMovement>();
    }

    void Start()
    {
        CurrentHealth = Mathf.Max(1, maxHealth);
        IsDead = false;
        DeathAnimationFinished = false;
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
            animator.SetTrigger(DeathHash);

        StartCoroutine(WaitForDeathAnimationAndExit());
    }

    IEnumerator WaitForDeathAnimationAndExit()
    {
        yield return null;

        float startTimeout = 2f;
        while (animator != null &&
               !animator.GetCurrentAnimatorStateInfo(0).IsName(deathStateName) &&
               startTimeout > 0f)
        {
            startTimeout -= Time.unscaledDeltaTime;
            yield return null;
        }

        float playTimeout = 5f;
        while (animator != null && playTimeout > 0f)
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.IsName(deathStateName) && info.normalizedTime >= 1f)
                break;

            playTimeout -= Time.unscaledDeltaTime;
            yield return null;
        }

        DeathAnimationFinished = true;

        if (deathExitDelay > 0f)
            yield return new WaitForSecondsRealtime(deathExitDelay);

        RequestExit();
    }

    public static void RequestExit()
    {
        AutoExitRequested = true;
        AutoExitRequestCount++;

        if (suppressAutoExit)
            return;

#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public static void ResetExitStateForTests()
    {
        AutoExitRequested = false;
        AutoExitRequestCount = 0;
    }
}

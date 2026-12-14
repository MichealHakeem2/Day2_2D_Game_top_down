using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

#if UNITY_EDITOR
using UnityEditor;
#endif

public static class T2PlayProbe
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.GetCommandLineArgs().Contains("-t2play"))
            return;

        var host = new GameObject("T2PlayProbe");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<T2PlayProbeRunner>();
    }
}

public class T2PlayProbeRunner : MonoBehaviour
{
    readonly StringBuilder report = new StringBuilder();
    int failures;
    int errorCount;
    int warningCount;

    void Awake()
    {
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
    }

    void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            errorCount++;
            report.AppendLine("UNITY-ERROR: " + condition);
        }
        else if (type == LogType.Warning)
        {
            warningCount++;
            report.AppendLine("UNITY-WARNING: " + condition);
        }
    }

    void Check(bool condition, string message)
    {
        report.AppendLine((condition ? "PASS" : "FAIL") + " - " + message);
        if (!condition)
            failures++;
    }

    void ReleaseAll()
    {
        if (Keyboard.current != null)
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        if (Mouse.current != null)
            InputSystem.QueueStateEvent(Mouse.current, new MouseState());
    }

    IEnumerator Start()
    {
        report.AppendLine("=== T2 TOP-DOWN PLAY-MODE TEST ===");

        PlayerHealth.suppressAutoExit = true;
        PlayerHealth.ResetExitStateForTests();

        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif

        if (Keyboard.current == null)
        {
            InputSystem.AddDevice<Keyboard>();
            yield return null;
        }
        else
        {
            InputSystem.EnableDevice(Keyboard.current);
        }

        if (Mouse.current == null)
            InputSystem.AddDevice<Mouse>();
        else
            InputSystem.EnableDevice(Mouse.current);

        yield return new WaitForSecondsRealtime(0.8f);

        var player = GameObject.Find("Player");
        Check(player != null, "Player found in play mode");
        if (player == null)
        {
            Finish();
            yield break;
        }

        Check(player.CompareTag("Player"), "CompareTag('Player') resolves at runtime (tag is defined)");

        var body = player.GetComponent<Rigidbody2D>();
        var animator = player.GetComponent<Animator>();
        var movement = player.GetComponent<PlayerMovement>();
        var camera = Camera.main;
        Transform pivot = player.transform.Find("WeaponPivot");

        Check(body != null && movement != null && animator != null, "Player components present");
        Check(camera != null, "Main Camera found");
        Check(animator != null && animator.runtimeAnimatorController != null, "Animator controller active");

        Check(animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Starts in Idle state");

        Vector3 start = player.transform.position;
        Vector3 camStart = camera.transform.position;

        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W, Key.D));
        float moveStartTime = Time.time;

        yield return new WaitForSecondsRealtime(0.35f);

        float earlySpeed = animator.GetFloat("Speed");
        Check(earlySpeed > 0.1f, $"Animator Speed > 0.1 while moving ({earlySpeed:F2})");
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"),
            "Animator switches to Walk while moving");

        yield return new WaitForSecondsRealtime(0.65f);

        float elapsed = Time.time - moveStartTime;
        Vector3 delta = player.transform.position - start;
        float averageSpeed = delta.magnitude / Mathf.Max(elapsed, 0.001f);

        Check(delta.x > 0.5f && delta.y > 0.5f, $"W+D moves up-right (dx {delta.x:F2}, dy {delta.y:F2})");
        Check(averageSpeed > 3f && averageSpeed <= 6.35f,
            $"Diagonal average speed {averageSpeed:F2} u/s (maxSpeed 6)");
        Check(body.linearVelocity.magnitude <= 6.35f,
            $"Current speed {body.linearVelocity.magnitude:F2} u/s within maxSpeed");
        Check(Mathf.Abs(player.transform.eulerAngles.z) < 0.01f, "Player body rotation stays 0 while moving");

        float camDistance = Vector2.Distance(camera.transform.position, player.transform.position);
        Check(camDistance < 3f, $"Camera follows player (distance {camDistance:F2})");
        Check(Vector3.Distance(camera.transform.position, camStart) > 0.5f, "Camera moved with player");
        Check((camera.transform.position - camStart).magnitude < delta.magnitude,
            "Camera trails behind during movement (smooth follow, not snapping)");

        ReleaseAll();
        yield return new WaitForSecondsRealtime(3.2f);

        Check(body.linearVelocity.magnitude < 0.3f, $"Player slows down after releasing keys ({body.linearVelocity.magnitude:F2} u/s)");
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Animator returns to Idle after stopping");

        if (pivot != null && camDistance < 3f && Screen.width > 4 && Screen.height > 4)
        {
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            InputSystem.QueueStateEvent(Mouse.current,
                new MouseState { position = center + new Vector2(Screen.width * 0.3f, 0f) });
            yield return new WaitForSecondsRealtime(0.2f);

            float rightAngle = Mathf.DeltaAngle(0f, pivot.eulerAngles.z);
            Check(Mathf.Abs(rightAngle) < 15f, $"Weapon pivot aims right toward mouse (angle {rightAngle:F1})");
            Check(Mathf.Abs(player.transform.eulerAngles.z) < 0.01f, "Body does not rotate while aiming");

            InputSystem.QueueStateEvent(Mouse.current,
                new MouseState { position = center - new Vector2(Screen.width * 0.3f, 0f) });
            yield return new WaitForSecondsRealtime(0.2f);

            float leftAngle = Mathf.DeltaAngle(0f, pivot.eulerAngles.z);
            Check(Mathf.Abs(Mathf.Abs(leftAngle) - 180f) < 15f, $"Weapon pivot aims left toward mouse (angle {leftAngle:F1})");
            Check(pivot.localScale.y < 0f, "Weapon flips upright when aiming left");
            Check(Mathf.Abs(player.transform.eulerAngles.z) < 0.01f, "Body still does not rotate while aiming left");

            InputSystem.QueueStateEvent(Mouse.current,
                new MouseState { position = center + new Vector2(Screen.width * 0.3f, 0f), buttons = 1 });
            yield return new WaitForSecondsRealtime(0.06f);

            bool attackSeen = false;
            for (int i = 0; i < 12; i++)
            {
                if (animator.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
                    attackSeen = true;
                yield return null;
            }

            Bullet[] bullets = FindObjectsByType<Bullet>(FindObjectsInactive.Exclude);
            Check(bullets.Length > 0, "Shooting spawns a bullet");
            Check(attackSeen, "Attack trigger plays the Attack (placeholder) state");

            if (bullets.Length > 0)
            {
                var bulletBody = bullets[0].GetComponent<Rigidbody2D>();
                Check(bulletBody != null && bulletBody.linearVelocity.x > 1f,
                    $"Bullet travels toward the aim direction (vx {(bulletBody != null ? bulletBody.linearVelocity.x : 0f):F2})");
            }

            ReleaseAll();
            yield return new WaitForSecondsRealtime(0.1f);
            Check(player != null, "Player survives its own shot");
        }

        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsInactive.Exclude);
        Check(enemies.Length >= 2, $"At least 2 enemies exist (found {enemies.Length})");
        Check(enemies.Length > 0 && enemies.All(e => e.maxHealth == 10),
            "All enemies have max health 10");
        Check(enemies.Length > 0 && enemies.All(e => e.CurrentHealth == 10),
            "All enemies start with 10 health");

        var playerHealth = player.GetComponent<PlayerHealth>();
        Check(playerHealth != null, "PlayerHealth component present");
        Check(playerHealth != null && playerHealth.maxHealth == 1, "Player max health is 1");
        Check(playerHealth != null && playerHealth.CurrentHealth == 1, "Player starts with 1 health");

        if (enemies.Length > 0 && playerHealth != null)
        {
            Enemy enemy = enemies[0];
            int startHealth = enemy.CurrentHealth;

            enemy.TakeDamage(1);
            Check(enemy.CurrentHealth == startHealth - 1,
                $"Enemy loses 1 health per hit ({enemy.CurrentHealth}/{enemy.maxHealth})");
            Check(!enemy.IsDead, "Enemy survives while it still has health");

            if (movement != null && movement.bulletPrefab != null)
            {
                Vector3 bulletSpawn = enemy.transform.position + new Vector3(-0.5f, 0f, 0f);
                GameObject testBullet = Instantiate(movement.bulletPrefab, bulletSpawn, Quaternion.identity);
                var testBulletBody = testBullet.GetComponent<Rigidbody2D>();
                if (testBulletBody != null)
                    testBulletBody.linearVelocity = Vector2.right * 8f;

                yield return new WaitForSecondsRealtime(0.3f);

                Check(enemy.CurrentHealth == startHealth - 2,
                    $"Bullet damages the enemy ({enemy.CurrentHealth}/{enemy.maxHealth})");
            }

            enemy.TakeDamage(enemy.CurrentHealth);
            Check(enemy.IsDead, "Enemy dies when its health reaches 0");
            Check(enemy.CurrentHealth == 0, "Enemy health is 0 after death");

            yield return new WaitForSecondsRealtime(0.1f);

            var enemyAnimator = enemy.GetComponent<Animator>();
            Check(enemyAnimator != null && enemyAnimator.GetCurrentAnimatorStateInfo(0).IsName("Death"),
                "Enemy plays its Death animation");
        }

        if (enemies.Length > 1 && playerHealth != null)
        {
            Enemy killer = enemies[1];

            player.transform.position = killer.transform.position + new Vector3(1.1f, 0f, 0f);
            body.linearVelocity = Vector2.zero;
            body.simulated = true;

            float deathDeadline = Time.realtimeSinceStartup + 2.5f;
            while (!playerHealth.IsDead && Time.realtimeSinceStartup < deathDeadline)
                yield return null;

            Check(playerHealth.IsDead, "Enemy contact kills the 1-health player");
            Check(playerHealth.CurrentHealth == 0, "Player health reaches 0");

            yield return new WaitForSecondsRealtime(0.1f);

            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Death"),
                "Player plays the Death (4th) animation");

            float exitDeadline = Time.realtimeSinceStartup + 2f;
            while (!PlayerHealth.AutoExitRequested && Time.realtimeSinceStartup < exitDeadline)
                yield return null;

            Check(playerHealth.DeathAnimationFinished, "Death animation finished");
            Check(PlayerHealth.AutoExitRequested, "Game exit requested after the death animation");
        }

        ReleaseAll();
        Finish();
    }

    void Finish()
    {
        report.AppendLine($"Unity errors during test: {errorCount}; warnings: {warningCount}");
        report.AppendLine($"=== RESULT: {(failures == 0 ? "ALL RUNTIME CHECKS PASSED" : failures + " FAILURE(S)")} ===");

        string text = report.ToString();
        Debug.Log(text);

        try
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "T2PlayTestResult.txt"));
            File.WriteAllText(path, text);
        }
        catch (Exception exception)
        {
            Debug.LogError("Could not write play test result: " + exception.Message);
        }

#if UNITY_EDITOR
        EditorApplication.Exit(failures == 0 ? 0 : 1);
#else
        Application.Quit(failures == 0 ? 0 : 1);
#endif
    }
}

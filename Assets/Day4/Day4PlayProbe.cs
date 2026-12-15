using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

public static class Day4PlayProbe
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Environment.GetEnvironmentVariable("DAY4PLAY") != "1" && !Environment.GetCommandLineArgs().Contains("-day4play"))
            return;

        GameObject host = new GameObject("Day4PlayProbe");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<Day4PlayProbeRunner>();
    }
}

public class Day4PlayProbeRunner : MonoBehaviour
{
    readonly StringBuilder report = new StringBuilder();
    readonly List<string> logs = new List<string>();
    readonly HashSet<Key> held = new HashSet<Key>();
    int failures;
    int errorCount;
    int warningCount;

    GameObject player;
    Rigidbody2D rb;
    PlayerMovement movement;
    PlayerHealth health;
    Animator animator;
    Camera cam;
    ScoreManager scoreManager;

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
        }
        else
        {
            logs.Add(condition);
        }
    }

    void Check(bool condition, string message)
    {
        report.AppendLine((condition ? "PASS" : "FAIL") + " - " + message);
        if (!condition)
            failures++;
    }

    void Note(string message)
    {
        report.AppendLine("NOTE - " + message);
    }

    void SetupInput()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        if (Keyboard.current == null)
            InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(Keyboard.current);
        if (Mouse.current == null)
            InputSystem.AddDevice<Mouse>();
        InputSystem.EnableDevice(Mouse.current);
    }

    void QueueKeys()
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(new List<Key>(held).ToArray()));
    }

    IEnumerator Hold(params Key[] keys)
    {
        foreach (Key key in keys)
            held.Add(key);
        QueueKeys();
        yield return null;
        yield return null;
    }

    IEnumerator Release(params Key[] keys)
    {
        foreach (Key key in keys)
            held.Remove(key);
        QueueKeys();
        yield return null;
        yield return null;
    }

    void ReleaseAll()
    {
        held.Clear();
        if (Keyboard.current != null)
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        if (Mouse.current != null)
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) });
    }

    IEnumerator Teleport(Vector2 position)
    {
        ReleaseAll();
        rb.linearVelocity = Vector2.zero;
        rb.position = position;
        transform.SetPositionAndRotation(player.transform.position, player.transform.rotation);
        rb.position = position;
        Physics2D.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
    }

    IEnumerator Start()
    {
        SetupInput();
        yield return new WaitForSecondsRealtime(0.4f);

        player = GameObject.FindGameObjectWithTag("Player");
        rb = player.GetComponent<Rigidbody2D>();
        movement = player.GetComponent<PlayerMovement>();
        health = player.GetComponent<PlayerHealth>();
        animator = player.GetComponent<Animator>();
        cam = Camera.main;
        scoreManager = FindFirstObjectByType<ScoreManager>();

        RunSceneChecks();
        yield return MovementTests();
        yield return DashTest();
        yield return AimAtMouseTest();
        yield return ShootingTests();
        yield return PickupAndDamageTests();
        yield return EnvironmentTests();
        yield return GameOverTest();

        Finish();
    }

    void RunSceneChecks()
    {
        Check(health != null && health.maxHealth == 5 && health.CurrentHealth == 5, "Player starts with 5/5 health");
        Check(scoreManager != null, "ScoreManager exists");
        Check(cam != null && cam.orthographic && Mathf.Abs(cam.orthographicSize - 6.3f) < 0.01f, "Camera is orthographic top-down (size 6.3)");

        UnityEngine.Tilemaps.Tilemap floor = GameObject.Find("Tilemap_Floor")?.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        UnityEngine.Tilemaps.Tilemap walls = GameObject.Find("Tilemap_Walls")?.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        Check(floor != null && floor.GetTile(new Vector3Int(41, 17, 0)) != null && floor.GetTile(new Vector3Int(30, 8, 0)) == null,
            "Floor expanded to new right/top areas with a water channel cut out");
        Check(walls != null && walls.GetTile(new Vector3Int(42, 17, 0)) != null && walls.GetTile(new Vector3Int(19, 4, 0)) == null && walls.GetTile(new Vector3Int(7, 10, 0)) == null,
            "Walls expanded around arena with doorways into the new areas");

        int areas = FindObjectsByType<AreaEffector2D>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        PointEffector2D[] points = FindObjectsByType<PointEffector2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        HingeJoint2D[] hinges = FindObjectsByType<HingeJoint2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(areas >= 1, "Area Effector 2D fan present (" + areas + ")");
        Check(points.Length >= 2, "Point Effector 2D magnets present (" + points.Length + ")");
        Check(hinges.Length >= 1, "Hinge Joint 2D bridge present (" + hinges.Length + ")");

        SpriteMask[] masks = FindObjectsByType<SpriteMask>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.enabled && m.gameObject.activeInHierarchy).ToArray();
        SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool inside = renderers.Any(r => r.maskInteraction == SpriteMaskInteraction.VisibleInsideMask);
        bool outside = renderers.Any(r => r.maskInteraction == SpriteMaskInteraction.VisibleOutsideMask);
        Check(masks.Length >= 1 && inside && outside, "Sprite Mask is active with masked renderers (" + masks.Length + ")");

        Collider2D[] colliders = FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool bouncyBumper = colliders.Any(c => c.name.StartsWith("Bumper_") && c.sharedMaterial != null && c.sharedMaterial.bounciness > 0.9f);
        bool bouncyWall = colliders.Any(c => c.name == "BouncyWall_Top" && c.sharedMaterial != null && c.sharedMaterial.bounciness > 0.9f);
        Check(bouncyBumper && bouncyWall, "Bumpers and bouncy wall use bouncy Physics Material 2D");

        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(enemies.Length >= 4 && enemies.All(e => e.maxHealth == 3), "Four enemies with 3 health present (" + enemies.Length + ")");
        WaterZone[] waters = FindObjectsByType<WaterZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(waters.Length >= 2, "Water zones present (" + waters.Length + ")");
        Collectible[] pickups = FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(pickups.Length >= 8 && pickups.Any(c => c.healAmount > 0) && pickups.Any(c => c.points > 0),
            "Collectibles + health pickups present (" + pickups.Length + ")");
        Hazard[] hazards = FindObjectsByType<Hazard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(hazards.Length >= 2, "Spike hazards present (" + hazards.Length + ")");

        AnimatorControllerParameter[] parameters = animator.parameters;
        Check(parameters.Any(p => p.name == "Dash") && parameters.Any(p => p.name == "Hurt"), "Animator has Dash and Hurt triggers");
        Check(rb.gravityScale == 0f, "Top-down player has no gravity");
    }

    IEnumerator MovementTests()
    {
        yield return Teleport(new Vector2(5f, 4f));
        yield return new WaitForSecondsRealtime(0.15f);

        Vector3 start = player.transform.position;
        yield return Hold(Key.D);
        yield return new WaitForSecondsRealtime(0.45f);
        Vector3 movedRight = player.transform.position;
        Check(movedRight.x - start.x > 1.0f, "D moves the player right (dx=" + (movedRight.x - start.x).ToString("F2") + ")");
        Check(movement.FacingDirection.x > 0.5f, "Player faces right while moving right");
        Check(rb.linearVelocity.magnitude <= movement.maxSpeed + 0.3f, "Movement speed is clamped to maxSpeed");
        yield return Release(Key.D);

        yield return new WaitForSecondsRealtime(0.15f);
        Vector3 diagStart = player.transform.position;
        yield return Hold(Key.W, Key.D);
        yield return new WaitForSecondsRealtime(0.45f);
        Vector3 diagMoved = player.transform.position - diagStart;
        float diagSpeed = rb.linearVelocity.magnitude;
        Check(diagMoved.x > 0.3f && diagMoved.y > 0.3f, "Diagonal W+D moves on both axes");
        Check(diagSpeed <= movement.maxSpeed + 0.3f, "Diagonal speed is normalized (magnitude " + diagSpeed.ToString("F2") + " <= " + movement.maxSpeed + ")");
        yield return Release(Key.W, Key.D);
        yield return new WaitForSecondsRealtime(0.25f);
    }

    IEnumerator DashTest()
    {
        yield return Teleport(new Vector2(5f, 4f));
        yield return new WaitForSecondsRealtime(0.15f);
        yield return Hold(Key.D);
        yield return new WaitForSecondsRealtime(0.2f);

        int dashBefore = movement.DashCount;
        float px = player.transform.position.x;
        held.Add(Key.LeftShift);
        QueueKeys();
        yield return null;
        bool dashTriggered = movement.DashCount == dashBefore + 1 && movement.IsDashing;
        float dashVelocity = rb.linearVelocity.magnitude;
        held.Remove(Key.LeftShift);
        QueueKeys();
        bool dashStateSeen = false;
        float stateTimer = 0f;
        while (stateTimer < 0.35f)
        {
            stateTimer += Time.unscaledDeltaTime;
            if (animator.GetCurrentAnimatorStateInfo(0).IsName("Dash"))
            {
                dashStateSeen = true;
                break;
            }
            yield return null;
        }
        Check(dashTriggered, "Shift triggers a dash (DashCount " + movement.DashCount + ")");
        Check(dashVelocity > movement.maxSpeed * 1.5f, "Dash speed is much faster than walking (" + dashVelocity.ToString("F2") + ")");
        yield return new WaitForSecondsRealtime(0.25f);
        Check(player.transform.position.x - px > 1.2f, "Dash produces fast displacement (dx=" + (player.transform.position.x - px).ToString("F2") + ")");
        Check(dashStateSeen, "Dash animation state plays during dash");
        yield return Release(Key.D);
        yield return new WaitForSecondsRealtime(0.2f);
        Check(rb.linearVelocity.magnitude <= movement.maxSpeed + 0.3f, "Speed returns to normal after dash");
    }

    IEnumerator AimAtMouseTest()
    {
        yield return Teleport(new Vector2(10f, 5f));
        yield return new WaitForSecondsRealtime(0.5f);

        Vector3 rightPoint = cam.WorldToScreenPoint(player.transform.position + Vector3.right * 3f);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(rightPoint.x, rightPoint.y) });
        yield return null;
        yield return null;
        float playerRight = Mathf.DeltaAngle(0f, player.transform.eulerAngles.z);
        float weaponRight = movement.weaponPivot != null ? Mathf.DeltaAngle(0f, movement.weaponPivot.eulerAngles.z) : 999f;
        Check(Mathf.Abs(playerRight) < 8f, "Player image rotates toward the mouse on the right (angle " + playerRight.ToString("F1") + ")");
        Check(Mathf.Abs(weaponRight) < 8f, "Weapon rotates together with the player image (angle " + weaponRight.ToString("F1") + ")");

        Vector3 leftPoint = cam.WorldToScreenPoint(player.transform.position + Vector3.left * 3f);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(leftPoint.x, leftPoint.y) });
        yield return null;
        yield return null;
        float playerLeft = Mathf.Abs(Mathf.DeltaAngle(0f, player.transform.eulerAngles.z));
        float weaponLeft = movement.weaponPivot != null ? Mathf.Abs(Mathf.DeltaAngle(0f, movement.weaponPivot.eulerAngles.z)) : 0f;
        Check(Mathf.Abs(playerLeft - 180f) < 8f, "Player image rotates toward the mouse on the left (angle " + playerLeft.ToString("F1") + ")");
        Check(Mathf.Abs(weaponLeft - 180f) < 8f, "Weapon follows the player image on the left (angle " + weaponLeft.ToString("F1") + ")");

        Vector3 upPoint = cam.WorldToScreenPoint(player.transform.position + Vector3.up * 3f);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(upPoint.x, upPoint.y) });
        yield return null;
        yield return null;
        float playerUp = Mathf.DeltaAngle(0f, player.transform.eulerAngles.z);
        Check(Mathf.Abs(playerUp - 90f) < 8f, "Player image rotates toward the mouse above (angle " + playerUp.ToString("F1") + ")");
    }

    IEnumerator ShootingTests()
    {
        yield return Teleport(new Vector2(26f, 3.5f));
        yield return new WaitForSecondsRealtime(0.15f);

        Enemy enemy = GameObject.Find("Enemy_1").GetComponent<Enemy>();
        Vector2 enemyPos = new Vector2(32f, 3.5f);
        enemy.body.position = enemyPos;
        enemy.transform.position = enemyPos;
        enemy.body.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        int healthBefore = enemy.CurrentHealth;
        int knockBefore = enemy.KnockbackCount;
        int playerDamageBefore = health.DamageTakenCount;
        int shootBefore = movement.ShootCount;
        bool sawAttackState = false;
        bool sawFlash = false;
        bool sawKnockback = false;
        float t0 = Time.time;

        while (Time.time - t0 < 1.4f && enemy != null && !enemy.IsDead)
        {
            Vector3 screen = cam.WorldToScreenPoint(enemy.transform.position);
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(screen.x, screen.y), buttons = 1 });
            yield return null;
            if (animator.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
                sawAttackState = true;
            if (enemy != null && enemy.KnockbackCount > knockBefore)
            {
                if (enemy.IsKnockedBack && enemy.body.linearVelocity.x > 0.5f)
                    sawKnockback = true;
                if (enemy.spriteRenderer.color.g < 0.8f)
                    sawFlash = true;
            }
        }

        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) });
        bool dead = enemy == null || enemy.IsDead;
        Check(movement.ShootCount > shootBefore, "Mouse click shoots bullets (" + (movement.ShootCount - shootBefore) + ")");
        Check(sawAttackState, "Shoot animation state plays when firing");
        Check(enemy != null && enemy.CurrentHealth < healthBefore, "Bullets damage the enemy (health " + healthBefore + " -> " + (enemy != null ? enemy.CurrentHealth : 0) + ")");
        Check(sawKnockback, "Enemy is knocked back away from the bullet (pushed right)");
        Check(sawFlash, "Enemy shows a visible hit flash");
        Check(dead, "Enemy is destroyed at 0 health");
        Check(health.DamageTakenCount == playerDamageBefore, "Player bullets never hurt the player");

        yield return Teleport(new Vector2(5f, 5f));
        yield return new WaitForSecondsRealtime(1.6f);
        Check(GameObject.Find("Enemy_1") == null, "Defeated enemy object is destroyed after delay");
        Check(logs.Any(l => l.StartsWith("Enemy health:")), "Enemy health is logged to console");

        Enemy patroller = GameObject.Find("Enemy_3").GetComponent<Enemy>();
        Vector2 patrolStart = patroller.transform.position;
        yield return new WaitForSecondsRealtime(0.9f);
        float patrolMoved = Vector2.Distance(patrolStart, patroller.transform.position);
        Check(patrolMoved > 0.2f, "Enemy patrols while player is out of chase range (moved " + patrolMoved.ToString("F2") + ")");

        yield return new WaitForSecondsRealtime(2.6f);
        int bulletsLeft = FindObjectsByType<Bullet>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        Check(bulletsLeft == 0, "Bullets despawn after lifetime/collision (left " + bulletsLeft + ")");
    }

    IEnumerator PickupAndDamageTests()
    {
        yield return new WaitForSecondsRealtime(0.2f);
        int scoreBefore = scoreManager.score;
        GameObject crystal = GameObject.Find("Crystal_3");
        yield return Teleport(new Vector2(26.5f, 16.2f));
        yield return new WaitForSecondsRealtime(0.25f);
        Check(scoreManager.score == scoreBefore + 10, "Collecting a crystal adds score and logs it (" + scoreBefore + " -> " + scoreManager.score + ")");
        Check(crystal == null, "Collected crystal disappears");
        Check(logs.Any(l => l.Contains("Score:")), "Score is logged to console");

        int dmgBefore = health.DamageTakenCount;
        yield return Teleport(new Vector2(22.5f, 16.75f));
        float tWait = 0f;
        while (health.DamageTakenCount == dmgBefore && tWait < 0.6f)
        {
            tWait += Time.unscaledDeltaTime;
            yield return null;
        }
        Check(health.DamageTakenCount == dmgBefore + 1 && health.CurrentHealth == 4, "Spikes damage the player and log health (health " + health.CurrentHealth + "/5)");
        Check(health.IsInvincible, "Player gets temporary invincibility after damage");
        Check(health.LastDamageSource.x > 21.9f, "Damage source is recorded at the hazard position");
        bool knockbackActive = health.LastDamageTime > 0f && (rb.linearVelocity.x > 1f || movement.IsKnockedBack);
        Check(knockbackActive, "Player is knocked away from the spike source (vx=" + rb.linearVelocity.x.ToString("F2") + ")");

        yield return Hold(Key.A);
        yield return new WaitForSecondsRealtime(0.08f);
        bool inputSuppressed = rb.linearVelocity.x > 0.5f;
        yield return Release(Key.A);
        Check(inputSuppressed, "Player movement input is suppressed during knockback");

        yield return Teleport(new Vector2(10f, 5f));
        int dmgNow = health.DamageTakenCount;
        health.TakeDamage(1, (Vector2)player.transform.position + Vector2.right);
        Check(health.DamageTakenCount == dmgNow && health.CurrentHealth == 4, "Invincibility blocks further damage");
        Check(logs.Any(l => l.StartsWith("Player health:")), "Player health is logged to console");

        yield return new WaitForSecondsRealtime(1.15f);
        Check(!health.IsInvincible, "Invincibility expires after the temporary window");

        GameObject healthPickup = GameObject.Find("HealthPickup_1");
        yield return Teleport(new Vector2(25.5f, 6.4f));
        yield return new WaitForSecondsRealtime(0.25f);
        Check(health.CurrentHealth == 5 && healthPickup == null, "Health pickup restores health and disappears (" + health.CurrentHealth + "/5)");

        yield return Teleport(new Vector2(10f, 5f));
        yield return new WaitForSecondsRealtime(1.15f);
        GameObject enemyGo = GameObject.Find("Enemy_4");
        Enemy enemy = enemyGo.GetComponent<Enemy>();
        int dmgBeforeContact = health.DamageTakenCount;
        Vector3 enemyPos = enemy.transform.position;
        yield return Teleport((Vector2)enemyPos + new Vector2(-0.35f, 0f));
        float wait = 0f;
        while (health.DamageTakenCount == dmgBeforeContact && wait < 0.8f)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        Check(health.DamageTakenCount == dmgBeforeContact + 1, "Moving enemy contact damages the player");
        Check(rb.linearVelocity.x < -0.5f, "Player is knocked left, away from the enemy on the right (vx=" + rb.linearVelocity.x.ToString("F2") + ")");
        yield return Teleport(new Vector2(10f, 5f));
        yield return new WaitForSecondsRealtime(1.15f);
    }

    IEnumerator EnvironmentTests()
    {
        yield return Teleport(new Vector2(32.5f, 7.3f));
        float yStart = player.transform.position.y;
        yield return new WaitForSecondsRealtime(0.35f);
        Check(movement.InWater, "Water zone detects the player");
        Check(movement.CurrentMaxSpeed < movement.maxSpeed * 0.7f, "Water slows the player (max speed " + movement.CurrentMaxSpeed.ToString("F2") + ")");
        Check(rb.linearVelocity.y < -0.1f || player.transform.position.y < yStart - 0.1f, "Water carries the player downstream");
        Check(health.CurrentHealth == 3, "Water hazard damages the player (health " + health.CurrentHealth + "/5)");

        yield return Teleport(new Vector2(26.5f, 5f));
        yield return new WaitForSecondsRealtime(0.25f);
        Check(!movement.InWater, "Leaving water clears the slow/carry state");

        yield return Teleport(new Vector2(23.5f, 11.5f));
        yield return new WaitForSecondsRealtime(0.25f);
        Check(rb.linearVelocity.y > 1f, "Fan (Area Effector 2D) pushes the player upward (vy=" + rb.linearVelocity.y.ToString("F2") + ")");
        Check(rb.linearVelocity.y > 1f && rb.gravityScale == 0f, "Fan push is real physics on the Rigidbody2D");

        yield return Teleport(new Vector2(23.5f, 11.5f));
        GameObject testBullet = Instantiate(movement.bulletPrefab, new Vector3(23.5f, 11.5f, 0f), Quaternion.identity);
        Rigidbody2D testBulletRb = testBullet.GetComponent<Rigidbody2D>();
        testBulletRb.gravityScale = 0f;
        testBulletRb.linearVelocity = Vector2.zero;
        yield return new WaitForSecondsRealtime(0.25f);
        Check(testBulletRb != null && testBulletRb.linearVelocity.y > 0.5f, "Fan also pushes bullets");
        if (testBullet != null)
            Destroy(testBullet);

        yield return Teleport(new Vector2(39.6f, 9.9f));
        yield return new WaitForSecondsRealtime(0.3f);
        Check(rb.linearVelocity.y > 0.3f || player.transform.position.y > 10.0f, "Pull magnet (Point Effector 2D) pulls the player toward it");

        yield return Teleport(new Vector2(23.5f, 4.1f));
        yield return new WaitForSecondsRealtime(0.3f);
        Check(rb.linearVelocity.y > 0.3f || player.transform.position.y > 4.15f, "Push magnet (Point Effector 2D) pushes the player away");

        yield return Teleport(new Vector2(39.9f, 17.2f));
        rb.linearVelocity = new Vector2(7f, 0f);
        float bounceTime = 0f;
        bool bounced = false;
        while (bounceTime < 0.5f)
        {
            bounceTime += Time.deltaTime;
            yield return null;
            if (rb.linearVelocity.x < -0.5f)
            {
                bounced = true;
                break;
            }
        }
        Check(bounced, "Bouncy bumper reflects the player using the bouncy Physics Material 2D (vx=" + rb.linearVelocity.x.ToString("F2") + ")");

        GameObject bridge = GameObject.Find("HingeBridge_Plank");
        Rigidbody2D bridgeBody = bridge.GetComponent<Rigidbody2D>();
        HingeJoint2D hinge = bridge.GetComponent<HingeJoint2D>();
        float angleBefore = bridge.transform.eulerAngles.z;
        Vector2 anchorBefore = bridge.transform.TransformPoint(hinge.anchor);
        bridgeBody.angularVelocity = 30f;
        yield return new WaitForSecondsRealtime(0.35f);
        float angleDelta = Mathf.Abs(Mathf.DeltaAngle(angleBefore, bridge.transform.eulerAngles.z));
        Vector2 anchorAfter = bridge.transform.TransformPoint(hinge.anchor);
        Check(angleDelta > 0.3f, "Hinge bridge plank swings around its hinge (rotated " + angleDelta.ToString("F2") + " deg)");
        Check(Vector2.Distance(anchorBefore, anchorAfter) < 0.05f && Vector2.Distance(anchorAfter, new Vector2(27.5f, 8.5f)) < 0.1f,
            "Hinge bridge stays anchored at the shore pivot point");

        yield return new WaitForSecondsRealtime(0.2f);
    }

    IEnumerator GameOverTest()
    {
        yield return Teleport(new Vector2(10f, 8f));
        int dmgBefore = health.DamageTakenCount;
        health.TakeDamage(100, (Vector2)player.transform.position + Vector2.right);
        Check(health.CurrentHealth == 0 && health.IsDead, "Health reaches 0 and the player dies");
        Check(!movement.enabled, "Movement is disabled on death");
        Check(movement.weaponPivot == null || !movement.weaponPivot.gameObject.activeInHierarchy, "Weapon is hidden on death");
        Check(logs.Any(l => l.Contains("Game Over")), "Game Over is logged to console");
        Check(health.IsDead && health.CurrentHealth == 0, "Death state stays active before the Game Over scene");

        float sceneWait = 0f;
        while (SceneManager.GetActiveScene().name != "GameOver" && sceneWait < 5f)
        {
            sceneWait += Time.unscaledDeltaTime;
            yield return null;
        }

        Check(SceneManager.GetActiveScene().name == "GameOver", "Game Over scene loads after the player dies");
        GameOverScreen screen = FindFirstObjectByType<GameOverScreen>();
        Check(screen != null, "Game Over scene contains the restart screen");

        yield return new WaitForSecondsRealtime(0.3f);
        yield return Hold(Key.R);
        yield return Release(Key.R);

        float restartWait = 0f;
        while (SceneManager.GetActiveScene().name == "GameOver" && restartWait < 5f)
        {
            restartWait += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.5f);
        Check(SceneManager.GetActiveScene().name == "SampleScene", "R on the Game Over scene restarts the gameplay scene");
        Check(GameObject.FindGameObjectWithTag("Player") != null, "Player is back after restart");
        Check(!Application.isPlaying == false, "Play mode still active for probe cleanup");
    }

    void Finish()
    {
        ReleaseAll();
        report.AppendLine("Unity errors during test: " + errorCount + "; warnings: " + warningCount);
        report.AppendLine("=== RESULT: " + (failures == 0 ? "ALL RUNTIME CHECKS PASSED" : failures + " FAILURE(S)") + " ===");
        string text = report.ToString();
        Debug.Log(text);
        try
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Day4PlayTestResult.txt"));
            File.WriteAllText(path, text);
        }
        catch (Exception exception)
        {
            Debug.LogError("Could not write Day4 play test result: " + exception.Message);
        }
#if UNITY_EDITOR
        EditorApplication.Exit(failures == 0 ? 0 : 1);
#else
        Application.Quit(failures == 0 ? 0 : 1);
#endif
    }
}

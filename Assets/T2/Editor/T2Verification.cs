using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class T2Verification
{
    static StringBuilder report;
    static int failures;

    [MenuItem("Tools/T2/Verify Top-Down")]
    public static void VerifyTopDown()
    {
        report = new StringBuilder();
        failures = 0;

        report.AppendLine("=== T2 TOP-DOWN VERIFICATION ===");

        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

        GameObject player = GameObject.Find("Player");
        Check(player != null, "Player GameObject exists");

        if (player == null)
        {
            Finish();
            return;
        }

        Check(player.tag == "Player", "Player tag is 'Player' (bullet self-hit guard)");
        Check(TagExists("Player"), "Player tag is defined in TagManager (CompareTag safe)");

        var body = player.GetComponent<Rigidbody2D>();
        Check(body != null, "Player has Rigidbody2D");
        Check(body != null && Mathf.Approximately(body.gravityScale, 0f), "Rigidbody2D gravityScale is 0");
        Check(body != null && body.constraints.HasFlag(RigidbodyConstraints2D.FreezeRotation), "Rigidbody2D rotation is frozen");

        var renderer = player.GetComponent<SpriteRenderer>();
        Check(renderer != null && renderer.sprite != null, "Player SpriteRenderer has a sprite");

        var animator = player.GetComponent<Animator>();
        Check(animator != null, "Player has Animator");
        Check(animator != null && animator.runtimeAnimatorController != null, "Animator has a controller");

        var controller = animator != null
            ? animator.runtimeAnimatorController as AnimatorController
            : null;

        Check(controller != null, "Controller is a readable AnimatorController");

        if (controller != null)
        {
            AnimatorControllerParameter[] parameters = controller.parameters;

            Check(parameters.Any(p => p.name == "Speed" && p.type == AnimatorControllerParameterType.Float),
                "Parameter Speed (Float) exists");

            Check(parameters.Any(p => p.name == "Attack" && p.type == AnimatorControllerParameterType.Trigger),
                "Parameter Attack (Trigger) exists");

            Check(parameters.Any(p => p.name == "Death" && p.type == AnimatorControllerParameterType.Trigger),
                "Parameter Death (Trigger) exists");

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            List<AnimatorState> states = machine.states.Select(s => s.state).ToList();

            AnimatorState idle = states.FirstOrDefault(s => s.name == "Idle");
            AnimatorState walk = states.FirstOrDefault(s => s.name == "Walk");
            AnimatorState attack = states.FirstOrDefault(s => s.name == "Attack");
            AnimatorState death = states.FirstOrDefault(s => s.name == "Death");

            Check(idle != null && idle.motion != null, "State 'Idle' exists and has a motion");
            Check(walk != null && walk.motion != null, "State 'Walk' exists and has a motion");
            Check(attack != null && attack.motion != null, "State 'Attack' exists and has a motion");
            Check(death != null && death.motion != null, "State 'Death' exists and has a motion");
            Check(states.Count == 4, $"Player controller has 4 states (found {states.Count})");
            Check(states.Count >= 4 && states[3].name == "Death",
                "Death is the 4th player animation state");
            Check(machine.defaultState == idle, "Default state is Idle");

            if (idle != null && walk != null)
            {
                Check(HasTransition(idle, walk, "Speed", AnimatorConditionMode.Greater),
                    "Idle -> Walk uses Speed > 0.1");

                Check(HasTransition(walk, idle, "Speed", AnimatorConditionMode.Less),
                    "Walk -> Idle uses Speed < 0.1");
            }

            if (attack != null)
            {
                Check(machine.anyStateTransitions.Any(t =>
                        t.destinationState == attack &&
                        t.conditions.Any(c => c.parameter == "Attack")),
                    "AnyState -> Attack uses the Attack trigger");

                Check(attack.transitions.Any(t => t.destinationState == idle),
                    "Attack returns to Idle");
            }

            CheckClip(idle != null ? idle.motion as AnimationClip : null, 6, "Idle clip sprite frames");
            CheckClip(walk != null ? walk.motion as AnimationClip : null, 8, "Walk clip sprite frames");
            CheckClip(attack != null ? attack.motion as AnimationClip : null, 3, "Attack placeholder clip sprite frames");
            CheckClip(death != null ? death.motion as AnimationClip : null, 10, "Death clip sprite frames");

            if (death != null)
            {
                Check(machine.anyStateTransitions.Any(t =>
                        t.destinationState == death &&
                        t.conditions.Any(c => c.parameter == "Death")),
                    "AnyState -> Death uses the Death trigger");

                Check(death.transitions.Length == 0, "Death state has no outgoing transitions (animation plays once)");

                AnimationClip deathClip = death.motion as AnimationClip;
                Check(deathClip != null && !IsLooping(deathClip), "Death clip does not loop");
            }
        }

        Transform pivot = player.transform.Find("WeaponPivot");
        Check(pivot != null, "WeaponPivot child exists");
        Check(pivot != null && pivot.Find("ShootPoint") != null, "ShootPoint child exists");
        Check(pivot != null && pivot.GetComponent<SpriteRenderer>() != null &&
              pivot.GetComponent<SpriteRenderer>().sprite != null,
            "WeaponPivot has a weapon sprite");

        var movement = player.GetComponent<PlayerMovement>();
        Check(movement != null, "PlayerMovement component exists");

        if (movement != null)
        {
            var serialized = new SerializedObject(movement);
            Check(serialized.FindProperty("cam").objectReferenceValue != null, "Camera is assigned");
            Check(serialized.FindProperty("weaponPivot").objectReferenceValue != null, "weaponPivot is assigned");
            Check(serialized.FindProperty("shootPoint").objectReferenceValue != null, "shootPoint is assigned");
            Check(serialized.FindProperty("bulletPrefab").objectReferenceValue != null, "bulletPrefab is assigned");
            Check(serialized.FindProperty("animator").objectReferenceValue != null, "animator is assigned");
        }

        GameObject bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/T2/Bullet.prefab");
        Check(bulletPrefab != null, "Bullet prefab exists");
        Check(bulletPrefab != null && bulletPrefab.GetComponent<Bullet>() != null, "Bullet prefab has Bullet script");
        Check(bulletPrefab != null && bulletPrefab.GetComponent<Rigidbody2D>() != null, "Bullet prefab has Rigidbody2D");

        var bulletCollider = bulletPrefab != null ? bulletPrefab.GetComponent<CircleCollider2D>() : null;
        Check(bulletCollider != null && bulletCollider.isTrigger, "Bullet collider is a trigger");

        var bulletScript = bulletPrefab != null ? bulletPrefab.GetComponent<Bullet>() : null;
        Check(bulletScript != null && bulletScript.damage == 1, "Bullet damage is 1");

        var playerHealth = player.GetComponent<PlayerHealth>();
        Check(playerHealth != null, "PlayerHealth component exists");
        Check(playerHealth != null && playerHealth.maxHealth == 1, "Player max health is 1");

        if (playerHealth != null)
        {
            var serializedHealth = new SerializedObject(playerHealth);
            Check(serializedHealth.FindProperty("animator").objectReferenceValue != null, "PlayerHealth.animator is assigned");
            Check(serializedHealth.FindProperty("movement").objectReferenceValue != null, "PlayerHealth.movement is assigned");
            Check(serializedHealth.FindProperty("body").objectReferenceValue != null, "PlayerHealth.body is assigned");
        }

        GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/T2/Enemy.prefab");
        Check(enemyPrefab != null, "Enemy prefab exists");

        var enemy = enemyPrefab != null ? enemyPrefab.GetComponent<Enemy>() : null;
        Check(enemy != null, "Enemy prefab has Enemy script");
        Check(enemy != null && enemy.maxHealth == 10, "Enemy max health is 10");
        Check(enemyPrefab != null && enemyPrefab.GetComponent<Rigidbody2D>() != null, "Enemy prefab has Rigidbody2D");
        Check(enemyPrefab != null && enemyPrefab.GetComponent<CircleCollider2D>() != null, "Enemy prefab has CircleCollider2D");

        var enemyCollider = enemyPrefab != null ? enemyPrefab.GetComponent<CircleCollider2D>() : null;
        var playerCollider = player.GetComponent<Collider2D>();
        Check(enemyCollider != null && !enemyCollider.isTrigger, "Enemy collider is solid (not a trigger)");
        Check(enemyCollider != null && Mathf.Abs(enemyCollider.offset.y) <= 0.1f,
            $"Enemy collider sits on the body (offset y {(enemyCollider != null ? enemyCollider.offset.y : 0f):F2})");
        Check(enemyCollider != null && playerCollider != null &&
              Mathf.Abs(enemyCollider.offset.y - playerCollider.offset.y) <= 0.15f,
            "Enemy collider aligns with the player collider (contact possible)");
        Check(enemyPrefab != null && enemyPrefab.GetComponent<SpriteRenderer>() != null &&
              enemyPrefab.GetComponent<SpriteRenderer>().sprite != null, "Enemy prefab has a sprite");

        var enemyAnimator = enemyPrefab != null ? enemyPrefab.GetComponent<Animator>() : null;
        var enemyController = enemyAnimator != null
            ? enemyAnimator.runtimeAnimatorController as AnimatorController
            : null;
        Check(enemyController != null, "Enemy prefab has an AnimatorController");

        if (enemyController != null)
        {
            AnimatorControllerParameter[] enemyParameters = enemyController.parameters;
            Check(enemyParameters.Any(p => p.name == "Speed" && p.type == AnimatorControllerParameterType.Float),
                "Enemy parameter Speed (Float) exists");
            Check(enemyParameters.Any(p => p.name == "Dead" && p.type == AnimatorControllerParameterType.Trigger),
                "Enemy parameter Dead (Trigger) exists");

            AnimatorStateMachine enemyMachine = enemyController.layers[0].stateMachine;
            List<AnimatorState> enemyStates = enemyMachine.states.Select(s => s.state).ToList();

            AnimatorState enemyIdle = enemyStates.FirstOrDefault(s => s.name == "Idle");
            AnimatorState enemyWalk = enemyStates.FirstOrDefault(s => s.name == "Walk");
            AnimatorState enemyDeath = enemyStates.FirstOrDefault(s => s.name == "Death");

            Check(enemyIdle != null && enemyIdle.motion != null, "Enemy state 'Idle' exists and has a motion");
            Check(enemyWalk != null && enemyWalk.motion != null, "Enemy state 'Walk' exists and has a motion");
            Check(enemyDeath != null && enemyDeath.motion != null, "Enemy state 'Death' exists and has a motion");

            if (enemyIdle != null && enemyWalk != null)
            {
                Check(HasTransition(enemyIdle, enemyWalk, "Speed", AnimatorConditionMode.Greater),
                    "Enemy Idle -> Walk uses Speed > 0.1");
                Check(HasTransition(enemyWalk, enemyIdle, "Speed", AnimatorConditionMode.Less),
                    "Enemy Walk -> Idle uses Speed < 0.1");
            }

            if (enemyDeath != null)
            {
                Check(enemyMachine.anyStateTransitions.Any(t =>
                        t.destinationState == enemyDeath &&
                        t.conditions.Any(c => c.parameter == "Dead")),
                    "Enemy AnyState -> Death uses the Dead trigger");
            }

            CheckClip(enemyIdle != null ? enemyIdle.motion as AnimationClip : null, 6, "Enemy Idle clip sprite frames");
            CheckClip(enemyWalk != null ? enemyWalk.motion as AnimationClip : null, 8, "Enemy Walk clip sprite frames");
            CheckClip(enemyDeath != null ? enemyDeath.motion as AnimationClip : null, 10, "Enemy Death clip sprite frames");
        }

        Enemy[] sceneEnemies = Object.FindObjectsByType<Enemy>(FindObjectsInactive.Exclude);
        Check(sceneEnemies.Length >= 2, $"Scene has at least 2 enemies (found {sceneEnemies.Length})");
        Check(sceneEnemies.Length > 0 && sceneEnemies.All(e => e.maxHealth == 10),
            "All scene enemies have max health 10");

        Finish();
    }

    static bool TagExists(string tag)
    {
        UnityEngine.Object[] assets =
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");

        if (assets.Length == 0)
            return false;

        var tagManager = new SerializedObject(assets[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");

        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                return true;
        }

        return false;
    }

    static bool HasTransition(
        AnimatorState from,
        AnimatorState to,
        string parameter,
        AnimatorConditionMode mode)
    {
        return from.transitions.Any(t =>
            t.destinationState == to &&
            t.conditions.Any(c => c.parameter == parameter && c.mode == mode));
    }

    static bool IsLooping(AnimationClip clip)
    {
        return AnimationUtility.GetAnimationClipSettings(clip).loopTime;
    }

    static void CheckClip(AnimationClip clip, int expectedFrames, string label)
    {
        if (clip == null)
        {
            Check(false, label + " (clip missing)");
            return;
        }

        var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        if (bindings.Length == 0)
        {
            Check(false, label + " (no sprite curve)");
            return;
        }

        ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
        Check(keys.Length == expectedFrames, $"{label}: expected {expectedFrames}, found {keys.Length}");
    }

    static void Check(bool condition, string message)
    {
        report.AppendLine((condition ? "PASS" : "FAIL") + " - " + message);
        if (!condition)
            failures++;
    }

    static void Finish()
    {
        report.AppendLine($"=== RESULT: {(failures == 0 ? "ALL CHECKS PASSED" : failures + " FAILURE(S)")} ===");
        Debug.Log(report.ToString());

        if (Application.isBatchMode)
            EditorApplication.Exit(failures == 0 ? 0 : 1);
    }
}

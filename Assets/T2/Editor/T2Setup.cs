using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class T2Setup
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";

    const string VectorRoot =
        "Assets/assets/Free 2D Animated Vector Game Character Sprites/Free 2D Animated Vector Game Character Sprites";

    const string CharacterDir =
        VectorRoot + "/Full body animated characters/Char 1/with hands";

    const string EnemyDir =
        VectorRoot + "/Full body animated characters/Enemies/Enemy 1";

    const string AnimDir = "Assets/T2/Animations";
    const string ControllerDir = "Assets/T2/Animators";
    const string BulletPrefabPath = "Assets/T2/Bullet.prefab";
    const string EnemyPrefabPath = "Assets/T2/Enemy.prefab";

    [MenuItem("Tools/T2/Setup Top-Down")]
    public static void SetupTopDown()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsureFolder("Assets/T2");
        EnsureFolder(AnimDir);
        EnsureFolder(ControllerDir);

        Sprite[] idleFrames = ImportFrames(CharacterDir, "idle", 1024f, new Vector2(0.5f, 0.3f));
        Sprite[] walkFrames = ImportFrames(CharacterDir, "walk", 1024f, new Vector2(0.5f, 0.3f));
        Sprite[] hitFrames = ImportFrames(CharacterDir, "hit", 1024f, new Vector2(0.5f, 0.3f));
        Sprite[] deathFrames = ImportFrames(CharacterDir, "death", 1024f, new Vector2(0.5f, 0.3f));

        Sprite[] enemyIdleFrames = ImportFrames(EnemyDir, "idle", 1024f, new Vector2(0.5f, 0.3f));
        Sprite[] enemyWalkFrames = ImportFrames(EnemyDir, "walk", 1024f, new Vector2(0.5f, 0.3f));
        Sprite[] enemyDeathFrames = ImportFrames(EnemyDir, "death", 1024f, new Vector2(0.5f, 0.3f));

        Sprite weaponSprite = ImportSprite(
            VectorRoot + "/Weapons/weaponR1.png",
            1024f,
            new Vector2(0.27f, 0.27f)
        );

        Sprite bulletSprite = ImportSprite(
            VectorRoot + "/Extras/bullet.png",
            1024f,
            new Vector2(0.5f, 0.5f)
        );

        if (idleFrames.Length == 0 || walkFrames.Length == 0 ||
            deathFrames.Length == 0 || enemyIdleFrames.Length == 0 ||
            enemyWalkFrames.Length == 0 || enemyDeathFrames.Length == 0)
        {
            Debug.LogError("[T2Setup] Vector character frames were not found.");
            return;
        }

        AnimationClip idleClip = CreateSpriteClip("PlayerIdle", idleFrames, 12f, true);
        AnimationClip walkClip = CreateSpriteClip("PlayerWalk", walkFrames, 12f, true);

        AnimationClip attackClip = CreateSpriteClip("PlayerAttack_Placeholder", hitFrames, 12f, false);

        AnimationClip deathClip = CreateSpriteClip("PlayerDeath", deathFrames, 12f, false);

        AnimationClip enemyIdleClip = CreateSpriteClip("EnemyIdle", enemyIdleFrames, 12f, true);
        AnimationClip enemyWalkClip = CreateSpriteClip("EnemyWalk", enemyWalkFrames, 12f, true);
        AnimationClip enemyDeathClip = CreateSpriteClip("EnemyDeath", enemyDeathFrames, 12f, false);

        AnimatorController controller = CreateController(
            ControllerDir + "/PlayerAnimator.controller",
            idleClip,
            walkClip,
            attackClip,
            deathClip
        );

        AnimatorController enemyController = CreateEnemyController(
            ControllerDir + "/EnemyAnimator.controller",
            enemyIdleClip,
            enemyWalkClip,
            enemyDeathClip
        );

        GameObject bulletPrefab = CreateBulletPrefab(bulletSprite);
        GameObject enemyPrefab = CreateEnemyPrefab(enemyIdleFrames[0], enemyController);

        ConfigureScene(controller, idleFrames[0], weaponSprite, bulletPrefab, enemyPrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[T2Setup] Top-down setup finished.");
    }

    static Sprite[] ImportFrames(string folder, string prefix, float pixelsPerUnit, Vector2 pivot)
    {
        string[] files = Directory.GetFiles(folder, prefix + "_*.png")
            .Select(path => path.Replace('\\', '/'))
            .OrderBy(path => FrameIndex(path))
            .ToArray();

        var sprites = new List<Sprite>();

        foreach (string path in files)
        {
            Sprite sprite = ImportSprite(path, pixelsPerUnit, pivot);
            if (sprite != null)
                sprites.Add(sprite);
        }

        return sprites.ToArray();
    }

    static int FrameIndex(string path)
    {
        Match match = Regex.Match(Path.GetFileNameWithoutExtension(path), @"_(\d+)$");
        return match.Success ? int.Parse(match.Groups[1].Value) : 0;
    }

    static Sprite ImportSprite(string path, float pixelsPerUnit, Vector2 pivot)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[T2Setup] Missing texture: " + path);
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spritePixelsPerUnit = pixelsPerUnit;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static AnimationClip CreateSpriteClip(string name, Sprite[] frames, float framesPerSecond, bool loop)
    {
        if (frames.Length == 0)
            return null;

        var clip = new AnimationClip { frameRate = framesPerSecond };

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        var keys = new ObjectReferenceKeyframe[frames.Length];

        for (int i = 0; i < frames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i / framesPerSecond,
                value = frames[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string path = AnimDir + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);

        return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
    }

    static AnimatorController CreateController(
        string path,
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip attackClip,
        AnimationClip deathClip)
    {
        AssetDatabase.DeleteAsset(path);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        AnimatorState idle = machine.AddState("Idle");
        idle.motion = idleClip;

        AnimatorState walk = machine.AddState("Walk");
        walk.motion = walkClip;

        AnimatorState attack = machine.AddState("Attack");
        attack.motion = attackClip;

        AnimatorState death = machine.AddState("Death");
        death.motion = deathClip;

        machine.defaultState = idle;

        AnimatorStateTransition idleToWalk = idle.AddTransition(walk);
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = 0.1f;
        idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition walkToIdle = walk.AddTransition(idle);
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0.1f;
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        AnimatorStateTransition anyToAttack = machine.AddAnyStateTransition(attack);
        anyToAttack.hasExitTime = false;
        anyToAttack.duration = 0.05f;
        anyToAttack.canTransitionToSelf = false;
        anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        AnimatorStateTransition attackToIdle = attack.AddTransition(idle);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 0.9f;
        attackToIdle.duration = 0.1f;

        AnimatorStateTransition anyToDeath = machine.AddAnyStateTransition(death);
        anyToDeath.hasExitTime = false;
        anyToDeath.duration = 0.1f;
        anyToDeath.canTransitionToSelf = false;
        anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");

        return AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
    }

    static AnimatorController CreateEnemyController(
        string path,
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip deathClip)
    {
        AssetDatabase.DeleteAsset(path);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Dead", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        AnimatorState idle = machine.AddState("Idle");
        idle.motion = idleClip;

        AnimatorState walk = machine.AddState("Walk");
        walk.motion = walkClip;

        AnimatorState death = machine.AddState("Death");
        death.motion = deathClip;

        machine.defaultState = idle;

        AnimatorStateTransition idleToWalk = idle.AddTransition(walk);
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = 0.1f;
        idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition walkToIdle = walk.AddTransition(idle);
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0.1f;
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        AnimatorStateTransition anyToDeath = machine.AddAnyStateTransition(death);
        anyToDeath.hasExitTime = false;
        anyToDeath.duration = 0.1f;
        anyToDeath.canTransitionToSelf = false;
        anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "Dead");

        return AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
    }

    static GameObject CreateEnemyPrefab(Sprite idleSprite, AnimatorController controller)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        if (existing != null)
            AssetDatabase.DeleteAsset(EnemyPrefabPath);

        var root = new GameObject("Enemy");

        var renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = idleSprite;
        renderer.sortingLayerName = "Objects";
        renderer.sortingOrder = 7;

        var body = root.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var collider = root.AddComponent<CircleCollider2D>();
        collider.radius = 0.2f;
        collider.offset = new Vector2(0f, -0.05f);

        var animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        var enemy = root.AddComponent<Enemy>();
        enemy.maxHealth = 10;
        enemy.animator = animator;
        enemy.spriteRenderer = renderer;
        enemy.body = body;
        enemy.bodyCollider = collider;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);

        return prefab;
    }

    static GameObject CreateBulletPrefab(Sprite bulletSprite)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(BulletPrefabPath);
        if (existing != null)
        {
            var existingBullet = existing.GetComponent<Bullet>();
            if (existingBullet != null && existingBullet.damage != 1)
            {
                var serializedBullet = new SerializedObject(existingBullet);
                serializedBullet.FindProperty("damage").intValue = 1;
                serializedBullet.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(existingBullet);
            }

            return existing;
        }

        var root = new GameObject("Bullet");

        var renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = bulletSprite;
        renderer.sortingLayerName = "Player";
        renderer.sortingOrder = 11;

        var body = root.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var collider = root.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.5f;

        root.AddComponent<Bullet>();
        root.transform.localScale = Vector3.one * 0.12f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BulletPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);

        return prefab;
    }

    static void ConfigureScene(
        AnimatorController controller,
        Sprite idleSprite,
        Sprite weaponSprite,
        GameObject bulletPrefab,
        GameObject enemyPrefab)
    {
        UnityEngine.SceneManagement.Scene scene =
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("[T2Setup] Player object was not found in the scene.");
            return;
        }

        if (!UnityEditorInternal.InternalEditorUtility.tags.Contains("Player"))
            EnsureTag("Player");

        player.tag = "Player";

        var renderer = player.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.sprite = idleSprite;

        var body = player.GetComponent<Rigidbody2D>();
        if (body != null)
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

        Animator animator = player.GetComponent<Animator>();
        if (animator == null)
            animator = player.AddComponent<Animator>();

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        Transform pivot = player.transform.Find("WeaponPivot");
        if (pivot == null)
        {
            var pivotObject = new GameObject("WeaponPivot");
            pivotObject.transform.SetParent(player.transform, false);
            pivotObject.transform.localPosition = new Vector3(0.18f, -0.05f, 0f);
            pivotObject.transform.localScale = Vector3.one * 0.55f;
            pivot = pivotObject.transform;

            var pivotRenderer = pivotObject.AddComponent<SpriteRenderer>();
            pivotRenderer.sprite = weaponSprite;
            pivotRenderer.sortingLayerName = "Player";
            pivotRenderer.sortingOrder = 11;
        }

        Transform shootPoint = pivot.Find("ShootPoint");
        if (shootPoint == null)
        {
            var shootObject = new GameObject("ShootPoint");
            shootObject.transform.SetParent(pivot, false);
            shootObject.transform.localPosition = new Vector3(1.1f, 0f, 0f);
            shootPoint = shootObject.transform;
        }

        var movement = player.GetComponent<PlayerMovement>();
        if (movement == null)
        {
            Debug.LogError("[T2Setup] PlayerMovement was not found on the Player.");
            return;
        }

        var serialized = new SerializedObject(movement);
        serialized.FindProperty("cam").objectReferenceValue = Camera.main;
        serialized.FindProperty("weaponPivot").objectReferenceValue = pivot;
        serialized.FindProperty("shootPoint").objectReferenceValue = shootPoint;
        serialized.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
        serialized.FindProperty("animator").objectReferenceValue = animator;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var health = player.GetComponent<PlayerHealth>();
        if (health == null)
            health = player.AddComponent<PlayerHealth>();

        var serializedHealth = new SerializedObject(health);
        serializedHealth.FindProperty("maxHealth").intValue = 1;
        serializedHealth.FindProperty("animator").objectReferenceValue = animator;
        serializedHealth.FindProperty("movement").objectReferenceValue = movement;
        serializedHealth.FindProperty("body").objectReferenceValue = body;
        serializedHealth.ApplyModifiedPropertiesWithoutUndo();

        Enemy[] oldEnemies = UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include);
        foreach (Enemy oldEnemy in oldEnemies)
            UnityEngine.Object.DestroyImmediate(oldEnemy.gameObject);

        if (enemyPrefab != null)
        {
            SpawnEnemy(enemyPrefab, scene, "Enemy_1", new Vector3(16.0f, 2.0f, 0f));
            SpawnEnemy(enemyPrefab, scene, "Enemy_2", new Vector3(14.0f, 2.2f, 0f));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void SpawnEnemy(GameObject prefab, UnityEngine.SceneManagement.Scene scene,
        string name, Vector3 position)
    {
        GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        enemy.name = name;
        enemy.transform.position = position;
    }

    static void EnsureTag(string tag)
    {
        UnityEngine.Object[] assets =
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");

        if (assets.Length == 0)
        {
            Debug.LogError("[T2Setup] Could not load ProjectSettings/TagManager.asset.");
            return;
        }

        var tagManager = new SerializedObject(assets[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");

        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                return;
        }

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);

        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, name);
    }
}

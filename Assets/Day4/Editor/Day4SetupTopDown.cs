using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class Day4SetupTopDown
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string Day4Dir = "Assets/Day4";
    const string TileDir = "Assets/assets/kenney_top-down-shooter/PNG/Tiles";
    const string CharacterDir = "Assets/assets/Free 2D Animated Vector Game Character Sprites/Free 2D Animated Vector Game Character Sprites/Full body animated characters/Char 1/with hands";

    static readonly StringBuilder log = new StringBuilder();

    static void Log(string message)
    {
        log.AppendLine(message);
        Debug.Log(message);
    }

    public static void Run()
    {
        EnsureFolder("Assets", "Day4");
        EnsureFolder(Day4Dir, "Tiles");
        EnsureFolder(Day4Dir, "Animations");
        EnsureFolder(Day4Dir, "Materials");

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Cleanup();

        SetupTiles();
        SetupBridgeAndWater();
        SetupObstacles();
        SetupCollectiblesAndEnemies();
        SetupPlayerAndAnimator();
        SetupScoreManager();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string reportPath = System.Environment.GetEnvironmentVariable("DAY4_REPORT");
        if (string.IsNullOrEmpty(reportPath))
            reportPath = Path.Combine(Path.GetTempPath(), "day4_setup_topdown.txt");
        File.WriteAllText(reportPath, log.ToString());
    }

    static void Cleanup()
    {
        string[] names =
        {
            "Day4 Obstacles", "Day4 Pickups", "Water_Upper", "Water_Lower", "HingeBridge_Plank",
            "HingePost_Left", "HingePost_Right", "Tilemap_Water", "Enemy_3", "Enemy_4"
        };
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in all)
        {
            if (t != null && names.Contains(t.name))
                Object.DestroyImmediate(t.gameObject);
        }
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            AssetDatabase.CreateFolder(parent, child);
    }

    static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64f;
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }
        return sprite;
    }

    static Sprite LoadCharacterSprite(string fileName)
    {
        string path = CharacterDir + "/" + fileName;
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 1024f;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }
        return sprite;
    }

    static GameObject FindByName(string name)
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in all)
        {
            if (t.name == name)
                return t.gameObject;
        }
        return null;
    }

    static SpriteRenderer MakeSprite(string name, Transform parent, Vector3 position, Sprite sprite, Color color, string sortingLayer, int order, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        if (parent != null)
            go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = order;
        return sr;
    }

    static void SetupTiles()
    {
        GameObject grid = FindByName("Grid");
        Tilemap floor = FindByName("Tilemap_Floor").GetComponent<Tilemap>();
        Tilemap walls = FindByName("Tilemap_Walls").GetComponent<Tilemap>();
        TileBase floorTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/assets/Level/Tiles/Tile_Floor.asset");
        TileBase wallTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/assets/Level/Tiles/Tile_Wall.asset");

        int width = 42;
        int height = 18;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool inWater = x >= 28 && x <= 36 && y >= 6 && y <= 10;
                if (inWater)
                    floor.SetTile(new Vector3Int(x, y, 0), null);
                else
                    floor.SetTile(new Vector3Int(x, y, 0), floorTile);
            }
        }

        for (int x = -1; x <= width; x++)
        {
            walls.SetTile(new Vector3Int(x, -1, 0), wallTile);
            walls.SetTile(new Vector3Int(x, height, 0), wallTile);
        }
        for (int y = -1; y <= height; y++)
        {
            walls.SetTile(new Vector3Int(-1, y, 0), wallTile);
            walls.SetTile(new Vector3Int(width, y, 0), wallTile);
        }

        for (int y = 3; y <= 6; y++)
            walls.SetTile(new Vector3Int(19, y, 0), null);
        for (int x = 6; x <= 9; x++)
            walls.SetTile(new Vector3Int(x, 10, 0), null);

        GameObject waterGo = new GameObject("Tilemap_Water");
        waterGo.transform.SetParent(grid.transform, false);
        Tilemap water = waterGo.AddComponent<Tilemap>();
        TilemapRenderer waterRenderer = waterGo.AddComponent<TilemapRenderer>();
        TilemapRenderer floorRenderer = floor.GetComponent<TilemapRenderer>();
        waterRenderer.sortingLayerName = floorRenderer.sortingLayerName;
        waterRenderer.sortingOrder = floorRenderer.sortingOrder + 1;

        string waterTilePath = Day4Dir + "/Tiles/Tile_Water.asset";
        Tile waterTile = AssetDatabase.LoadAssetAtPath<Tile>(waterTilePath);
        if (waterTile == null)
        {
            waterTile = ScriptableObject.CreateInstance<Tile>();
            waterTile.sprite = LoadSprite(TileDir + "/tile_271.png");
            waterTile.color = new Color(0.22f, 0.58f, 0.95f, 0.9f);
            waterTile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(waterTile, waterTilePath);
        }
        water.color = Color.white;

        for (int y = 6; y <= 10; y++)
        {
            for (int x = 28; x <= 36; x++)
                water.SetTile(new Vector3Int(x, y, 0), waterTile);
        }

        Log("Tiles expanded to 42x18");
    }

    static void SetupBridgeAndWater()
    {
        GameObject grid = FindByName("Grid");
        Transform parent = grid.transform;

        GameObject upper = new GameObject("Water_Upper");
        upper.transform.SetParent(parent, false);
        upper.transform.position = new Vector3(32.5f, 10.3f, 0f);
        BoxCollider2D upperBox = upper.AddComponent<BoxCollider2D>();
        upperBox.size = new Vector2(9f, 1.4f);
        upperBox.isTrigger = true;
        WaterZone upperZone = upper.AddComponent<WaterZone>();
        upperZone.slowFactor = 0.45f;
        upperZone.carryVelocity = new Vector2(0f, -1.2f);
        upperZone.damage = 1;
        upperZone.damageInterval = 1f;

        GameObject lower = new GameObject("Water_Lower");
        lower.transform.SetParent(parent, false);
        lower.transform.position = new Vector3(32.5f, 6.8f, 0f);
        BoxCollider2D lowerBox = lower.AddComponent<BoxCollider2D>();
        lowerBox.size = new Vector2(9f, 1.6f);
        lowerBox.isTrigger = true;
        WaterZone lowerZone = lower.AddComponent<WaterZone>();
        lowerZone.slowFactor = 0.45f;
        lowerZone.carryVelocity = new Vector2(0f, -1.2f);
        lowerZone.damage = 1;
        lowerZone.damageInterval = 1f;

        GameObject bridge = new GameObject("HingeBridge_Plank");
        bridge.transform.position = new Vector3(32.5f, 8.5f, 0f);
        Rigidbody2D body = bridge.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.mass = 3f;
        body.linearDamping = 5f;
        body.angularDamping = 10f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        BoxCollider2D bridgeBox = bridge.AddComponent<BoxCollider2D>();
        bridgeBox.size = new Vector2(10f, 1.4f);

        HingeJoint2D hinge = bridge.AddComponent<HingeJoint2D>();
        hinge.autoConfigureConnectedAnchor = false;
        hinge.connectedBody = null;
        hinge.anchor = new Vector2(-5f, 0f);
        hinge.connectedAnchor = new Vector2(27.5f, 8.5f);
        hinge.useLimits = true;
        JointAngleLimits2D limits = new JointAngleLimits2D();
        limits.min = -4f;
        limits.max = 4f;
        hinge.limits = limits;

        MakeSprite("PlankVisual", bridge.transform, new Vector3(32.5f, 8.5f, 0f), LoadSprite(TileDir + "/tile_271.png"), new Color(0.72f, 0.52f, 0.3f, 1f), "Objects", 3, new Vector3(10f, 1.4f, 1f));
        MakeSprite("HingeMark", bridge.transform, new Vector3(27.5f, 8.5f, 0f), LoadSprite(TileDir + "/tile_207.png"), new Color(0.85f, 0.85f, 0.9f, 1f), "Objects", 5, new Vector3(0.6f, 0.6f, 1f));
        MakeSprite("HingePost_Left", grid.transform, new Vector3(27.5f, 8.5f, 0f), LoadSprite(TileDir + "/tile_130.png"), new Color(0.75f, 0.6f, 0.4f, 1f), "Objects", 2, new Vector3(0.7f, 1.6f, 1f));
        MakeSprite("HingePost_Right", grid.transform, new Vector3(37.75f, 8.5f, 0f), LoadSprite(TileDir + "/tile_130.png"), new Color(0.75f, 0.6f, 0.4f, 1f), "Objects", 2, new Vector3(0.7f, 1.6f, 1f));

        Log("Bridge + water created");
    }

    static void SetupObstacles()
    {
        GameObject root = new GameObject("Day4 Obstacles");
        PhysicsMaterial2D bouncy = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Day4Dir + "/Materials/Bouncy.physicsMaterial2D");
        if (bouncy == null)
        {
            bouncy = new PhysicsMaterial2D("Bouncy");
            bouncy.bounciness = 1f;
            bouncy.friction = 0.1f;
            bouncy.bounceCombine = PhysicsMaterialCombine2D.Maximum;
            bouncy.frictionCombine = PhysicsMaterialCombine2D.Minimum;
            AssetDatabase.CreateAsset(bouncy, Day4Dir + "/Materials/Bouncy.physicsMaterial2D");
        }

        Vector2[] bumperPositions =
        {
            new Vector2(22.5f, 3.5f), new Vector2(22.5f, 14.5f),
            new Vector2(41.1f, 2.3f), new Vector2(41.2f, 17.2f)
        };
        for (int i = 0; i < bumperPositions.Length; i++)
        {
            GameObject bumper = new GameObject("Bumper_" + (i + 1));
            bumper.transform.SetParent(root.transform, false);
            bumper.transform.position = bumperPositions[i];
            SpriteRenderer sr = bumper.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(TileDir + "/tile_206.png");
            sr.color = new Color(0.35f, 0.9f, 1f, 1f);
            sr.sortingLayerName = "Objects";
            sr.sortingOrder = 4;
            bumper.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            CircleCollider2D circle = bumper.AddComponent<CircleCollider2D>();
            circle.radius = 0.5f;
            circle.sharedMaterial = bouncy;
        }

        GameObject bouncyWall = new GameObject("BouncyWall_Top");
        bouncyWall.transform.SetParent(root.transform, false);
        bouncyWall.transform.position = new Vector3(24.5f, 17.8f, 0f);
        BoxCollider2D bwBox = bouncyWall.AddComponent<BoxCollider2D>();
        bwBox.size = new Vector2(4f, 0.3f);
        bwBox.sharedMaterial = bouncy;
        MakeSprite("BouncyWallVisual", bouncyWall.transform, new Vector3(24.5f, 17.8f, 0f), LoadSprite(TileDir + "/tile_271.png"), new Color(0.4f, 0.85f, 1f, 0.95f), "Objects", 2, new Vector3(4f, 0.3f, 1f));

        GameObject fan = new GameObject("Fan_Up");
        fan.transform.SetParent(root.transform, false);
        fan.transform.position = new Vector3(23.5f, 12f, 0f);
        BoxCollider2D fanBox = fan.AddComponent<BoxCollider2D>();
        fanBox.size = new Vector2(3f, 4f);
        fanBox.isTrigger = true;
        fanBox.usedByEffector = true;
        AreaEffector2D area = fan.AddComponent<AreaEffector2D>();
        area.forceAngle = 90f;
        area.forceMagnitude = 22f;
        area.forceVariation = 0f;
        area.linearDamping = 0f;
        area.angularDamping = 0f;
        MakeSprite("FanVisual", fan.transform, new Vector3(23.5f, 12f, 0f), LoadSprite(TileDir + "/tile_132.png"), new Color(0.5f, 0.85f, 1f, 0.22f), "Objects", 1, new Vector3(2.6f, 3.6f, 1f));

        GameObject magnetPull = new GameObject("Magnet_Pull");
        magnetPull.transform.SetParent(root.transform, false);
        magnetPull.transform.position = new Vector3(39.6f, 11.6f, 0f);
        CircleCollider2D pullCircle = magnetPull.AddComponent<CircleCollider2D>();
        pullCircle.radius = 2f;
        pullCircle.isTrigger = true;
        pullCircle.usedByEffector = true;
        PointEffector2D pull = magnetPull.AddComponent<PointEffector2D>();
        pull.forceMagnitude = -18f;
        pull.forceVariation = 0f;
        pull.distanceScale = 1f;
        pull.forceMode = EffectorForceMode2D.Constant;
        pull.linearDamping = 0f;
        pull.angularDamping = 0f;
        MakeSprite("MagnetPullVisual", magnetPull.transform, new Vector3(39.6f, 11.6f, 0f), LoadSprite(TileDir + "/tile_206.png"), new Color(0.3f, 0.5f, 1f, 0.9f), "Objects", 3, new Vector3(1.2f, 1.2f, 1f));

        GameObject magnetPush = new GameObject("Magnet_Push");
        magnetPush.transform.SetParent(root.transform, false);
        magnetPush.transform.position = new Vector3(23.5f, 2.5f, 0f);
        CircleCollider2D pushCircle = magnetPush.AddComponent<CircleCollider2D>();
        pushCircle.radius = 1.8f;
        pushCircle.isTrigger = true;
        pushCircle.usedByEffector = true;
        PointEffector2D push = magnetPush.AddComponent<PointEffector2D>();
        push.forceMagnitude = 16f;
        push.forceVariation = 0f;
        push.distanceScale = 1f;
        push.forceMode = EffectorForceMode2D.Constant;
        push.linearDamping = 0f;
        push.angularDamping = 0f;
        MakeSprite("MagnetPushVisual", magnetPush.transform, new Vector3(23.5f, 2.5f, 0f), LoadSprite(TileDir + "/tile_207.png"), new Color(1f, 0.4f, 0.3f, 0.9f), "Objects", 3, new Vector3(1.2f, 1.2f, 1f));

        Vector3[] spikePositions = { new Vector3(22f, 16.9f, 0f), new Vector3(39.6f, 5.6f, 0f) };
        Vector2[] spikeSizes = { new Vector2(2.4f, 0.6f), new Vector2(2.4f, 0.6f) };
        for (int i = 0; i < spikePositions.Length; i++)
        {
            GameObject spikes = new GameObject("Spikes_" + (i + 1));
            spikes.transform.SetParent(root.transform, false);
            spikes.transform.position = spikePositions[i];
            BoxCollider2D box = spikes.AddComponent<BoxCollider2D>();
            box.size = spikeSizes[i];
            box.isTrigger = true;
            Hazard hazard = spikes.AddComponent<Hazard>();
            hazard.damage = 1;
            MakeSprite("SpikesVisual", spikes.transform, spikePositions[i], LoadSprite(TileDir + "/tile_115.png"), new Color(1f, 0.38f, 0.32f, 1f), "Objects", 2, new Vector3(spikeSizes[i].x, spikeSizes[i].y, 1f));
        }

        SetupMask(root.transform);

        Vector3[] cratePositions = { new Vector3(26f, 12.5f, 0f), new Vector3(38.2f, 3.4f, 0f) };
        string[] crateSprites = { "/tile_129.png", "/tile_130.png" };
        for (int i = 0; i < cratePositions.Length; i++)
        {
            SpriteRenderer sr = MakeSprite("Day4_Crate_" + (i + 1), root.transform, cratePositions[i], LoadSprite(TileDir + crateSprites[i]), Color.white, "Objects", 5, Vector3.one);
            BoxCollider2D box = sr.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.85f, 0.85f);
        }

        Log("Obstacles created: bumpers, bouncy wall, fan, magnets, spikes, mask, crates");
    }

    static void SetupMask(Transform parent)
    {
        GameObject maskGo = new GameObject("SpriteMask_Secret");
        maskGo.transform.SetParent(parent, false);
        maskGo.transform.position = new Vector3(39.4f, 15.8f, 0f);
        maskGo.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
        SpriteMask mask = maskGo.AddComponent<SpriteMask>();
        mask.sprite = LoadSprite(TileDir + "/tile_132.png");
        mask.alphaCutoff = 0.1f;
        mask.sortingLayerName = "Objects";
        mask.sortingOrder = 15;

        GameObject cover = new GameObject("MaskCover");
        cover.transform.SetParent(parent, false);
        cover.transform.position = new Vector3(39.4f, 15.8f, 0f);
        SpriteRenderer coverRenderer = cover.AddComponent<SpriteRenderer>();
        coverRenderer.sprite = LoadSprite(TileDir + "/tile_271.png");
        coverRenderer.color = new Color(0.03f, 0.03f, 0.06f, 0.96f);
        coverRenderer.sortingLayerName = "Objects";
        coverRenderer.sortingOrder = 20;
        coverRenderer.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
        cover.transform.localScale = new Vector3(3.4f, 3.4f, 1f);
    }

    static GameObject MakePickup(Transform parent, string name, Vector3 position, string spriteFile, Color color, int points, int healAmount, string itemName)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite(TileDir + "/" + spriteFile);
        sr.color = color;
        sr.sortingLayerName = "Objects";
        sr.sortingOrder = 6;
        go.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.7f, 0.7f);
        box.isTrigger = true;
        Collectible collectible = go.AddComponent<Collectible>();
        collectible.points = points;
        collectible.healAmount = healAmount;
        collectible.itemName = itemName;
        return go;
    }

    static void SetupCollectiblesAndEnemies()
    {
        Transform root = new GameObject("Day4 Pickups").transform;

        GameObject existingCrystal = FindByName("Collectible_Crystal");
        if (existingCrystal != null)
        {
            Collectible c = existingCrystal.GetComponent<Collectible>();
            if (c == null)
                c = existingCrystal.AddComponent<Collectible>();
            c.points = 10;
            c.healAmount = 0;
            c.itemName = "Crystal";
        }

        Color crystalColor = Color.white;
        MakePickup(root, "Crystal_2", new Vector3(21.5f, 16.5f, 0f), "tile_237.png", crystalColor, 10, 0, "Crystal");
        MakePickup(root, "Crystal_3", new Vector3(26.5f, 16.2f, 0f), "tile_237.png", crystalColor, 10, 0, "Crystal");
        MakePickup(root, "Crystal_4", new Vector3(27f, 3.6f, 0f), "tile_237.png", crystalColor, 10, 0, "Crystal");
        MakePickup(root, "Crystal_5", new Vector3(41.1f, 6.6f, 0f), "tile_237.png", crystalColor, 10, 0, "Crystal");
        MakePickup(root, "Crystal_6", new Vector3(37.8f, 1.2f, 0f), "tile_237.png", crystalColor, 10, 0, "Crystal");
        MakePickup(root, "Crystal_Secret", new Vector3(39.4f, 15.8f, 0f), "tile_237.png", new Color(1f, 0.85f, 0.3f, 1f), 25, 0, "Secret Crystal").GetComponent<SpriteRenderer>().sortingOrder = 16;
        GameObject secret = FindByName("Crystal_Secret");
        secret.GetComponent<SpriteRenderer>().maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

        MakePickup(root, "HealthPickup_1", new Vector3(25.5f, 6.4f, 0f), "tile_132.png", new Color(0.4f, 1f, 0.5f, 1f), 0, 2, "Health");
        MakePickup(root, "HealthPickup_2", new Vector3(38.3f, 9.8f, 0f), "tile_132.png", new Color(0.4f, 1f, 0.5f, 1f), 0, 2, "Health");

        ConfigureEnemy(FindByName("Enemy_1"), 1.8f);
        ConfigureEnemy(FindByName("Enemy_2"), 1.8f);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/T2/Enemy.prefab");
        Enemy prefabEnemy = prefab.GetComponent<Enemy>();
        prefabEnemy.maxHealth = 3;
        prefabEnemy.knockbackForce = 8f;
        prefabEnemy.knockbackTime = 0.2f;
        prefabEnemy.hurtFlashTime = 0.15f;
        prefabEnemy.patrolDistance = 2f;
        EditorUtility.SetDirty(prefab);

        SpawnEnemy(prefab, "Enemy_3", new Vector3(25.5f, 9.5f, 0f), 1.8f);
        SpawnEnemy(prefab, "Enemy_4", new Vector3(39.2f, 2.4f, 0f), 1.1f);

        Log("Pickups + enemies configured");
    }

    static void ConfigureEnemy(GameObject go, float patrol)
    {
        if (go == null)
            return;
        Enemy enemy = go.GetComponent<Enemy>();
        enemy.maxHealth = 3;
        enemy.patrolDistance = patrol;
        enemy.patrolHorizontal = true;
        enemy.moveSpeed = 2.2f;
        enemy.knockbackForce = 8f;
        enemy.knockbackTime = 0.2f;
        enemy.hurtFlashTime = 0.15f;
        EditorUtility.SetDirty(enemy);
    }

    static void SpawnEnemy(GameObject prefab, string name, Vector3 position, float patrol)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.position = position;
        PrefabUtility.RecordPrefabInstancePropertyModifications(go);
        ConfigureEnemy(go, patrol);
    }

    static void SetupPlayerAndAnimator()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        movement.useCameraBounds = true;
        movement.cameraBounds = new Rect(0f, 0f, 42f, 18f);
        movement.dashSpeed = 15f;
        movement.dashTime = 0.18f;
        movement.dashCooldown = 0.6f;
        EditorUtility.SetDirty(movement);

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        health.maxHealth = 5;
        health.invincibilityTime = 1f;
        health.knockbackForce = 9f;
        health.knockbackLockTime = 0.22f;
        health.spriteRenderer = player.GetComponent<SpriteRenderer>();
        health.movement = movement;
        health.body = player.GetComponent<Rigidbody2D>();
        EditorUtility.SetDirty(health);

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 6.3f;
            EditorUtility.SetDirty(cam);
        }

        EnsureAnimatorState("Dash", "Dash", "PlayerDash", "roll", 5, 10f, 1f);
        EnsureAnimatorState("Hurt", "Hurt", "PlayerHurt", "hit", 3, 5f, 1f);
        Log("Player configured (health 5, dash, bounds, animator states)");
    }

    static void EnsureAnimatorState(string triggerName, string stateName, string clipName, string framePrefix, int frameCount, float fps, float exitTime)
    {
        string controllerPath = "Assets/T2/Animators/PlayerAnimator.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            Log("ERROR: PlayerAnimator.controller not found");
            return;
        }

        if (!controller.parameters.Any(p => p.name == triggerName))
            controller.AddParameter(triggerName, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        ChildAnimatorState existing = sm.states.FirstOrDefault(s => s.state.name == stateName || s.state.name == clipName);
        bool hasState = existing.state != null;

        string clipPath = Day4Dir + "/Animations/" + clipName + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        clip.frameRate = fps;
        EditorCurveBinding binding = new EditorCurveBinding();
        binding.type = typeof(SpriteRenderer);
        binding.path = "";
        binding.propertyName = "m_Sprite";

        List<ObjectReferenceKeyframe> keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < frameCount; i++)
        {
            Sprite sprite = LoadCharacterSprite(framePrefix + "_" + i + ".png");
            if (sprite == null)
            {
                Log("ERROR: missing sprite " + framePrefix + "_" + i);
                continue;
            }
            ObjectReferenceKeyframe key = new ObjectReferenceKeyframe();
            key.time = i / fps;
            key.value = sprite;
            keys.Add(key);
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);

        AnimatorState state;
        if (hasState)
        {
            state = existing.state;
            state.name = stateName;
        }
        else
        {
            state = sm.AddState(stateName);
        }
        state.motion = clip;

        if (!hasState)
        {
            AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
            enter.hasExitTime = false;
            enter.exitTime = 0f;
            enter.duration = 0f;
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
        }

        AnimatorState idle = sm.defaultState;
        bool hasExit = false;
        foreach (AnimatorStateTransition transition in state.transitions)
        {
            if (transition.destinationState == idle)
            {
                transition.hasExitTime = true;
                transition.exitTime = exitTime;
                transition.duration = 0.05f;
                hasExit = true;
            }
        }
        if (!hasExit)
        {
            AnimatorStateTransition exit = state.AddTransition(idle);
            exit.hasExitTime = true;
            exit.exitTime = exitTime;
            exit.duration = 0.05f;
        }

        EditorUtility.SetDirty(controller);
        Log("Animator state configured: " + stateName + " (fps " + fps + ", exit " + exitTime + ", keys " + keys.Count + ")");
    }

    static void SetupScoreManager()
    {
        if (FindByName("ScoreManager") == null)
        {
            GameObject go = new GameObject("ScoreManager");
            go.AddComponent<ScoreManager>();
        }
    }
}


using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ALAT BANTU EDITOR: membuat scene MainMenu & Game secara otomatis
/// (map, kucing placeholder, kamera, manager, UI lengkap, Build Settings).
/// Menu: Tools > Cat Adventure > Buat Semua Scene
/// Script ini HANYA berjalan di Unity Editor (tidak ikut ke file .exe).
/// </summary>
public static class CatAdventureSceneBuilder
{
    const string SceneFolder = "Assets/Scenes";
    const string MatFolder = "Assets/Materials/Generated";
    const string GameScenePath = SceneFolder + "/Game.unity";
    const string MenuScenePath = SceneFolder + "/MainMenu.unity";

    static readonly Color Orange = new Color(1f, 0.6f, 0.2f);

    // =====================================================================
    // MENU
    // =====================================================================
    [MenuItem("Tools/Cat Adventure/Buat Semua Scene (Main Menu + Game)", false, 0)]
    public static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CreateMainMenuScene();
        CreateGameScene();
        RegisterScenesInBuildSettings();
        EditorSceneManager.OpenScene(MenuScenePath);
        EditorUtility.DisplayDialog("Cat Adventure 3D",
            "Scene MainMenu dan Game berhasil dibuat!\n\nScene MainMenu sudah dibuka. Tekan tombol Play untuk mencoba.",
            "Mantap!");
    }

    [MenuItem("Tools/Cat Adventure/Buat Scene Game Saja", false, 1)]
    public static void BuildGameOnly()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CreateGameScene();
        RegisterScenesInBuildSettings();
    }

    [MenuItem("Tools/Cat Adventure/Buat Scene Main Menu Saja", false, 2)]
    public static void BuildMenuOnly()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CreateMainMenuScene();
        RegisterScenesInBuildSettings();
    }

    // =====================================================================
    // SCENE GAME
    // =====================================================================
    static void CreateGameScene()
    {
        EnsureFolder(SceneFolder);
        EnsureFolder(MatFolder);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Random.InitState(42);

        Transform env = new GameObject("=== ENVIRONMENT ===").transform;
        Transform items = new GameObject("=== COLLECTIBLES ===").transform;

        BuildGround(env);
        BuildHouseAndYard(env);
        BuildGarden(env);
        BuildPlayArea(env);
        BuildRoad(env);
        AreaGate villageGate = BuildVillage(env);
        BuildTrees(env);
        BuildGrass(env);
        BuildBoundaries(env);
        BuildCollectibles(items);

        // Kucing
        GameObject cat = BuildCat(new Vector3(0f, 0.1f, -8f));

        // Kamera
        Camera cam = Object.FindFirstObjectByType<Camera>();
        cam.transform.position = cat.transform.position + new Vector3(0f, 2f, -4f);
        CameraFollow follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.target = cat.transform;
        cat.GetComponent<CatController>().cameraTransform = cam.transform;

        // Manager
        GameObject managers = new GameObject("GameManager");
        GameManager gm = managers.AddComponent<GameManager>();
        gm.playerHealth = cat.GetComponent<CatHealth>();
        gm.playerEnergy = cat.GetComponent<CatEnergy>();
        MissionManager mm = managers.AddComponent<MissionManager>();
        mm.missions = DefaultMissions(villageGate);

        BuildGameUI();

        EditorSceneManager.SaveScene(scene, GameScenePath);
    }

    static List<Mission> DefaultMissions(AreaGate gate)
    {
        return new List<Mission>
        {
            new Mission { title = "Sarapan Pagi", description = "Kucing lapar! Cari dan makan 3 ikan di sekitar rumah (tekan E).",
                          type = MissionType.CollectFish, targetAmount = 3, rewardCoins = 5, rewardXP = 30 },
            new Mission { title = "Pemburu Koin", description = "Kumpulkan 10 koin di halaman, jalan, dan area bermain.",
                          type = MissionType.CollectCoins, targetAmount = 10, rewardCoins = 0, rewardXP = 40 },
            new Mission { title = "Makan Siang", description = "Makan dari mangkuk makanan di halaman rumah.",
                          type = MissionType.EatFood, targetAmount = 1, rewardCoins = 10, rewardXP = 30,
                          gatesToUnlock = new[] { gate } },
            new Mission { title = "Petualangan di Desa", description = "Gerbang desa terbuka! Seberangi jalan dan temukan 5 ikan lagi.",
                          type = MissionType.CollectFish, targetAmount = 5, rewardCoins = 20, rewardXP = 50 },
            new Mission { title = "Kucing Hebat", description = "Kumpulkan XP sampai kucing mencapai Level 4.",
                          type = MissionType.ReachLevel, targetAmount = 4, rewardCoins = 0, rewardXP = 0 },
        };
    }

    // ---------------------------------------------------------------------
    // Lingkungan
    // ---------------------------------------------------------------------
    static void BuildGround(Transform env)
    {
        Prim(PrimitiveType.Plane, "Tanah Rumput", Vector3.zero, new Vector3(12f, 1f, 12f),
             Mat("Grass", new Color(0.45f, 0.75f, 0.35f)), env);
    }

    static void BuildHouseAndYard(Transform env)
    {
        Transform h = Group("Rumah & Halaman", env);
        Material wall = Mat("Wall", new Color(0.96f, 0.91f, 0.8f));
        Material roof = Mat("Roof", new Color(0.78f, 0.27f, 0.2f));
        Material wood = Mat("Wood", new Color(0.55f, 0.36f, 0.2f));
        Material stone = Mat("Stone", new Color(0.75f, 0.75f, 0.72f));
        Material cushion = Mat("Cushion", new Color(0.4f, 0.55f, 0.9f));

        // Rumah (pintu di depan, lebar 3m)
        Prim(PrimitiveType.Cube, "Lantai", new Vector3(0f, 0.05f, -18f), new Vector3(8f, 0.1f, 8f), wood, h);
        Prim(PrimitiveType.Cube, "Dinding Belakang", new Vector3(0f, 1.5f, -22f), new Vector3(8f, 3f, 0.3f), wall, h);
        Prim(PrimitiveType.Cube, "Dinding Kiri", new Vector3(-4f, 1.5f, -18f), new Vector3(0.3f, 3f, 8f), wall, h);
        Prim(PrimitiveType.Cube, "Dinding Kanan", new Vector3(4f, 1.5f, -18f), new Vector3(0.3f, 3f, 8f), wall, h);
        Prim(PrimitiveType.Cube, "Dinding Depan Kiri", new Vector3(-2.75f, 1.5f, -14f), new Vector3(2.5f, 3f, 0.3f), wall, h);
        Prim(PrimitiveType.Cube, "Dinding Depan Kanan", new Vector3(2.75f, 1.5f, -14f), new Vector3(2.5f, 3f, 0.3f), wall, h);
        Prim(PrimitiveType.Cube, "Atas Pintu", new Vector3(0f, 2.6f, -14f), new Vector3(3f, 0.8f, 0.3f), wall, h);
        Prim(PrimitiveType.Cube, "Atap Kiri", new Vector3(-2.1f, 4.4f, -18f), new Vector3(5f, 0.25f, 8.8f), roof, h, true, new Vector3(0f, 0f, 35f));
        Prim(PrimitiveType.Cube, "Atap Kanan", new Vector3(2.1f, 4.4f, -18f), new Vector3(5f, 0.25f, 8.8f), roof, h, true, new Vector3(0f, 0f, -35f));
        Prim(PrimitiveType.Cylinder, "Kasur Kucing", new Vector3(-2.5f, 0.15f, -20f), new Vector3(1.4f, 0.08f, 1.4f), cushion, h);

        // Pagar halaman
        Prim(PrimitiveType.Cube, "Pagar Kiri", new Vector3(-10f, 0.4f, -15f), new Vector3(0.15f, 0.8f, 18f), wood, h);
        Prim(PrimitiveType.Cube, "Pagar Kanan", new Vector3(10f, 0.4f, -15f), new Vector3(0.15f, 0.8f, 18f), wood, h);
        Prim(PrimitiveType.Cube, "Pagar Belakang", new Vector3(0f, 0.4f, -24f), new Vector3(20f, 0.8f, 0.15f), wood, h);
        Prim(PrimitiveType.Cube, "Pagar Depan Kiri", new Vector3(-6f, 0.4f, -6f), new Vector3(8f, 0.8f, 0.15f), wood, h);
        Prim(PrimitiveType.Cube, "Pagar Depan Kanan", new Vector3(6f, 0.4f, -6f), new Vector3(8f, 0.8f, 0.15f), wood, h);

        // Jalan setapak rumah -> jalan raya
        Prim(PrimitiveType.Cube, "Jalan Setapak", new Vector3(0f, 0.03f, -3.5f), new Vector3(2f, 0.05f, 21f), stone, h, false);

        // Tempat makan kucing
        BuildFoodBowl(h, new Vector3(3f, 0f, -11f));
    }

    static void BuildGarden(Transform env)
    {
        Transform g = Group("Taman Bunga", env);
        Material dirt = Mat("Dirt", new Color(0.45f, 0.3f, 0.18f));
        Material stem = Mat("Stem", new Color(0.2f, 0.55f, 0.2f));
        Material wood = Mat("Wood", new Color(0.55f, 0.36f, 0.2f));
        Material[] petals =
        {
            Mat("Flower_Red", new Color(0.95f, 0.25f, 0.3f)),
            Mat("Flower_Yellow", new Color(1f, 0.85f, 0.2f)),
            Mat("Flower_Pink", new Color(1f, 0.55f, 0.8f)),
            Mat("Flower_Purple", new Color(0.6f, 0.4f, 0.95f)),
            Mat("Flower_White", Color.white),
        };

        float[] bedZ = { -14f, -9f, -4f };
        foreach (float z in bedZ)
        {
            Prim(PrimitiveType.Cube, "Bedeng Bunga", new Vector3(-25f, 0.1f, z), new Vector3(8f, 0.2f, 2.5f), dirt, g);
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = new Vector3(-28.5f + i * 0.9f + Random.Range(-0.2f, 0.2f), 0f, z + Random.Range(-0.8f, 0.8f));
                Prim(PrimitiveType.Cylinder, "Batang", p + new Vector3(0f, 0.4f, 0f), new Vector3(0.04f, 0.2f, 0.04f), stem, g, false);
                Prim(PrimitiveType.Sphere, "Bunga", p + new Vector3(0f, 0.65f, 0f), Vector3.one * 0.22f,
                     petals[Random.Range(0, petals.Length)], g, false);
            }
        }
        Prim(PrimitiveType.Cube, "Bangku Taman", new Vector3(-19f, 0.4f, -9f), new Vector3(0.8f, 0.15f, 2.5f), wood, g);
    }

    static void BuildPlayArea(Transform env)
    {
        Transform p = Group("Area Bermain", env);
        Material sand = Mat("Sand", new Color(0.93f, 0.85f, 0.6f));
        Material blue = Mat("Play_Blue", new Color(0.3f, 0.6f, 1f));
        Material red = Mat("Play_Red", new Color(1f, 0.35f, 0.3f));
        Material yellow = Mat("Play_Yellow", new Color(1f, 0.85f, 0.25f));
        Material water = Mat("Water", new Color(0.3f, 0.55f, 0.95f));

        Prim(PrimitiveType.Cube, "Kotak Pasir", new Vector3(25f, 0.1f, -15f), new Vector3(6f, 0.2f, 6f), sand, p);

        // Platform lompat (makin tinggi)
        Prim(PrimitiveType.Cube, "Platform 1", new Vector3(20f, 0.25f, -5f), new Vector3(2f, 0.5f, 2f), red, p);
        Prim(PrimitiveType.Cube, "Platform 2", new Vector3(22.5f, 0.6f, -3f), new Vector3(2f, 1.2f, 2f), yellow, p);
        Prim(PrimitiveType.Cube, "Platform 3", new Vector3(25f, 1f, -1f), new Vector3(2f, 2f, 2f), blue, p);

        // Perosotan + menara
        Prim(PrimitiveType.Cube, "Perosotan", new Vector3(30f, 1.27f, -8f), new Vector3(2f, 0.2f, 6f), red, p, true, new Vector3(-25f, 0f, 0f));
        Prim(PrimitiveType.Cube, "Menara", new Vector3(30f, 1.27f, -4.3f), new Vector3(2f, 2.54f, 2f), blue, p);

        // Bola mainan
        Prim(PrimitiveType.Sphere, "Bola Merah", new Vector3(18f, 0.4f, -12f), Vector3.one * 0.8f, red, p);
        Prim(PrimitiveType.Sphere, "Bola Kuning", new Vector3(27f, 0.3f, -18f), Vector3.one * 0.6f, yellow, p);

        // Genangan air (berbahaya)
        GameObject puddle = Prim(PrimitiveType.Cube, "Genangan Air (Bahaya)", new Vector3(14f, 0.02f, -2f),
                                 new Vector3(3f, 0.04f, 3f), water, p);
        puddle.GetComponent<Collider>().isTrigger = true;
        puddle.AddComponent<DamageZone>().damage = 10f;
    }

    static void BuildRoad(Transform env)
    {
        Transform r = Group("Jalan Raya", env);
        Material asphalt = Mat("Asphalt", new Color(0.25f, 0.25f, 0.27f));
        Material stripe = Mat("Stripe", Color.white);
        Prim(PrimitiveType.Cube, "Aspal", new Vector3(0f, 0.03f, 10f), new Vector3(120f, 0.06f, 6f), asphalt, r, false);
        for (float x = -57f; x <= 57f; x += 6f)
            Prim(PrimitiveType.Cube, "Marka", new Vector3(x, 0.07f, 10f), new Vector3(2f, 0.02f, 0.2f), stripe, r, false);
    }

    static AreaGate BuildVillage(Transform env)
    {
        Transform v = Group("Desa", env);
        Material brick = Mat("Brick", new Color(0.7f, 0.4f, 0.3f));
        Material gateMat = Mat("Gate", new Color(0.6f, 0.3f, 0.15f));
        Material stone = Mat("Stone", new Color(0.75f, 0.75f, 0.72f));
        Material water = Mat("Water", new Color(0.3f, 0.55f, 0.95f));

        // Tembok pembatas desa dengan gerbang di tengah
        Prim(PrimitiveType.Cube, "Tembok Desa Kiri", new Vector3(-31.5f, 1.25f, 19f), new Vector3(57f, 2.5f, 0.5f), brick, v);
        Prim(PrimitiveType.Cube, "Tembok Desa Kanan", new Vector3(31.5f, 1.25f, 19f), new Vector3(57f, 2.5f, 0.5f), brick, v);

        GameObject gateRoot = new GameObject("Gerbang Desa");
        gateRoot.transform.SetParent(v, false);
        gateRoot.transform.position = new Vector3(0f, 0f, 19f);
        GameObject barrier = Prim(PrimitiveType.Cube, "Penghalang", new Vector3(0f, 1.25f, 0f), new Vector3(6f, 2.5f, 0.4f), gateMat, gateRoot.transform);
        AreaGate gate = gateRoot.AddComponent<AreaGate>();
        gate.areaName = "Desa";
        gate.requiredLevel = 3;
        gate.barrier = barrier;

        Prim(PrimitiveType.Cube, "Jalan Desa", new Vector3(0f, 0.03f, 39.5f), new Vector3(4f, 0.05f, 41f), stone, v, false);

        // Bangunan
        Building(v, "Rumah Warga 1", new Vector3(-12f, 0f, 30f), new Vector3(8f, 4f, 6f), new Color(0.95f, 0.8f, 0.55f));
        Building(v, "Rumah Warga 2", new Vector3(12f, 0f, 30f), new Vector3(8f, 4f, 6f), new Color(0.7f, 0.85f, 0.95f));
        Building(v, "Toko Ikan", new Vector3(-14f, 0f, 45f), new Vector3(10f, 5f, 8f), new Color(0.8f, 0.95f, 0.75f));
        Building(v, "Rumah Warga 3", new Vector3(14f, 0f, 45f), new Vector3(10f, 5f, 8f), new Color(0.95f, 0.7f, 0.75f));
        Building(v, "Gudang", new Vector3(-32f, 0f, 35f), new Vector3(8f, 4f, 6f), new Color(0.8f, 0.75f, 0.7f));
        Building(v, "Rumah Warga 4", new Vector3(32f, 0f, 35f), new Vector3(8f, 4f, 6f), new Color(0.9f, 0.9f, 0.65f));
        Building(v, "Balai Desa", new Vector3(0f, 0f, 56f), new Vector3(12f, 6f, 6f), new Color(0.95f, 0.95f, 0.95f));

        BuildFoodBowl(v, new Vector3(5f, 0f, 27f));

        GameObject puddle = Prim(PrimitiveType.Cube, "Genangan Air (Bahaya)", new Vector3(-6f, 0.02f, 37f),
                                 new Vector3(3f, 0.04f, 2f), water, v);
        puddle.GetComponent<Collider>().isTrigger = true;
        puddle.AddComponent<DamageZone>().damage = 10f;

        return gate;
    }

    static void Building(Transform parent, string name, Vector3 pos, Vector3 size, Color color)
    {
        Transform b = Group(name, parent);
        b.position = pos;
        Material body = Mat("Building_" + name.Replace(" ", "_"), color);
        Material roof = Mat("Roof", new Color(0.78f, 0.27f, 0.2f));
        Material door = Mat("Door", new Color(0.4f, 0.25f, 0.15f));
        Material glass = Mat("Window", new Color(0.6f, 0.85f, 1f));

        Prim(PrimitiveType.Cube, "Badan", new Vector3(0f, size.y / 2f, 0f), size, body, b);
        float r = size.x * 0.72f;
        Prim(PrimitiveType.Cube, "Atap", new Vector3(0f, size.y, 0f), new Vector3(r, r, size.z + 0.4f), roof, b, false, new Vector3(0f, 0f, 45f));

        // Pintu & jendela menghadap jalan desa (x = 0)
        float side = pos.x < 0f ? 1f : -1f;
        float face = side * (size.x / 2f + 0.03f);
        if (Mathf.Abs(pos.x) < 1f)
        {
            Prim(PrimitiveType.Cube, "Pintu", new Vector3(0f, 1f, -size.z / 2f - 0.03f), new Vector3(1.4f, 2f, 0.1f), door, b, false);
            return;
        }
        Prim(PrimitiveType.Cube, "Pintu", new Vector3(face, 1f, 0f), new Vector3(0.1f, 2f, 1.2f), door, b, false);
        Prim(PrimitiveType.Cube, "Jendela 1", new Vector3(face, 2.2f, -size.z / 3f), new Vector3(0.1f, 0.9f, 1f), glass, b, false);
        Prim(PrimitiveType.Cube, "Jendela 2", new Vector3(face, 2.2f, size.z / 3f), new Vector3(0.1f, 0.9f, 1f), glass, b, false);
    }

    static void BuildTrees(Transform env)
    {
        Transform t = Group("Pepohonan", env);
        Material trunk = Mat("Trunk", new Color(0.45f, 0.3f, 0.18f));
        Material leaf = Mat("Leaves", new Color(0.25f, 0.6f, 0.25f));
        Material leaf2 = Mat("Leaves_Light", new Color(0.4f, 0.7f, 0.3f));

        Vector2[] spots =
        {
            new Vector2(-15,-25), new Vector2(-20,-22), new Vector2(15,-25), new Vector2(20,-22),
            new Vector2(-40,-10), new Vector2(-45,5), new Vector2(-35,-30), new Vector2(40,-10),
            new Vector2(45,5), new Vector2(38,-30), new Vector2(-20,4), new Vector2(15,4),
            new Vector2(-50,-40), new Vector2(50,-40), new Vector2(-24,30), new Vector2(24,25),
            new Vector2(-40,50), new Vector2(40,50), new Vector2(-50,25), new Vector2(50,26),
            new Vector2(-8,48), new Vector2(8,50), new Vector2(0,-35), new Vector2(-30,-45), new Vector2(30,-45),
        };

        foreach (Vector2 s in spots)
        {
            float k = Random.Range(0.8f, 1.3f);
            Transform tree = Group("Pohon", t);
            tree.position = new Vector3(s.x, 0f, s.y);
            Prim(PrimitiveType.Cylinder, "Batang", new Vector3(0f, 1.2f * k, 0f), new Vector3(0.4f, 1.2f, 0.4f) * k, trunk, tree);
            Prim(PrimitiveType.Sphere, "Daun", new Vector3(0f, 3.2f * k, 0f), Vector3.one * 2.6f * k, leaf, tree, false);
            Prim(PrimitiveType.Sphere, "Daun 2", new Vector3(0.6f * k, 3.9f * k, 0.3f * k), Vector3.one * 1.6f * k, leaf2, tree, false);
        }
    }

    static void BuildGrass(Transform env)
    {
        Transform g = Group("Rumput", env);
        Material grass = Mat("Grass_Dark", new Color(0.3f, 0.6f, 0.25f));
        int made = 0, tries = 0;
        while (made < 70 && tries < 500)
        {
            tries++;
            float x = Random.Range(-55f, 55f), z = Random.Range(-55f, 55f);
            if (Mathf.Abs(z - 10f) < 4f) continue;                                   // jalan raya
            if (Mathf.Abs(x) < 5f && z > -23f && z < -13f) continue;                // dalam rumah
            if (Mathf.Abs(x) < 3f && z > 17f) continue;                             // jalan desa
            if (Mathf.Abs(z - 19f) < 1f) continue;                                  // tembok
            Transform clump = Group("Rumput", g);
            clump.position = new Vector3(x, 0f, z);
            for (int i = 0; i < 3; i++)
                Prim(PrimitiveType.Cube, "Helai", new Vector3(Random.Range(-0.15f, 0.15f), 0.15f, Random.Range(-0.15f, 0.15f)),
                     new Vector3(0.05f, 0.3f, 0.05f), grass, clump, false,
                     new Vector3(Random.Range(-15f, 15f), Random.Range(0f, 180f), Random.Range(-15f, 15f)));
            made++;
        }
    }

    static void BuildBoundaries(Transform env)
    {
        Transform b = Group("Batas Map (tak terlihat)", env);
        Vector3[] pos = { new Vector3(0, 2.5f, 60), new Vector3(0, 2.5f, -60), new Vector3(60, 2.5f, 0), new Vector3(-60, 2.5f, 0) };
        Vector3[] size = { new Vector3(120, 5, 1), new Vector3(120, 5, 1), new Vector3(1, 5, 120), new Vector3(1, 5, 120) };
        for (int i = 0; i < 4; i++)
        {
            GameObject wall = Prim(PrimitiveType.Cube, "Batas", pos[i], size[i], null, b);
            Object.DestroyImmediate(wall.GetComponent<MeshRenderer>());
        }
    }

    static void BuildFoodBowl(Transform parent, Vector3 pos)
    {
        GameObject root = new GameObject("Tempat Makan Kucing");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        Prim(PrimitiveType.Cylinder, "Mangkuk", new Vector3(0f, 0.08f, 0f), new Vector3(0.7f, 0.08f, 0.7f),
             Mat("Bowl", new Color(0.9f, 0.3f, 0.35f)), root.transform);
        GameObject food = Prim(PrimitiveType.Sphere, "Makanan", new Vector3(0f, 0.18f, 0f), new Vector3(0.5f, 0.12f, 0.5f),
             Mat("CatFood", new Color(0.6f, 0.4f, 0.25f)), root.transform, false);
        FoodBowl bowl = root.AddComponent<FoodBowl>();
        bowl.foodVisual = food;
    }

    // ---------------------------------------------------------------------
    // Ikan & Koin
    // ---------------------------------------------------------------------
    static void BuildCollectibles(Transform items)
    {
        Vector3[] fish =
        {
            new Vector3(-6,0,-10), new Vector3(6,0,-20), new Vector3(-7,0,-20), new Vector3(7,0,-9),     // halaman
            new Vector3(-24,0.2f,-12), new Vector3(-28,0.2f,-6), new Vector3(-20,0,-2),                  // taman
            new Vector3(22,0.2f,-16), new Vector3(30,2.54f,-4.3f), new Vector3(25,2f,-1),                // area bermain
            new Vector3(-6,0,28), new Vector3(6,0,34), new Vector3(-20,0,40), new Vector3(20,0,40),      // desa
            new Vector3(0,0,48), new Vector3(-10,0,53),
        };
        foreach (Vector3 p in fish) Fish(items, p);

        Vector3[] coins =
        {
            new Vector3(-4,0,-8), new Vector3(-2,0,-8), new Vector3(2,0,-8), new Vector3(4,0,-8), new Vector3(-8,0,-14), new Vector3(8,0,-14),
            new Vector3(-20,0,10), new Vector3(-12,0,10), new Vector3(-4,0,10), new Vector3(4,0,10), new Vector3(12,0,10), new Vector3(20,0,10),
            new Vector3(20,0.5f,-5), new Vector3(22.5f,1.2f,-3), new Vector3(24.3f,2f,-1.5f), new Vector3(30,0.6f,-9.4f),
            new Vector3(30,1.6f,-7.2f), new Vector3(24,0.2f,-14), new Vector3(26,0.2f,-14), new Vector3(25,0.2f,-16.5f),
            new Vector3(-22,0,-1), new Vector3(-26,0,-1), new Vector3(-31,0,-10), new Vector3(-18,0,-16),
            new Vector3(-4,0,24), new Vector3(4,0,24), new Vector3(-4,0,32), new Vector3(4,0,40),
            new Vector3(-4,0,44), new Vector3(4,0,50), new Vector3(-25,0,48), new Vector3(25,0,48),
        };
        foreach (Vector3 p in coins) Coin(items, p);
    }

    static void Fish(Transform parent, Vector3 groundPos)
    {
        GameObject root = new GameObject("Ikan");
        root.transform.SetParent(parent, false);
        root.transform.position = groundPos + Vector3.up * 0.5f;
        SphereCollider col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.5f;
        Material fishMat = Mat("Fish", new Color(0.45f, 0.75f, 1f));
        Prim(PrimitiveType.Sphere, "Badan Ikan", Vector3.zero, new Vector3(0.18f, 0.28f, 0.55f), fishMat, root.transform, false);
        Prim(PrimitiveType.Cube, "Ekor Ikan", new Vector3(0f, 0f, -0.32f), new Vector3(0.04f, 0.22f, 0.18f), fishMat, root.transform, false, new Vector3(45f, 0f, 0f));
        root.AddComponent<FishCollectible>();
    }

    static void Coin(Transform parent, Vector3 groundPos)
    {
        GameObject root = new GameObject("Koin");
        root.transform.SetParent(parent, false);
        root.transform.position = groundPos + Vector3.up * 0.6f;
        SphereCollider col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.4f;
        Prim(PrimitiveType.Cylinder, "Visual Koin", Vector3.zero, new Vector3(0.45f, 0.03f, 0.45f),
             Mat("Coin", new Color(1f, 0.82f, 0.1f)), root.transform, false, new Vector3(90f, 0f, 0f));
        root.AddComponent<CoinCollectible>();
    }

    // ---------------------------------------------------------------------
    // Kucing placeholder (bisa diganti model 3D asli nanti)
    // ---------------------------------------------------------------------
    static GameObject BuildCat(Vector3 position)
    {
        GameObject root = new GameObject("Cat");
        root.tag = "Player";
        root.transform.position = position;

        CharacterController cc = root.AddComponent<CharacterController>();
        cc.center = new Vector3(0f, 0.35f, 0f);
        cc.height = 0.7f;
        cc.radius = 0.3f;
        cc.stepOffset = 0.3f;
        cc.slopeLimit = 50f;
        cc.skinWidth = 0.03f;

        root.AddComponent<CatHealth>();
        root.AddComponent<CatEnergy>();
        root.AddComponent<CatController>();
        CatAnimation anim = root.AddComponent<CatAnimation>();

        Transform model = new GameObject("CatModel").transform;
        model.SetParent(root.transform, false);

        Material fur = Mat("Cat_Fur", Orange);
        Material white = Mat("Cat_White", new Color(1f, 0.97f, 0.92f));
        Material black = Mat("Cat_Black", new Color(0.08f, 0.08f, 0.08f));
        Material pink = Mat("Cat_Pink", new Color(1f, 0.55f, 0.65f));

        Prim(PrimitiveType.Capsule, "Badan", new Vector3(0f, 0.35f, 0f), new Vector3(0.45f, 0.35f, 0.45f), fur, model, false, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Sphere, "Kepala", new Vector3(0f, 0.6f, 0.35f), Vector3.one * 0.38f, fur, model, false);
        Prim(PrimitiveType.Cube, "Telinga Kiri", new Vector3(-0.1f, 0.78f, 0.35f), new Vector3(0.1f, 0.1f, 0.04f), fur, model, false, new Vector3(0f, 0f, 45f));
        Prim(PrimitiveType.Cube, "Telinga Kanan", new Vector3(0.1f, 0.78f, 0.35f), new Vector3(0.1f, 0.1f, 0.04f), fur, model, false, new Vector3(0f, 0f, 45f));
        Prim(PrimitiveType.Sphere, "Moncong", new Vector3(0f, 0.55f, 0.49f), new Vector3(0.16f, 0.1f, 0.1f), white, model, false);
        Prim(PrimitiveType.Sphere, "Mata Kiri", new Vector3(-0.07f, 0.64f, 0.52f), Vector3.one * 0.06f, black, model, false);
        Prim(PrimitiveType.Sphere, "Mata Kanan", new Vector3(0.07f, 0.64f, 0.52f), Vector3.one * 0.06f, black, model, false);
        Prim(PrimitiveType.Sphere, "Hidung", new Vector3(0f, 0.58f, 0.545f), Vector3.one * 0.04f, pink, model, false);
        Prim(PrimitiveType.Cylinder, "Kaki DKi", new Vector3(-0.12f, 0.12f, 0.2f), new Vector3(0.1f, 0.12f, 0.1f), white, model, false);
        Prim(PrimitiveType.Cylinder, "Kaki DKa", new Vector3(0.12f, 0.12f, 0.2f), new Vector3(0.1f, 0.12f, 0.1f), white, model, false);
        Prim(PrimitiveType.Cylinder, "Kaki BKi", new Vector3(-0.12f, 0.12f, -0.2f), new Vector3(0.1f, 0.12f, 0.1f), fur, model, false);
        Prim(PrimitiveType.Cylinder, "Kaki BKa", new Vector3(0.12f, 0.12f, -0.2f), new Vector3(0.1f, 0.12f, 0.1f), fur, model, false);
        Prim(PrimitiveType.Cylinder, "Ekor", new Vector3(0f, 0.58f, -0.45f), new Vector3(0.06f, 0.22f, 0.06f), fur, model, false, new Vector3(-35f, 0f, 0f));

        anim.proceduralModel = model;
        return root;
    }

    // =====================================================================
    // UI GAME (HUD, Pause, Game Over, Victory)
    // =====================================================================
    static void BuildGameUI()
    {
        GameObject canvasGO = CreateCanvas();
        Transform c = canvasGO.transform;
        UIManager ui = canvasGO.AddComponent<UIManager>();
        PauseMenu pause = canvasGO.AddComponent<PauseMenu>();

        // HUD
        RectTransform hud = UIObj("HUD", c);
        Stretch(hud, 0f);
        ui.hudPanel = hud.gameObject;

        Image status = Panel(hud, "Status", new Vector2(0, 1), new Vector2(20, -20), new Vector2(410, 175), new Color(0, 0, 0, 0.4f));
        Txt(status.transform, "Label HP", "HP", 22, new Vector2(0, 1), new Vector2(15, -12), new Vector2(60, 30), TextAlignmentOptions.Left);
        ui.healthBar = Bar(status.transform, "Health Bar", new Color(0.9f, 0.25f, 0.3f), new Vector2(0, 1), new Vector2(80, -12), new Vector2(310, 30), false);
        ui.healthText = StretchTxt(ui.healthBar.transform, "Health Text", "100 / 100", 20);
        Txt(status.transform, "Label EN", "EN", 22, new Vector2(0, 1), new Vector2(15, -52), new Vector2(60, 30), TextAlignmentOptions.Left);
        ui.energyBar = Bar(status.transform, "Energy Bar", new Color(0.3f, 0.75f, 1f), new Vector2(0, 1), new Vector2(80, -52), new Vector2(310, 30), false);
        ui.energyText = StretchTxt(ui.energyBar.transform, "Energy Text", "100 / 100", 20);
        Txt(status.transform, "Label XP", "XP", 22, new Vector2(0, 1), new Vector2(15, -92), new Vector2(60, 30), TextAlignmentOptions.Left);
        ui.xpBar = Bar(status.transform, "XP Bar", new Color(0.55f, 0.9f, 0.35f), new Vector2(0, 1), new Vector2(80, -97), new Vector2(310, 20), false);
        ui.levelText = Txt(status.transform, "Level Text", "Level 1", 24, new Vector2(0, 1), new Vector2(15, -128), new Vector2(380, 35), TextAlignmentOptions.Left);

        Image counter = Panel(hud, "Counter", new Vector2(1, 1), new Vector2(-20, -20), new Vector2(260, 100), new Color(0, 0, 0, 0.4f));
        ui.coinText = Txt(counter.transform, "Coin Text", "Koin: 0", 30, new Vector2(0, 1), new Vector2(20, -8), new Vector2(230, 42), TextAlignmentOptions.Left);
        ui.coinText.color = new Color(1f, 0.85f, 0.2f);
        ui.fishText = Txt(counter.transform, "Fish Text", "Ikan: 0", 30, new Vector2(0, 1), new Vector2(20, -52), new Vector2(230, 42), TextAlignmentOptions.Left);
        ui.fishText.color = new Color(0.55f, 0.85f, 1f);

        Image mission = Panel(hud, "Mission Tracker", new Vector2(1, 1), new Vector2(-20, -135), new Vector2(430, 180), new Color(0, 0, 0, 0.4f));
        TextMeshProUGUI header = Txt(mission.transform, "Header", "MISI", 20, new Vector2(0, 1), new Vector2(15, -10), new Vector2(400, 28), TextAlignmentOptions.Left);
        header.color = new Color(1f, 0.85f, 0.3f);
        ui.missionTitleText = Txt(mission.transform, "Mission Title", "-", 26, new Vector2(0, 1), new Vector2(15, -38), new Vector2(400, 35), TextAlignmentOptions.Left);
        ui.missionTitleText.fontStyle = FontStyles.Bold;
        ui.missionDescText = Txt(mission.transform, "Mission Desc", "-", 19, new Vector2(0, 1), new Vector2(15, -76), new Vector2(400, 62), TextAlignmentOptions.TopLeft);
        ui.missionProgressText = Txt(mission.transform, "Mission Progress", "-", 22, new Vector2(0, 1), new Vector2(15, -140), new Vector2(400, 30), TextAlignmentOptions.Left);

        Image prompt = Panel(hud, "Prompt Panel", new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(600, 60), new Color(0, 0, 0, 0.6f));
        ui.promptPanel = prompt.gameObject;
        ui.promptText = StretchTxt(prompt.transform, "Prompt Text", "", 26);

        ui.notificationText = Txt(hud, "Notification", "", 40, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 60), TextAlignmentOptions.Center);
        ui.notificationText.color = new Color(1f, 0.9f, 0.3f);
        ui.notificationText.fontStyle = FontStyles.Bold;

        Txt(hud, "Controls Hint", "WASD: Gerak | Shift: Lari | Space: Lompat | E: Makan | C: Duduk | Z: Tidur | Mouse: Kamera | ESC: Pause",
            18, new Vector2(0, 0), new Vector2(20, 15), new Vector2(1400, 30), TextAlignmentOptions.Left);

        // Pause
        GameObject pausePanel = Overlay(c, "Pause Panel", "PAUSE", Color.white);
        MakeButton(pausePanel.transform, "Lanjutkan", new Vector2(0, 60), pause.ResumeGame);
        MakeButton(pausePanel.transform, "Ulangi", new Vector2(0, -15), pause.RestartGame);
        MakeButton(pausePanel.transform, "Menu Utama", new Vector2(0, -90), pause.GoToMainMenu);
        MakeButton(pausePanel.transform, "Keluar", new Vector2(0, -165), pause.QuitGame);
        pause.pausePanel = pausePanel;
        pausePanel.SetActive(false);

        // Game Over
        GameObject over = Overlay(c, "Game Over Panel", "GAME OVER", new Color(1f, 0.35f, 0.35f));
        ui.gameOverStatsText = Txt(over.transform, "Stats", "", 30, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(600, 180), TextAlignmentOptions.Center);
        MakeButton(over.transform, "Coba Lagi", new Vector2(0, -90), ui.OnRestartButton);
        MakeButton(over.transform, "Menu Utama", new Vector2(0, -165), ui.OnMainMenuButton);
        ui.gameOverPanel = over;
        over.SetActive(false);

        // Victory
        GameObject win = Overlay(c, "Victory Panel", "KAMU MENANG!", new Color(1f, 0.85f, 0.3f));
        ui.victoryStatsText = Txt(win.transform, "Stats", "", 30, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(600, 180), TextAlignmentOptions.Center);
        MakeButton(win.transform, "Main Lagi", new Vector2(0, -90), ui.OnRestartButton);
        MakeButton(win.transform, "Menu Utama", new Vector2(0, -165), ui.OnMainMenuButton);
        ui.victoryPanel = win;
        win.SetActive(false);
    }

    // =====================================================================
    // SCENE MAIN MENU
    // =====================================================================
    static void CreateMainMenuScene()
    {
        EnsureFolder(SceneFolder);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        Camera cam = Object.FindFirstObjectByType<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.8f, 1f);

        GameObject canvasGO = CreateCanvas();
        Transform c = canvasGO.transform;
        MainMenu menu = canvasGO.AddComponent<MainMenu>();

        RectTransform bg = UIObj("Background", c);
        Stretch(bg, 0f);
        bg.gameObject.AddComponent<Image>().color = new Color(0.55f, 0.8f, 1f);

        TextMeshProUGUI title = Txt(c, "Title", "CAT ADVENTURE 3D", 96, new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(1400, 130), TextAlignmentOptions.Center);
        title.fontStyle = FontStyles.Bold;
        title.color = new Color(1f, 0.55f, 0.15f);
        Txt(c, "Subtitle", "Petualangan kucing lucu di rumah, taman, dan desa", 32, new Vector2(0.5f, 0.5f), new Vector2(0, 210), new Vector2(1400, 50), TextAlignmentOptions.Center).color = new Color(0.15f, 0.25f, 0.4f);

        // Panel utama
        RectTransform main = UIObj("Main Panel", c);
        Stretch(main, 0f);
        MakeButton(main, "Play", new Vector2(0, 40), menu.PlayGame);
        MakeButton(main, "Settings", new Vector2(0, -40), menu.OpenSettings);
        MakeButton(main, "Exit", new Vector2(0, -120), menu.ExitGame);
        menu.mainPanel = main.gameObject;

        // Panel settings
        Image settings = Panel(c, "Settings Panel", new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(760, 520), new Color(0, 0, 0, 0.7f));
        Txt(settings.transform, "Judul", "PENGATURAN", 44, new Vector2(0.5f, 0.5f), new Vector2(0, 205), new Vector2(600, 60), TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        Txt(settings.transform, "Label Volume", "Volume", 28, new Vector2(0.5f, 0.5f), new Vector2(-170, 115), new Vector2(300, 40), TextAlignmentOptions.Right);
        menu.volumeSlider = Bar(settings.transform, "Volume Slider", Orange, new Vector2(0.5f, 0.5f), new Vector2(150, 115), new Vector2(300, 30), true);

        Txt(settings.transform, "Label Sensitivitas", "Sensitivitas Mouse", 28, new Vector2(0.5f, 0.5f), new Vector2(-170, 45), new Vector2(300, 40), TextAlignmentOptions.Right);
        menu.sensitivitySlider = Bar(settings.transform, "Sensitivity Slider", Orange, new Vector2(0.5f, 0.5f), new Vector2(150, 45), new Vector2(300, 30), true);

        Txt(settings.transform, "Label Kualitas", "Kualitas Grafis", 28, new Vector2(0.5f, 0.5f), new Vector2(-170, -25), new Vector2(300, 40), TextAlignmentOptions.Right);
        GameObject dropdown = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
        dropdown.name = "Quality Dropdown";
        RectTransform ddRt = dropdown.GetComponent<RectTransform>();
        ddRt.SetParent(settings.transform, false);
        ddRt.anchorMin = ddRt.anchorMax = ddRt.pivot = new Vector2(0.5f, 0.5f);
        ddRt.anchoredPosition = new Vector2(150, -25);
        ddRt.sizeDelta = new Vector2(300, 45);
        menu.qualityDropdown = dropdown.GetComponent<TMP_Dropdown>();

        Txt(settings.transform, "Label Fullscreen", "Layar Penuh", 28, new Vector2(0.5f, 0.5f), new Vector2(-170, -95), new Vector2(300, 40), TextAlignmentOptions.Right);
        menu.fullscreenToggle = MakeToggle(settings.transform, "Fullscreen Toggle", new Vector2(20, -95));

        MakeButton(settings.transform, "Kembali", new Vector2(0, -185), menu.CloseSettings);
        menu.settingsPanel = settings.gameObject;
        settings.gameObject.SetActive(false);

        Txt(c, "Credit", "Dibuat dengan Unity + C#", 20, new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(800, 30), TextAlignmentOptions.Center).color = new Color(0.15f, 0.25f, 0.4f);

        EditorSceneManager.SaveScene(scene, MenuScenePath);
    }

    // =====================================================================
    // HELPER
    // =====================================================================
    static void RegisterScenesInBuildSettings()
    {
        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
        if (File.Exists(MenuScenePath)) list.Add(new EditorBuildSettingsScene(MenuScenePath, true));
        if (File.Exists(GameScenePath)) list.Add(new EditorBuildSettingsScene(GameScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Material Mat(string name, Color color)
    {
        string path = $"{MatFolder}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform Group(string name, Transform parent)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static GameObject Prim(PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat,
                           Transform parent, bool keepCollider = true, Vector3? euler = null)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        if (mat != null) g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    // ---------- UI Helper ----------
    static GameObject CreateCanvas()
    {
        GameObject go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        return go;
    }

    static RectTransform UIObj(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    static void Stretch(RectTransform rt, float padding)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        RectTransform rt = UIObj(name, parent);
        Place(rt, anchor, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static TextMeshProUGUI Txt(Transform parent, string name, string text, float fontSize, Vector2 anchor,
                               Vector2 pos, Vector2 size, TextAlignmentOptions align)
    {
        RectTransform rt = UIObj(name, parent);
        Place(rt, anchor, pos, size);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    static TextMeshProUGUI StretchTxt(Transform parent, string name, string text, float fontSize)
    {
        RectTransform rt = UIObj(name, parent);
        Stretch(rt, 0f);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    static Slider Bar(Transform parent, string name, Color fillColor, Vector2 anchor, Vector2 pos, Vector2 size, bool interactive)
    {
        RectTransform root = UIObj(name, parent);
        Place(root, anchor, pos, size);
        Image bg = root.gameObject.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.55f);

        RectTransform area = UIObj("Fill Area", root);
        Stretch(area, 3f);
        RectTransform fill = UIObj("Fill", area);
        Stretch(fill, 0f);
        Image fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;

        Slider s = root.gameObject.AddComponent<Slider>();
        s.fillRect = fill;
        s.targetGraphic = bg;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f;
        s.maxValue = 100f;
        s.value = 100f;
        s.interactable = interactive;
        s.transition = Selectable.Transition.None;
        s.navigation = new Navigation { mode = Navigation.Mode.None };
        return s;
    }

    static Button MakeButton(Transform parent, string label, Vector2 pos, UnityAction action)
    {
        RectTransform rt = UIObj(label + " Button", parent);
        Place(rt, new Vector2(0.5f, 0.5f), pos, new Vector2(340, 62));
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = Orange;
        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        TextMeshProUGUI t = StretchTxt(rt, "Label", label, 30);
        t.fontStyle = FontStyles.Bold;
        if (action != null) UnityEventTools.AddPersistentListener(btn.onClick, action);
        return btn;
    }

    static Toggle MakeToggle(Transform parent, string name, Vector2 pos)
    {
        RectTransform rt = UIObj(name, parent);
        Place(rt, new Vector2(0.5f, 0.5f), pos, new Vector2(44, 44));
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.color = Color.white;
        RectTransform check = UIObj("Checkmark", rt);
        Stretch(check, 7f);
        Image checkImg = check.gameObject.AddComponent<Image>();
        checkImg.color = new Color(0.3f, 0.75f, 0.3f);
        Toggle tg = rt.gameObject.AddComponent<Toggle>();
        tg.targetGraphic = bg;
        tg.graphic = checkImg;
        tg.isOn = true;
        return tg;
    }

    static GameObject Overlay(Transform parent, string name, string title, Color titleColor)
    {
        RectTransform rt = UIObj(name, parent);
        Stretch(rt, 0f);
        rt.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
        TextMeshProUGUI t = Txt(rt, "Title", title, 80, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(1200, 110), TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        t.color = titleColor;
        return rt.gameObject;
    }
}

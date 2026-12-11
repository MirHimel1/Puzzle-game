// Puzzle Level Builder
// Menu: Tools > Puzzle Level Builder > Build All Levels
// - Backs up the original scenes and prefabs to Assets/_Backup_Original (first run only)
// - Swaps in new meshes + textured materials on the wall, post, rotating blade, spike and end-gate prefabs
//   (same method as the tutorial: model under the "Cube" child, Cube's Mesh Renderer turned off, no collider on the model)
// - Builds 3 levels (Scene_1, Scene_1 1, Scene_1 2) that get bigger and harder, and a "You Win" scene (New Scene)
// - Sets the scene order in Build Profiles
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class PuzzleLevelBuilder
{
    const string Root = "Assets/LevelDesign";
    const string ModelDir = Root + "/Models";
    const string TexDir = Root + "/Textures";
    const string MatDir = Root + "/Materials";
    const string BackupDir = "Assets/_Backup_Original";

    const string LongWallPrefab = "Assets/Prefab/Wall/Walls/Long Wall.prefab";
    const string PostPrefab = "Assets/Prefab/Wall/Walls/Single Wall.prefab";
    const string RotatePrefab = "Assets/Prefab/Rotate.prefab";
    const string NeonPrefab = "Assets/Prefab/Neon Wall.prefab";
    const string SpikesPrefab = "Assets/Prefab/Spikes.prefab";
    const string EndPrefab = "Assets/Prefab/End Point.prefab";
    const string PlayerPrefab = "Assets/Prefab/Player.prefab";
    const string PrefabDir = Root + "/Prefabs";
    const string HunterPrefab = PrefabDir + "/Hunter.prefab";
    const string BulletPrefab = PrefabDir + "/Bullet.prefab";

    // Scenes are taken from Build Profiles (first 3 = levels, 4th = win screen), so renaming scenes is fine.
    static string[] LevelScenes = { "Assets/Scenes/Scene_1.unity", "Assets/Scenes/Scene_2.unity", "Assets/Scenes/Scene_3.unity" };
    static string WinScene = "Assets/Scenes/Win.unity";

    static void ReadScenesFromBuildSettings()
    {
        var list = new List<string>();
        foreach (var s in EditorBuildSettings.scenes)
            if (s.enabled && File.Exists(s.path)) list.Add(s.path);
        if (list.Count >= 4)
        {
            LevelScenes = new[] { list[0], list[1], list[2] };
            WinScene = list[3];
        }
    }

    // ---------------------------------------------------------------- menu

    [MenuItem("Tools/Puzzle Level Builder/Build All Levels")]
    public static void BuildAll()
    {
        EditorSceneManager.SaveOpenScenes();
        ReadScenesFromBuildSettings();
        Backup();
        CreateMaterials();
        UpdatePrefabs();

        var levels = new[] { Level1(), Level2(), Level3() };
        for (int i = 0; i < levels.Length; i++)
            BuildLevel(LevelScenes[i], levels[i], levels.Length);

        BuildWinScene();
        SetBuildOrder();

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(LevelScenes[0], OpenSceneMode.Single);
        Debug.Log("[PuzzleLevelBuilder] Done: 3 levels + You Win scene built.");
    }

    [MenuItem("Tools/Puzzle Level Builder/Only Update Meshes And Textures")]
    public static void OnlyMeshes()
    {
        EditorSceneManager.SaveOpenScenes();
        ReadScenesFromBuildSettings();
        Backup();
        CreateMaterials();
        UpdatePrefabs();
        AssetDatabase.SaveAssets();
        Debug.Log("[PuzzleLevelBuilder] Meshes and textures updated.");
    }

    // ---------------------------------------------------------------- backup

    static void Backup()
    {
        if (!AssetDatabase.IsValidFolder(BackupDir)) AssetDatabase.CreateFolder("Assets", "_Backup_Original");
        var paths = new List<string>(LevelScenes) { WinScene, LongWallPrefab, PostPrefab, RotatePrefab, NeonPrefab, SpikesPrefab, EndPrefab, PlayerPrefab };
        foreach (var p in paths)
        {
            string dst = BackupDir + "/" + Path.GetFileName(p);
            if (!File.Exists(p) || File.Exists(dst)) continue;
            AssetDatabase.CopyAsset(p, dst);
        }
        AssetDatabase.Refresh();
    }

    // ---------------------------------------------------------------- materials

    static Material mWall, mPost, mSaw, mSpike, mFrame, mPortal;
    static Material mHero, mWhite, mBlack, mHunter, mHunterEyes, mBullet, mTrail;

    static void CreateMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
        mWall = MakeMat("LD_Wall", "LD_StoneBrick", Color.white, 0.15f, 0f);
        mPost = MakeMat("LD_Post", "LD_DarkStone", Color.white, 0.25f, 0f);
        mSaw = MakeMat("LD_SawBlade", "LD_SawBlade", Color.white, 0.75f, 0.9f);
        mSpike = MakeMat("LD_Spikes", "LD_SteelSpike", new Color(1f, 0.92f, 0.55f), 0.7f, 0.9f);
        mFrame = MakeMat("LD_GateFrame", "LD_DarkStone", Color.white, 0.3f, 0f);
        mPortal = MakeMat("LD_GatePortal", "LD_Portal", Color.white, 0.5f, 0f);
        mPortal.EnableKeyword("_EMISSION");
        mPortal.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mPortal.SetTexture("_EmissionMap", mPortal.mainTexture);
        mPortal.SetColor("_EmissionColor", new Color(0.6f, 1.6f, 1.2f));
        EditorUtility.SetDirty(mPortal);

        mHero = MakeMat("LD_HeroBody", null, new Color(1f, 0.55f, 0.15f), 0.55f, 0f);
        mWhite = MakeMat("LD_White", null, new Color(0.97f, 0.97f, 0.95f), 0.7f, 0f);
        mBlack = MakeMat("LD_Black", null, new Color(0.06f, 0.06f, 0.08f), 0.8f, 0f);
        mHunter = MakeMat("LD_HunterBody", "LD_DarkStone", new Color(0.75f, 0.45f, 1f), 0.4f, 0f);
        mHunterEyes = Glow(MakeMat("LD_HunterEyes", null, new Color(1f, 0.1f, 0.05f), 0.8f, 0f), new Color(3f, 0.25f, 0.1f));
        mBullet = Glow(MakeMat("LD_Bullet", null, new Color(1f, 0.9f, 0.3f), 0.8f, 0f), new Color(2.5f, 2f, 0.4f));

        string trailPath = MatDir + "/LD_BulletTrail.mat";
        mTrail = AssetDatabase.LoadAssetAtPath<Material>(trailPath);
        if (mTrail == null)
        {
            mTrail = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mTrail, trailPath);
        }
    }

    static Material Glow(Material m, Color c)
    {
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetColor("_EmissionColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MakeMat(string name, string tex, Color tint, float smooth, float metal)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.mainTexture = tex == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + tex + ".png");
        m.color = tint;
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material FloorMat(int level, float w, float d)
    {
        string path = MatDir + "/LD_Floor_L" + level + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/LD_FloorTiles.png");
        m.mainTextureScale = new Vector2(w / 5.5f, d / 5.5f);
        m.color = level == 1 ? new Color(0.85f, 0.95f, 1f) : level == 2 ? new Color(0.95f, 0.9f, 1f) : new Color(1f, 0.85f, 0.85f);
        m.SetFloat("_Glossiness", 0.35f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- prefabs (mesh swap)

    static void UpdatePrefabs()
    {
        SwapModel(LongWallPrefab, new[] { "LD_LongWall" }, new[] { mWall });
        SwapModel(PostPrefab, new[] { "LD_Post" }, new[] { mPost });
        SwapModel(RotatePrefab, new[] { "LD_SawBlade" }, new[] { mSaw });
        SwapModel(SpikesPrefab, new[] { "LD_SpikeRow" }, new[] { mSpike });
        SwapModel(EndPrefab, new[] { "LD_PortalFrame", "LD_PortalGlow" }, new[] { mFrame, mPortal });

        CreateBulletPrefab();
        CreateHunterPrefab();
        SwapModel(PlayerPrefab, new[] { "LD_HeroBody", "LD_HeroEyes", "LD_HeroPupils" }, new[] { mHero, mWhite, mBlack }, true);
        AddShooterToPlayer();
    }

    static void EnsurePrefabDir()
    {
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder(Root, "Prefabs");
    }

    static GameObject BuildModel(Transform parent, string[] models, Material[] mats, Vector3 boxSize, bool uniform)
    {
        var holder = new GameObject("Model");
        holder.transform.SetParent(parent, false);
        var inner = new GameObject("Fit");
        inner.transform.SetParent(holder.transform, false);
        for (int k = 0; k < models.Length; k++)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/" + models[k] + ".obj");
            if (asset == null) { Debug.LogWarning("[PuzzleLevelBuilder] Missing model " + models[k]); continue; }
            var inst = Object.Instantiate(asset);
            inst.name = models[k];
            inst.transform.SetParent(inner.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = mats[k];
        }
        Bounds b = LocalBounds(inner.transform);
        if (b.size.x > 0.0001f && b.size.y > 0.0001f && b.size.z > 0.0001f)
        {
            Vector3 s = new Vector3(boxSize.x / b.size.x, boxSize.y / b.size.y, boxSize.z / b.size.z);
            if (uniform) { float m = Mathf.Min(s.x, Mathf.Min(s.y, s.z)); s = new Vector3(m, m, m); }
            inner.transform.localScale = s;
            inner.transform.localPosition = -Vector3.Scale(b.center, s);
        }
        return holder;
    }

    static void CreateBulletPrefab()
    {
        EnsurePrefabDir();
        var root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        root.name = "Bullet";
        Object.DestroyImmediate(root.GetComponent<Collider>());
        root.transform.localScale = Vector3.one * 0.32f;
        root.GetComponent<MeshRenderer>().sharedMaterial = mBullet;
        root.AddComponent<Bullet>();
        var trail = root.AddComponent<TrailRenderer>();
        trail.time = 0.18f;
        trail.startWidth = 0.28f;
        trail.endWidth = 0f;
        trail.sharedMaterial = mTrail;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.3f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
        PrefabUtility.SaveAsPrefabAsset(root, BulletPrefab);
        Object.DestroyImmediate(root);
    }

    static void CreateHunterPrefab()
    {
        EnsurePrefabDir();
        var root = new GameObject("Hunter");
        var sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 0.6f;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        root.AddComponent<Hunter>();
        BuildModel(root.transform, new[] { "LD_HunterBody", "LD_HunterEyes", "LD_HunterTeeth" }, new[] { mHunter, mHunterEyes, mWhite }, new Vector3(1.5f, 1.5f, 1.5f), true);
        PrefabUtility.SaveAsPrefabAsset(root, HunterPrefab);
        Object.DestroyImmediate(root);
    }

    static void AddShooterToPlayer()
    {
        var root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
        try
        {
            var shooter = root.GetComponent<PlayerShooter>();
            if (shooter == null) shooter = root.AddComponent<PlayerShooter>();
            shooter.bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BulletPrefab);
            shooter.visual = root.transform.Find("Cube");
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void SwapModel(string prefabPath, string[] models, Material[] mats, bool uniform = false)
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            Transform cube = root.transform.Find("Cube");
            if (cube == null) { Debug.LogWarning("[PuzzleLevelBuilder] No 'Cube' child in " + prefabPath); return; }

            // remove the old model(s) under Cube
            for (int i = cube.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(cube.GetChild(i).gameObject);

            // turn off the Cube's own mesh renderer (tutorial step)
            var cubeRenderer = cube.GetComponent<MeshRenderer>();
            if (cubeRenderer != null) cubeRenderer.enabled = false;

            BuildModel(cube, models, mats, Vector3.one, uniform);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Bounds LocalBounds(Transform space)
    {
        bool has = false;
        Bounds result = new Bounds();
        foreach (var mf in space.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Matrix4x4 m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            Bounds mb = mf.sharedMesh.bounds;
            Vector3 c = mb.center, e = mb.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                p = m.MultiplyPoint3x4(p);
                if (!has) { result = new Bounds(p, Vector3.zero); has = true; }
                else result.Encapsulate(p);
            }
        }
        return result;
    }

    // ---------------------------------------------------------------- level data

    class Piece
    {
        public string kind; public float x, z, rotY;
        public int dir; public float dist, speed, rotSpeed;
    }

    class LevelData
    {
        public int number;
        public float width, depth;
        public Vector3 start, end;
        public float timeLimit;
        public int gw, gh;
        public float x0, z0;
        public string hBits, vBits;
        public List<Piece> pieces = new List<Piece>();
    }

    static void L(LevelData d, string kind, float x, float z, float rotY, int dir = 0, float dist = 0, float speed = 0, float rotSpeed = 0)
    {
        d.pieces.Add(new Piece { kind = kind, x = x, z = z, rotY = rotY, dir = dir, dist = dist, speed = speed, rotSpeed = rotSpeed });
    }

        static LevelData Level1()
        {
            var d = new LevelData { number = 1, width = 27.500f, depth = 22.000f, start = new Vector3(-11.000f, 1.14f, -8.250f), end = new Vector3(11.000f, 1.03f, 8.250f), timeLimit = 70, gw = 5, gh = 4, x0 = -13.750f, z0 = -11.000f, hBits = "1111100010001000110011111", vBits = "110001111011110011100011" };
            L(d,"W",-11.000f,-11.000f,0);
            L(d,"W",-11.000f,11.000f,0);
            L(d,"W",-5.500f,-11.000f,0);
            L(d,"W",-5.500f,5.500f,0);
            L(d,"W",-5.500f,11.000f,0);
            L(d,"W",0.000f,-11.000f,0);
            L(d,"W",0.000f,0.000f,0);
            L(d,"W",0.000f,5.500f,0);
            L(d,"W",0.000f,11.000f,0);
            L(d,"W",5.500f,-11.000f,0);
            L(d,"W",5.500f,-5.500f,0);
            L(d,"W",5.500f,11.000f,0);
            L(d,"W",11.000f,-11.000f,0);
            L(d,"W",11.000f,11.000f,0);
            L(d,"W",-13.750f,-8.250f,-90);
            L(d,"W",-13.750f,-2.750f,-90);
            L(d,"W",-13.750f,2.750f,-90);
            L(d,"W",-13.750f,8.250f,-90);
            L(d,"W",-8.250f,-8.250f,-90);
            L(d,"W",-8.250f,-2.750f,-90);
            L(d,"W",-8.250f,2.750f,-90);
            L(d,"W",-2.750f,-2.750f,-90);
            L(d,"W",8.250f,-2.750f,-90);
            L(d,"W",8.250f,2.750f,-90);
            L(d,"W",8.250f,8.250f,-90);
            L(d,"W",13.750f,-8.250f,-90);
            L(d,"W",13.750f,-2.750f,-90);
            L(d,"W",13.750f,2.750f,-90);
            L(d,"W",13.750f,8.250f,-90);
            L(d,"P",-13.750f,-11.000f,0);
            L(d,"P",-13.750f,-5.500f,0);
            L(d,"P",-13.750f,0.000f,0);
            L(d,"P",-13.750f,5.500f,0);
            L(d,"P",-13.750f,11.000f,0);
            L(d,"P",-8.250f,-11.000f,0);
            L(d,"P",-8.250f,-5.500f,0);
            L(d,"P",-8.250f,0.000f,0);
            L(d,"P",-8.250f,5.500f,0);
            L(d,"P",-8.250f,11.000f,0);
            L(d,"P",-2.750f,-11.000f,0);
            L(d,"P",-2.750f,-5.500f,0);
            L(d,"P",-2.750f,0.000f,0);
            L(d,"P",-2.750f,5.500f,0);
            L(d,"P",-2.750f,11.000f,0);
            L(d,"P",2.750f,-11.000f,0);
            L(d,"P",2.750f,-5.500f,0);
            L(d,"P",2.750f,0.000f,0);
            L(d,"P",2.750f,5.500f,0);
            L(d,"P",2.750f,11.000f,0);
            L(d,"P",8.250f,-11.000f,0);
            L(d,"P",8.250f,-5.500f,0);
            L(d,"P",8.250f,0.000f,0);
            L(d,"P",8.250f,5.500f,0);
            L(d,"P",8.250f,11.000f,0);
            L(d,"P",13.750f,-11.000f,0);
            L(d,"P",13.750f,-5.500f,0);
            L(d,"P",13.750f,0.000f,0);
            L(d,"P",13.750f,5.500f,0);
            L(d,"P",13.750f,11.000f,0);
            L(d,"R",-11.000f,2.750f,0,0,1.500f,2.000f,180.000f);
            L(d,"N",5.500f,5.500f,90);
            L(d,"S",0.000f,-5.500f,0,0,0,2.000f);
            L(d,"R",5.500f,-8.250f,0,1,1.500f,2.000f,180.000f);
            L(d,"H",11.000f,2.750f,0,0,3.000f,2.000f);
            return d;
        }

        static LevelData Level2()
        {
            var d = new LevelData { number = 2, width = 38.500f, depth = 27.500f, start = new Vector3(-16.500f, 1.14f, -11.000f), end = new Vector3(16.500f, 1.03f, 11.000f), timeLimit = 90, gw = 7, gh = 5, x0 = -19.250f, z0 = -13.750f, hBits = "111111110010000001110000110010101001111111", vBits = "1010010111110011101000111010011110000011" };
            L(d,"W",-16.500f,-13.750f,0);
            L(d,"W",-16.500f,-8.250f,0);
            L(d,"W",-16.500f,8.250f,0);
            L(d,"W",-16.500f,13.750f,0);
            L(d,"W",-11.000f,-13.750f,0);
            L(d,"W",-11.000f,13.750f,0);
            L(d,"W",-5.500f,-13.750f,0);
            L(d,"W",-5.500f,8.250f,0);
            L(d,"W",-5.500f,13.750f,0);
            L(d,"W",0.000f,-13.750f,0);
            L(d,"W",0.000f,-8.250f,0);
            L(d,"W",0.000f,-2.750f,0);
            L(d,"W",0.000f,2.750f,0);
            L(d,"W",0.000f,13.750f,0);
            L(d,"W",5.500f,-13.750f,0);
            L(d,"W",5.500f,-2.750f,0);
            L(d,"W",5.500f,2.750f,0);
            L(d,"W",5.500f,8.250f,0);
            L(d,"W",5.500f,13.750f,0);
            L(d,"W",11.000f,-13.750f,0);
            L(d,"W",11.000f,-2.750f,0);
            L(d,"W",11.000f,13.750f,0);
            L(d,"W",16.500f,-13.750f,0);
            L(d,"W",16.500f,13.750f,0);
            L(d,"W",-19.250f,-11.000f,-90);
            L(d,"W",-19.250f,-5.500f,-90);
            L(d,"W",-19.250f,0.000f,-90);
            L(d,"W",-19.250f,5.500f,-90);
            L(d,"W",-19.250f,11.000f,-90);
            L(d,"W",-13.750f,-5.500f,-90);
            L(d,"W",-8.250f,-11.000f,-90);
            L(d,"W",-8.250f,-5.500f,-90);
            L(d,"W",-8.250f,0.000f,-90);
            L(d,"W",-8.250f,5.500f,-90);
            L(d,"W",-2.750f,-5.500f,-90);
            L(d,"W",8.250f,-11.000f,-90);
            L(d,"W",8.250f,5.500f,-90);
            L(d,"W",13.750f,-5.500f,-90);
            L(d,"W",13.750f,0.000f,-90);
            L(d,"W",13.750f,5.500f,-90);
            L(d,"W",13.750f,11.000f,-90);
            L(d,"W",19.250f,-11.000f,-90);
            L(d,"W",19.250f,-5.500f,-90);
            L(d,"W",19.250f,0.000f,-90);
            L(d,"W",19.250f,5.500f,-90);
            L(d,"W",19.250f,11.000f,-90);
            L(d,"P",-19.250f,-13.750f,0);
            L(d,"P",-19.250f,-8.250f,0);
            L(d,"P",-19.250f,-2.750f,0);
            L(d,"P",-19.250f,2.750f,0);
            L(d,"P",-19.250f,8.250f,0);
            L(d,"P",-19.250f,13.750f,0);
            L(d,"P",-13.750f,-13.750f,0);
            L(d,"P",-13.750f,-8.250f,0);
            L(d,"P",-13.750f,-2.750f,0);
            L(d,"P",-13.750f,2.750f,0);
            L(d,"P",-13.750f,8.250f,0);
            L(d,"P",-13.750f,13.750f,0);
            L(d,"P",-8.250f,-13.750f,0);
            L(d,"P",-8.250f,-8.250f,0);
            L(d,"P",-8.250f,-2.750f,0);
            L(d,"P",-8.250f,2.750f,0);
            L(d,"P",-8.250f,8.250f,0);
            L(d,"P",-8.250f,13.750f,0);
            L(d,"P",-2.750f,-13.750f,0);
            L(d,"P",-2.750f,-8.250f,0);
            L(d,"P",-2.750f,-2.750f,0);
            L(d,"P",-2.750f,2.750f,0);
            L(d,"P",-2.750f,8.250f,0);
            L(d,"P",-2.750f,13.750f,0);
            L(d,"P",2.750f,-13.750f,0);
            L(d,"P",2.750f,-8.250f,0);
            L(d,"P",2.750f,-2.750f,0);
            L(d,"P",2.750f,2.750f,0);
            L(d,"P",2.750f,8.250f,0);
            L(d,"P",2.750f,13.750f,0);
            L(d,"P",8.250f,-13.750f,0);
            L(d,"P",8.250f,-8.250f,0);
            L(d,"P",8.250f,-2.750f,0);
            L(d,"P",8.250f,2.750f,0);
            L(d,"P",8.250f,8.250f,0);
            L(d,"P",8.250f,13.750f,0);
            L(d,"P",13.750f,-13.750f,0);
            L(d,"P",13.750f,-8.250f,0);
            L(d,"P",13.750f,-2.750f,0);
            L(d,"P",13.750f,2.750f,0);
            L(d,"P",13.750f,8.250f,0);
            L(d,"P",13.750f,13.750f,0);
            L(d,"P",19.250f,-13.750f,0);
            L(d,"P",19.250f,-8.250f,0);
            L(d,"P",19.250f,-2.750f,0);
            L(d,"P",19.250f,2.750f,0);
            L(d,"P",19.250f,8.250f,0);
            L(d,"P",19.250f,13.750f,0);
            L(d,"R",-11.000f,-5.500f,0,0,1.500f,2.400f,216.000f);
            L(d,"N",-8.250f,11.000f,0);
            L(d,"S",-2.750f,5.500f,90,0,0,2.400f);
            L(d,"R",-5.500f,-5.500f,0,0,1.500f,2.400f,216.000f);
            L(d,"N",5.500f,-8.250f,90);
            L(d,"S",13.750f,-11.000f,90,0,0,2.400f);
            L(d,"R",16.500f,0.000f,0,0,1.500f,2.400f,216.000f);
            L(d,"H",16.500f,5.500f,0,0,2.000f,2.300f);
            return d;
        }

        static LevelData Level3()
        {
            var d = new LevelData { number = 3, width = 49.500f, depth = 33.000f, start = new Vector3(-22.000f, 1.14f, -13.750f), end = new Vector3(22.000f, 1.03f, 13.750f), timeLimit = 115, gw = 9, gh = 6, x0 = -24.750f, z0 = -16.500f, hBits = "111111111100000010000110001001001010011100000011100000111111111", vBits = "101010100111110110111110101101110011010110000011011000001011" };
            L(d,"W",-22.000f,-16.500f,0);
            L(d,"W",-22.000f,-11.000f,0);
            L(d,"W",-22.000f,16.500f,0);
            L(d,"W",-16.500f,-16.500f,0);
            L(d,"W",-16.500f,5.500f,0);
            L(d,"W",-16.500f,11.000f,0);
            L(d,"W",-16.500f,16.500f,0);
            L(d,"W",-11.000f,-16.500f,0);
            L(d,"W",-11.000f,0.000f,0);
            L(d,"W",-11.000f,5.500f,0);
            L(d,"W",-11.000f,11.000f,0);
            L(d,"W",-11.000f,16.500f,0);
            L(d,"W",-5.500f,-16.500f,0);
            L(d,"W",-5.500f,-5.500f,0);
            L(d,"W",-5.500f,5.500f,0);
            L(d,"W",-5.500f,11.000f,0);
            L(d,"W",-5.500f,16.500f,0);
            L(d,"W",0.000f,-16.500f,0);
            L(d,"W",0.000f,-5.500f,0);
            L(d,"W",0.000f,16.500f,0);
            L(d,"W",5.500f,-16.500f,0);
            L(d,"W",5.500f,0.000f,0);
            L(d,"W",5.500f,16.500f,0);
            L(d,"W",11.000f,-16.500f,0);
            L(d,"W",11.000f,16.500f,0);
            L(d,"W",16.500f,-16.500f,0);
            L(d,"W",16.500f,-11.000f,0);
            L(d,"W",16.500f,0.000f,0);
            L(d,"W",16.500f,16.500f,0);
            L(d,"W",22.000f,-16.500f,0);
            L(d,"W",22.000f,-5.500f,0);
            L(d,"W",22.000f,16.500f,0);
            L(d,"W",-24.750f,-13.750f,-90);
            L(d,"W",-24.750f,-8.250f,-90);
            L(d,"W",-24.750f,-2.750f,-90);
            L(d,"W",-24.750f,2.750f,-90);
            L(d,"W",-24.750f,8.250f,-90);
            L(d,"W",-24.750f,13.750f,-90);
            L(d,"W",-19.250f,-8.250f,-90);
            L(d,"W",-19.250f,-2.750f,-90);
            L(d,"W",-19.250f,2.750f,-90);
            L(d,"W",-13.750f,-13.750f,-90);
            L(d,"W",-13.750f,-8.250f,-90);
            L(d,"W",-13.750f,-2.750f,-90);
            L(d,"W",-8.250f,-8.250f,-90);
            L(d,"W",-2.750f,-13.750f,-90);
            L(d,"W",-2.750f,-2.750f,-90);
            L(d,"W",-2.750f,2.750f,-90);
            L(d,"W",2.750f,-8.250f,-90);
            L(d,"W",2.750f,2.750f,-90);
            L(d,"W",8.250f,-13.750f,-90);
            L(d,"W",8.250f,-8.250f,-90);
            L(d,"W",8.250f,-2.750f,-90);
            L(d,"W",8.250f,8.250f,-90);
            L(d,"W",8.250f,13.750f,-90);
            L(d,"W",13.750f,-2.750f,-90);
            L(d,"W",13.750f,2.750f,-90);
            L(d,"W",13.750f,8.250f,-90);
            L(d,"W",19.250f,-8.250f,-90);
            L(d,"W",19.250f,13.750f,-90);
            L(d,"W",24.750f,-13.750f,-90);
            L(d,"W",24.750f,-8.250f,-90);
            L(d,"W",24.750f,-2.750f,-90);
            L(d,"W",24.750f,2.750f,-90);
            L(d,"W",24.750f,8.250f,-90);
            L(d,"W",24.750f,13.750f,-90);
            L(d,"P",-24.750f,-16.500f,0);
            L(d,"P",-24.750f,-11.000f,0);
            L(d,"P",-24.750f,-5.500f,0);
            L(d,"P",-24.750f,0.000f,0);
            L(d,"P",-24.750f,5.500f,0);
            L(d,"P",-24.750f,11.000f,0);
            L(d,"P",-24.750f,16.500f,0);
            L(d,"P",-19.250f,-16.500f,0);
            L(d,"P",-19.250f,-11.000f,0);
            L(d,"P",-19.250f,-5.500f,0);
            L(d,"P",-19.250f,0.000f,0);
            L(d,"P",-19.250f,5.500f,0);
            L(d,"P",-19.250f,11.000f,0);
            L(d,"P",-19.250f,16.500f,0);
            L(d,"P",-13.750f,-16.500f,0);
            L(d,"P",-13.750f,-11.000f,0);
            L(d,"P",-13.750f,-5.500f,0);
            L(d,"P",-13.750f,0.000f,0);
            L(d,"P",-13.750f,5.500f,0);
            L(d,"P",-13.750f,11.000f,0);
            L(d,"P",-13.750f,16.500f,0);
            L(d,"P",-8.250f,-16.500f,0);
            L(d,"P",-8.250f,-11.000f,0);
            L(d,"P",-8.250f,-5.500f,0);
            L(d,"P",-8.250f,0.000f,0);
            L(d,"P",-8.250f,5.500f,0);
            L(d,"P",-8.250f,11.000f,0);
            L(d,"P",-8.250f,16.500f,0);
            L(d,"P",-2.750f,-16.500f,0);
            L(d,"P",-2.750f,-11.000f,0);
            L(d,"P",-2.750f,-5.500f,0);
            L(d,"P",-2.750f,0.000f,0);
            L(d,"P",-2.750f,5.500f,0);
            L(d,"P",-2.750f,11.000f,0);
            L(d,"P",-2.750f,16.500f,0);
            L(d,"P",2.750f,-16.500f,0);
            L(d,"P",2.750f,-11.000f,0);
            L(d,"P",2.750f,-5.500f,0);
            L(d,"P",2.750f,0.000f,0);
            L(d,"P",2.750f,5.500f,0);
            L(d,"P",2.750f,11.000f,0);
            L(d,"P",2.750f,16.500f,0);
            L(d,"P",8.250f,-16.500f,0);
            L(d,"P",8.250f,-11.000f,0);
            L(d,"P",8.250f,-5.500f,0);
            L(d,"P",8.250f,0.000f,0);
            L(d,"P",8.250f,5.500f,0);
            L(d,"P",8.250f,11.000f,0);
            L(d,"P",8.250f,16.500f,0);
            L(d,"P",13.750f,-16.500f,0);
            L(d,"P",13.750f,-11.000f,0);
            L(d,"P",13.750f,-5.500f,0);
            L(d,"P",13.750f,0.000f,0);
            L(d,"P",13.750f,5.500f,0);
            L(d,"P",13.750f,11.000f,0);
            L(d,"P",13.750f,16.500f,0);
            L(d,"P",19.250f,-16.500f,0);
            L(d,"P",19.250f,-11.000f,0);
            L(d,"P",19.250f,-5.500f,0);
            L(d,"P",19.250f,0.000f,0);
            L(d,"P",19.250f,5.500f,0);
            L(d,"P",19.250f,11.000f,0);
            L(d,"P",19.250f,16.500f,0);
            L(d,"P",24.750f,-16.500f,0);
            L(d,"P",24.750f,-11.000f,0);
            L(d,"P",24.750f,-5.500f,0);
            L(d,"P",24.750f,0.000f,0);
            L(d,"P",24.750f,5.500f,0);
            L(d,"P",24.750f,11.000f,0);
            L(d,"P",24.750f,16.500f,0);
            L(d,"R",-16.500f,-8.250f,0,0,1.500f,2.800f,252.000f);
            L(d,"N",-8.250f,2.750f,0);
            L(d,"S",-11.000f,-5.500f,0,0,0,2.800f);
            L(d,"R",5.500f,-8.250f,0,0,1.500f,2.800f,252.000f);
            L(d,"N",0.000f,-11.000f,90);
            L(d,"S",2.750f,-2.750f,90,0,0,2.800f);
            L(d,"R",0.000f,2.750f,0,0,1.500f,2.800f,252.000f);
            L(d,"N",5.500f,5.500f,90);
            L(d,"S",11.000f,11.000f,0,0,0,2.800f);
            L(d,"R",-16.500f,-2.750f,0,0,1.500f,2.800f,252.000f);
            L(d,"H",22.000f,2.750f,0,0,2.000f,2.500f);
            L(d,"H",0.000f,2.750f,0,0,2.000f,2.500f);
            return d;
        }


    // ---------------------------------------------------------------- scene building

    static void BuildLevel(string scenePath, LevelData d, int totalLevels)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject walls = null, player = null, cam = null, baseObj = null, canvas = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            string n = go.name;
            if (n == "Walls") walls = go;
            else if (n == "Player") player = go;
            else if (n == "Main Camera") cam = go;
            else if (n == "Base") baseObj = go;
            else if (n == "Canvas") canvas = go;
            else if (n == "LD_Maze") Object.DestroyImmediate(go);
            else if (n.StartsWith("Rotate") || n.StartsWith("Neon Wall") || n.StartsWith("Spikes") || n.StartsWith("End Point") || n.StartsWith("LD_"))
                Object.DestroyImmediate(go);
        }

        if (walls == null) walls = new GameObject("Walls");
        for (int i = walls.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(walls.transform.GetChild(i).gameObject);

        var obstacles = new GameObject("LD_Obstacles");

        var longWall = AssetDatabase.LoadAssetAtPath<GameObject>(LongWallPrefab);
        var post = AssetDatabase.LoadAssetAtPath<GameObject>(PostPrefab);
        var rotate = AssetDatabase.LoadAssetAtPath<GameObject>(RotatePrefab);
        var neon = AssetDatabase.LoadAssetAtPath<GameObject>(NeonPrefab);
        var spikes = AssetDatabase.LoadAssetAtPath<GameObject>(SpikesPrefab);
        var end = AssetDatabase.LoadAssetAtPath<GameObject>(EndPrefab);

        int wCount = 0, pCount = 0, rCount = 0, nCount = 0, sCount = 0, hCount = 0;
        foreach (var p in d.pieces)
        {
            switch (p.kind)
            {
                case "W": Place(longWall, walls.transform, "Long Wall " + (++wCount), new Vector3(p.x, 0.91f, p.z), p.rotY); break;
                case "P": Place(post, walls.transform, "Single Wall " + (++pCount), new Vector3(p.x, 0.97f, p.z), p.rotY); break;
                case "R":
                {
                    var go = Place(rotate, obstacles.transform, "Rotate " + (++rCount), new Vector3(p.x, 1.36f, p.z), p.rotY);
                    var mo = go.GetComponent<MovingObstacle>();
                    if (mo != null)
                    {
                        mo.movementDirection = (MovingObstacle.MovementDirection)p.dir;
                        mo.moveDistance = p.dist;
                        mo.moveSpeed = p.speed;
                        mo.rotationSpeed = p.rotSpeed;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(mo);
                    }
                    break;
                }
                case "H":
                {
                    var hp = AssetDatabase.LoadAssetAtPath<GameObject>(HunterPrefab);
                    var go = Place(hp, obstacles.transform, "Hunter " + (++hCount), new Vector3(p.x, 1.2f, p.z), 180f);
                    var hu = go.GetComponent<Hunter>();
                    if (hu != null)
                    {
                        hu.startDelay = p.dist;
                        hu.speed = p.speed;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(hu);
                    }
                    break;
                }
                case "N": Place(neon, obstacles.transform, "Neon Wall " + (++nCount), new Vector3(p.x, 1.4747f, p.z), p.rotY); break;
                case "S":
                {
                    var go = Place(spikes, obstacles.transform, "Spikes " + (++sCount), new Vector3(p.x, 1.01f, p.z), p.rotY);
                    var ms = go.GetComponent<MovingSpikes>();
                    if (ms != null)
                    {
                        ms.moveSpeed = p.speed;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(ms);
                    }
                    break;
                }
            }
        }

        Place(end, null, "End Point", d.end, 0);

        var mazeGo = new GameObject("LD_Maze");
        var grid = mazeGo.AddComponent<MazeGrid>();
        grid.width = d.gw;
        grid.height = d.gh;
        grid.cellSize = 5.5f;
        grid.origin = new Vector2(d.x0, d.z0);
        grid.hWalls = d.hBits;
        grid.vWalls = d.vBits;

        if (player != null) player.transform.position = d.start;

        if (baseObj != null)
        {
            baseObj.transform.position = new Vector3(0f, 0f, 0f);
            baseObj.transform.localScale = new Vector3(d.width + 4f, 1f, d.depth + 4f);
            var r = baseObj.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = FloorMat(d.number, d.width + 4f, d.depth + 4f);
        }

        if (cam != null)
        {
            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.AddComponent<CameraFollow>();
            follow.target = player != null ? player.transform : null;
            follow.offset = new Vector3(0f, 15f, -8.5f);
            if (player != null)
            {
                cam.transform.position = player.transform.position + follow.offset;
                cam.transform.LookAt(player.transform.position);
            }
        }

        if (canvas != null)
        {
            var timer = canvas.GetComponentInChildren<LevelTimer>(true);
            if (timer == null)
            {
                foreach (var go in scene.GetRootGameObjects())
                {
                    timer = go.GetComponentInChildren<LevelTimer>(true);
                    if (timer != null) break;
                }
            }
            if (timer != null) { timer.timeLimit = d.timeLimit; EditorUtility.SetDirty(timer); }

            var old = canvas.transform.Find("LD_LevelTitle");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var title = MakeText(canvas.transform, "LD_LevelTitle", "LEVEL " + d.number + " / " + totalLevels, 48, new Color(1f, 0.85f, 0.3f));
            var rt = title.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -20f);
            rt.sizeDelta = new Vector2(600f, 80f);

            var oldHint = canvas.transform.Find("LD_Hint");
            if (oldHint != null) Object.DestroyImmediate(oldHint.gameObject);
            var hint = MakeText(canvas.transform, "LD_Hint", "WASD move   •   SPACE shoot (bullets bounce off walls)   •   3 hits knock the hunter out", 26, new Color(0.9f, 0.95f, 1f));
            hint.fontStyle = FontStyles.Normal;
            var hr = hint.rectTransform;
            hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f);
            hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 16f);
            hr.sizeDelta = new Vector2(1600f, 50f);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static GameObject Place(GameObject prefab, Transform parent, string name, Vector3 pos, float rotY)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (parent != null) go.transform.SetParent(parent, true);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        return go;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        return t;
    }

    // ---------------------------------------------------------------- win scene

    static void BuildWinScene()
    {
        Scene scene;
        if (File.Exists(WinScene)) scene = EditorSceneManager.OpenScene(WinScene, OpenSceneMode.Single);
        else
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, WinScene);
        }

        foreach (var go in scene.GetRootGameObjects())
            if (go.name.StartsWith("LD_")) Object.DestroyImmediate(go);

        foreach (var go in scene.GetRootGameObjects())
        {
            var c = go.GetComponent<Camera>();
            if (c != null)
            {
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = new Color(0.06f, 0.08f, 0.14f);
            }
        }

        var canvasGo = new GameObject("LD_WinCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var big = MakeText(canvasGo.transform, "Title", "YOU WIN!", 160, new Color(0.45f, 1f, 0.6f));
        var rt = big.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 80f);
        rt.sizeDelta = new Vector2(1400f, 220f);

        var small = MakeText(canvasGo.transform, "Subtitle", "All 3 levels complete!\nPress R to play again", 48, new Color(0.9f, 0.92f, 1f));
        small.fontStyle = FontStyles.Normal;
        var rt2 = small.rectTransform;
        rt2.anchorMin = rt2.anchorMax = new Vector2(0.5f, 0.5f);
        rt2.anchoredPosition = new Vector2(0f, -90f);
        rt2.sizeDelta = new Vector2(1400f, 160f);

        var logic = new GameObject("LD_WinLogic");
        logic.AddComponent<WinScreen>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------------------------------------------------------------- build order

    static void SetBuildOrder()
    {
        var list = new List<EditorBuildSettingsScene>();
        foreach (var s in LevelScenes) list.Add(new EditorBuildSettingsScene(s, true));
        list.Add(new EditorBuildSettingsScene(WinScene, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}

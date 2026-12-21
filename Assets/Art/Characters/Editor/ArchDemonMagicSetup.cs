using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Imports the Shadow Bolt sheets and creates reusable Arch Demon magic prefabs.</summary>
public static class ArchDemonMagicSetup
{
    private const string SourceFolder = "Assets/Art/Efeitos/ShadowBolt/Source";
    private const string FlightSheet = SourceFolder + "/ShadowBoltFlight.png";
    private const string ImpactSheet = SourceFolder + "/ShadowBoltImpact.png";
    private const string CastSheet = SourceFolder + "/ArchDemonArcaneCast.png";
    private const string BoltPrefabPath = "Assets/Prefabs/Magic/ArchDemon/ShadowBolt.prefab";
    private const string CastPrefabPath = "Assets/Prefabs/Magic/ArchDemon/ArchDemonPreparation.prefab";
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Arch Demon/Import Shadow Bolt and magic effects")]
    public static void Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureGridSheet(FlightSheet, 68, 32, 6, new Vector2(50f / 68f, 16f / 32f));
        ConfigureGridSheet(ImpactSheet, 66, 62, 14, new Vector2(42f / 66f, 31f / 62f));
        ConfigureGridSheet(CastSheet, 64, 64, 13, new Vector2(32f / 64f, 34f / 64f));
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite[] flight = LoadFrames(FlightSheet, 6);
        Sprite[] impact = LoadFrames(ImpactSheet, 14);
        Sprite[] cast = LoadFrames(CastSheet, 13);
        ArchDemonProjectile boltPrefab = CreateBoltPrefab(flight, impact);
        ArchDemonSpriteSequence castPrefab = CreateCastPrefab(cast);
        ConfigureScene(boltPrefab, castPrefab);

        AssetDatabase.SaveAssets();
        Debug.Log("Shadow Bolt prefab and Arch Demon preparation effect are ready.");
    }

    private static void ConfigureGridSheet(string assetPath, int frameWidth, int frameHeight, int frameCount, Vector2 pivot)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Texture importer not found: " + assetPath);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 64f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;

        SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        Dictionary<string, SpriteRect> existing = provider.GetSpriteRects().ToDictionary(rect => rect.name, rect => rect);

        Texture2D source = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (source == null) throw new InvalidOperationException("Texture asset not loaded: " + assetPath);
        int textureWidth = source.width;
        int sheetHeight = source.height;
        if (textureWidth % frameWidth != 0 || sheetHeight % frameHeight != 0)
            throw new InvalidOperationException(
                $"Sprite sheet {assetPath} is {textureWidth}x{sheetHeight}px; it is not divisible by the configured frame size {frameWidth}x{frameHeight}px.");

        // Sheets in this effects pack do not all use the same number of columns:
        // the flight strip is 6x1 while impact and cast are 8x2.
        int columns = textureWidth / frameWidth;
        int rows = sheetHeight / frameHeight;
        if (columns * rows < frameCount)
            throw new InvalidOperationException(
                $"Sprite sheet {assetPath} is {textureWidth}x{sheetHeight}px ({columns}x{rows} cells), which cannot hold {frameCount} frames of {frameWidth}x{frameHeight}px.");

        SpriteRect[] rectangles = new SpriteRect[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            string name = Path.GetFileNameWithoutExtension(assetPath) + "_" + i.ToString("00");
            SpriteRect rect = existing.TryGetValue(name, out SpriteRect old)
                ? old
                : new SpriteRect { name = name, spriteID = GUID.Generate() };
            int rowFromTop = i / columns;
            int column = i % columns;
            rect.name = name;
            rect.rect = new Rect(column * frameWidth, sheetHeight - (rowFromTop + 1) * frameHeight, frameWidth, frameHeight);
            rect.alignment = SpriteAlignment.Custom;
            rect.pivot = pivot;
            rectangles[i] = rect;
        }

        provider.SetSpriteRects(rectangles);
        ISpriteNameFileIdDataProvider nameIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameIds != null)
            nameIds.SetNameFileIdPairs(rectangles.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
    }

    private static Sprite[] LoadFrames(string assetPath, int expectedCount)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .OrderBy(sprite => FrameIndex(sprite.name))
            .ToArray();
        if (sprites.Length != expectedCount)
            throw new InvalidOperationException($"Expected {expectedCount} sprites in {assetPath}, found {sprites.Length}.");
        return sprites;
    }

    private static int FrameIndex(string name)
    {
        int separator = name.LastIndexOf('_');
        return separator >= 0 && int.TryParse(name.Substring(separator + 1), out int index) ? index : 0;
    }

    private static ArchDemonProjectile CreateBoltPrefab(Sprite[] flight, Sprite[] impact)
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Magic");
        EnsureFolder("Assets/Prefabs/Magic/ArchDemon");

        GameObject root = new GameObject("Shadow Bolt");
        Rigidbody2D body = root.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
        collider.radius = 0.16f;
        collider.isTrigger = true;

        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = flight[0];
        renderer.color = Color.white;
        renderer.sortingOrder = 5;

        ArchDemonProjectile projectile = root.AddComponent<ArchDemonProjectile>();
        SerializedObject serialized = new SerializedObject(projectile);
        serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
        SetSpriteArray(serialized, "flightFrames", flight);
        SetSpriteArray(serialized, "impactFrames", impact);
        serialized.FindProperty("frameDuration").floatValue = 0.07f;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, BoltPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(BoltPrefabPath).GetComponent<ArchDemonProjectile>();
    }

    private static ArchDemonSpriteSequence CreateCastPrefab(Sprite[] cast)
    {
        GameObject root = new GameObject("Arch Demon Preparation");
        root.transform.localScale = Vector3.one * 0.65f;
        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = cast[0];
        renderer.color = Color.white;
        renderer.sortingOrder = 8;

        ArchDemonSpriteSequence sequence = root.AddComponent<ArchDemonSpriteSequence>();
        SerializedObject serialized = new SerializedObject(sequence);
        serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
        SetSpriteArray(serialized, "frames", cast);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, CastPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(CastPrefabPath).GetComponent<ArchDemonSpriteSequence>();
    }

    private static void SetSpriteArray(SerializedObject serialized, string propertyName, Sprite[] sprites)
    {
        SerializedProperty array = serialized.FindProperty(propertyName);
        array.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    private static void ConfigureScene(ArchDemonProjectile boltPrefab, ArchDemonSpriteSequence castPrefab)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject mage = GameObject.Find("ArchDemonIdle001-Sheet_0");
        if (mage == null) throw new InvalidOperationException("Arch Demon was not found in SampleScene.");

        Transform spawn = mage.transform.Find("ShadowBoltSpawn");
        if (spawn == null)
        {
            GameObject spawnObject = new GameObject("ShadowBoltSpawn");
            spawn = spawnObject.transform;
            spawn.SetParent(mage.transform, false);
        }
        spawn.localPosition = new Vector3(0.42f, 0.2f, 0f);
        spawn.localRotation = Quaternion.identity;

        ArchDemonController controller = mage.GetComponent<ArchDemonController>();
        if (controller == null) throw new InvalidOperationException("ArchDemonController is missing from the mage.");
        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("projectilePrefab").objectReferenceValue = boltPrefab;
        serialized.FindProperty("projectileSpawnPoint").objectReferenceValue = spawn;
        serialized.FindProperty("preparationEffectPrefab").objectReferenceValue = castPrefab;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string name = Path.GetFileName(folder);
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}

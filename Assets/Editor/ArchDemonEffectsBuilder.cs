using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ArchDemonEffectsBuilder
{
    private const string Source = "Assets/Art/Efeitos/ShadowBolt/Source/";
    private const string Folder = "Assets/Prefabs/Magic/ArchDemon";
    private const string BoltPath = Folder + "/ShadowBolt.prefab";
    private const string CastPath = Folder + "/ArchDemonPreparation.prefab";
    private const string EnemyPath = "Assets/Art/Characters/Prefabs/Inimigo2.prefab";

    [MenuItem("Tools/Arch Demon/Recriar efeitos do zero")]
    public static void Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Sprite[] flight = Frames("ShadowBoltFlight", 6);
        Sprite[] impact = Frames("ShadowBoltImpact", 14);
        Sprite[] cast = Frames("ArchDemonArcaneCast", 13);

        if (!AssetDatabase.IsValidFolder(Folder))
            throw new InvalidOperationException("Pasta de prefabs não encontrada: " + Folder);

        GameObject bolt = new GameObject("ShadowBolt");
        GameObject preparation = new GameObject("ArchDemonPreparation");
        try
        {
            Rigidbody2D body = bolt.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D trigger = bolt.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.16f;

            SpriteRenderer flightVisual = CreateVisual(bolt.transform, "Flight and Impact", flight[0], 5);
            ArchDemonProjectile projectile = bolt.AddComponent<ArchDemonProjectile>();
            SerializedObject projectileData = new SerializedObject(projectile);
            projectileData.FindProperty("spriteRenderer").objectReferenceValue = flightVisual;
            SetFrames(projectileData, "flightFrames", flight);
            SetFrames(projectileData, "impactFrames", impact);
            projectileData.FindProperty("frameDuration").floatValue = 0.07f;
            projectileData.ApplyModifiedPropertiesWithoutUndo();

            preparation.transform.localScale = Vector3.one * 0.65f;
            SpriteRenderer castVisual = CreateVisual(preparation.transform, "Arcane Cast", cast[0], 8);
            ArchDemonSpriteSequence sequence = preparation.AddComponent<ArchDemonSpriteSequence>();
            SerializedObject castData = new SerializedObject(sequence);
            castData.FindProperty("spriteRenderer").objectReferenceValue = castVisual;
            SetFrames(castData, "frames", cast);
            castData.ApplyModifiedPropertiesWithoutUndo();

            GameObject boltAsset = PrefabUtility.SaveAsPrefabAsset(bolt, BoltPath);
            GameObject castAsset = PrefabUtility.SaveAsPrefabAsset(preparation, CastPath);
            if (boltAsset == null || castAsset == null)
                throw new InvalidOperationException("Falha ao salvar os prefabs.");

            GameObject enemy = PrefabUtility.LoadPrefabContents(EnemyPath);
            try
            {
                ArchDemonController controller = enemy.GetComponentInChildren<ArchDemonController>(true);
                if (controller == null) throw new InvalidOperationException("Controlador não encontrado no Inimigo2.");
                SerializedObject data = new SerializedObject(controller);
                data.FindProperty("projectilePrefab").objectReferenceValue = boltAsset.GetComponent<ArchDemonProjectile>();
                data.FindProperty("preparationEffectPrefab").objectReferenceValue = castAsset.GetComponent<ArchDemonSpriteSequence>();
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(enemy, EnemyPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(enemy);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Efeitos recriados do zero e conectados ao Inimigo2.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(bolt);
            UnityEngine.Object.DestroyImmediate(preparation);
        }
    }

    private static SpriteRenderer CreateVisual(Transform parent, string name, Sprite sprite, int order)
    {
        GameObject visual = new GameObject(name);
        visual.transform.SetParent(parent, false);
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static Sprite[] Frames(string sheet, int expected)
    {
        Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(Source + sheet + ".png")
            .OfType<Sprite>()
            .OrderBy(sprite => int.Parse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1)))
            .ToArray();
        if (frames.Length != expected)
            throw new InvalidOperationException($"A folha {sheet} tem {frames.Length} frames, esperado {expected}.");
        return frames;
    }

    private static void SetFrames(SerializedObject data, string field, Sprite[] frames)
    {
        SerializedProperty array = data.FindProperty(field);
        array.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
    }
}

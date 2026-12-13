using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ArchDemonAttackAnimationSetup
{
    private const string SpriteSheetPath = "Assets/Art/Characters/Inimigo2/DuskBorne-ArchDemon/SpriteSheets/ArchDemonBasicAtk001-Sheet.png";
    private const string ClipPath = "Assets/Animations/ArchDemonBasicAttack.anim";
    private const string ControllerPath = "Assets/Animations/ArchDemonIdle001-Sheet_0.controller";
    private const string StateName = "ArchDemonBasicAttack";
    private const string ReleaseEventName = "AnimationEvent_ReleaseProjectile";
    private const float FramesPerSecond = 12f;
    private const int FrameWidth = 256;
    private const int FrameHeight = 128;
    private const int FrameCount = 15;
    private const int ReleaseFrameIndex = 7;
    private const float ReleaseFrameTime = ReleaseFrameIndex / FramesPerSecond;
    private static readonly int[] CharacterBaselinePixels =
    {
        48, 49, 50, 49, 48, 48, 48, 49, 49, 49, 49, 49, 49, 48, 48
    };

    [MenuItem("Tools/Arch Demon/Build Attack Animation")]
    public static void Build()
    {
        TextureImporter importer = AssetImporter.GetAtPath(SpriteSheetPath) as TextureImporter;
        if (importer == null)
            throw new System.InvalidOperationException("Could not import the Arch Demon attack sprite sheet.");

        SpriteRect[] slices = new SpriteRect[FrameCount];
        for (int index = 0; index < FrameCount; index++)
        {
            slices[index] = new SpriteRect
            {
                name = $"ArchDemonAttackFrame_{index:00}",
                rect = new Rect(index * FrameWidth, 0f, FrameWidth, FrameHeight),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(43f / FrameWidth, CharacterBaselinePixels[index] / (float)FrameHeight),
                spriteID = GUID.Generate()
            };
        }

        SpriteDataProviderFactories providerFactories = new SpriteDataProviderFactories();
        providerFactories.Init();
        ISpriteEditorDataProvider spriteDataProvider = providerFactories.GetSpriteEditorDataProviderFromObject(importer);
        spriteDataProvider.InitSpriteEditorDataProvider();
        spriteDataProvider.SetSpriteRects(slices);
        spriteDataProvider.Apply();
        importer.spritePixelsPerUnit = 64f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(SpriteSheetPath)
            .OfType<Sprite>()
            .Where(sprite => sprite.name.StartsWith("ArchDemonAttackFrame_"))
            .OrderBy(sprite => sprite.name)
            .ToArray();
        if (sprites.Length != FrameCount)
            throw new System.InvalidOperationException($"Expected {FrameCount} full-cell attack frames but imported {sprites.Length}.");

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (clip == null)
        {
            clip = new AnimationClip { name = StateName, frameRate = FramesPerSecond, wrapMode = WrapMode.Once };
            AssetDatabase.CreateAsset(clip, ClipPath);
        }
        clip.frameRate = FramesPerSecond;
        clip.wrapMode = WrapMode.Once;

        ObjectReferenceKeyframe[] frames = sprites.Select((sprite, index) => new ObjectReferenceKeyframe
        {
            time = index / FramesPerSecond,
            value = sprite
        }).ToArray();
        EditorCurveBinding spriteBinding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, frames);

        AnimationEvent[] events =
        {
            new AnimationEvent { time = ReleaseFrameTime, functionName = ReleaseEventName }
        };
        AnimationUtility.SetAnimationEvents(clip, events);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            throw new System.InvalidOperationException("Could not find the Arch Demon Animator Controller.");
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState attack = machine.states.Select(item => item.state).FirstOrDefault(state => state.name == StateName);
        if (attack == null) attack = machine.AddState(StateName, new Vector3(400f, 50f, 0f));
        attack.motion = clip;
        EditorUtility.SetDirty(controller);

        foreach (ArchDemonController enemy in Resources.FindObjectsOfTypeAll<ArchDemonController>())
        {
            if (EditorUtility.IsPersistent(enemy) || !enemy.gameObject.scene.IsValid()) continue;
            SerializedObject serializedEnemy = new SerializedObject(enemy);
            serializedEnemy.FindProperty("preparationTime").floatValue = ReleaseFrameTime + 0.05f;
            serializedEnemy.FindProperty("recoveryTime").floatValue = Mathf.Max(0.15f, clip.length - ReleaseFrameTime + 0.1f);
            serializedEnemy.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(enemy.gameObject.scene);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Built {StateName} from {sprites.Length} Arch Demon attack frames ({clip.length:0.00}s).");
    }
}

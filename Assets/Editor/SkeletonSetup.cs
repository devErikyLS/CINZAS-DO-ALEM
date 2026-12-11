using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Gera as animações/Animator do Esqueleto e liga a IA ao objeto na cena.</summary>
public static class SkeletonSetup
{
    private const string AnimationsPath = "Assets/Animations";
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string IdleSheet = "Assets/Art/Characters/Inimigo1/Skeleton/Sprite Sheets/Skeleton Idle.png";
    private const string WalkSheet = "Assets/Art/Characters/Inimigo1/Skeleton/Sprite Sheets/Skeleton Walk.png";
    private const string AttackSheet = "Assets/Art/Characters/Inimigo1/Skeleton/Sprite Sheets/Skeleton Attack.png";
    private const string ControllerPath = AnimationsPath + "/SkeletonCombat.controller";
    private const string IdleClipPath = AnimationsPath + "/Skeleton_Combat_Idle.anim";
    private const string WalkClipPath = AnimationsPath + "/Skeleton_Walk.anim";
    private const string AttackClipPath = AnimationsPath + "/Skeleton_Axe_Attack.anim";

    [MenuItem("Tools/Esqueleto/Preparar IA, animações e cena")]
    public static void Build()
    {
        ConfigureSpriteSheet(IdleSheet);
        ConfigureSpriteSheet(WalkSheet);
        ConfigureSpriteSheet(AttackSheet);
        AnimationClip idle = CreateSpriteClip(IdleSheet, IdleClipPath, 12f, true, null);
        AnimationClip walk = CreateSpriteClip(WalkSheet, WalkClipPath, 12f, true, null);
        AnimationClip attack = CreateSpriteClip(AttackSheet, AttackClipPath, 12f, false, "AnimationEvent_DealMeleeDamage", 0.65f);
        AnimatorController controller = CreateController(idle, walk, attack);
        ConfigureScene(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Esqueleto preparado: animações, Animator e IA terrestre ligados à SampleScene.");
    }

    private static void ConfigureSpriteSheet(string sheetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Não consegui abrir a spritesheet: " + sheetPath);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 64f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;

        SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();
        SpriteRect[] spriteRects = dataProvider.GetSpriteRects();
        foreach (SpriteRect spriteRect in spriteRects)
        {
            // As frames foram aparadas pelo alfa, então use o centro horizontal e os pés como pivô.
            spriteRect.alignment = SpriteAlignment.Custom;
            spriteRect.pivot = new Vector2(0.5f, 0f);
        }
        dataProvider.SetSpriteRects(spriteRects);
        dataProvider.Apply();
        importer.SaveAndReimport();
    }

    private static AnimationClip CreateSpriteClip(string sheetPath, string clipPath, float fps, bool loop, string eventName, float eventTime = 0f)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
            .OfType<Sprite>()
            .OrderBy(sprite => FrameIndex(sprite.name))
            .ToArray();
        if (sprites.Length == 0) throw new InvalidOperationException("Nenhum frame encontrado em " + sheetPath);

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip { frameRate = fps };
            AssetDatabase.CreateAsset(clip, clipPath);
        }
        else
        {
            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                AnimationUtility.SetObjectReferenceCurve(clip, binding, null);
            AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
            clip.frameRate = fps;
        }

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
        EditorCurveBinding spriteBinding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (!string.IsNullOrEmpty(eventName))
            AnimationUtility.SetAnimationEvents(clip, new[] { new AnimationEvent { time = Mathf.Clamp(eventTime, 0f, (sprites.Length - 1) / fps), functionName = eventName } });
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static int FrameIndex(string spriteName)
    {
        int separator = spriteName.LastIndexOf('_');
        return separator >= 0 && int.TryParse(spriteName.Substring(separator + 1), out int index) ? index : 0;
    }

    private static AnimatorController CreateController(AnimationClip idle, AnimationClip walk, AnimationClip attack)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        for (int i = controller.parameters.Length - 1; i >= 0; i--)
            controller.RemoveParameter(i);
        controller.AddParameter("Moving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states)
            machine.RemoveState(child.state);
        AnimatorState idleState = machine.AddState("Idle");
        idleState.motion = idle;
        AnimatorState walkState = machine.AddState("Walk");
        walkState.motion = walk;
        AnimatorState attackState = machine.AddState("Attack");
        attackState.motion = attack;
        machine.defaultState = idleState;

        AddBoolTransition(idleState, walkState, AnimatorConditionMode.If, "Moving", false);
        AddBoolTransition(walkState, idleState, AnimatorConditionMode.IfNot, "Moving", false);
        AddTriggerTransition(idleState, attackState);
        AddTriggerTransition(walkState, attackState);
        AddBoolTransition(attackState, walkState, AnimatorConditionMode.If, "Moving", true);
        AddBoolTransition(attackState, idleState, AnimatorConditionMode.IfNot, "Moving", true);
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddBoolTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, string parameter, bool exitTime)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = exitTime;
        transition.exitTime = 0.98f;
        transition.duration = 0.04f;
        transition.AddCondition(mode, 0f, parameter);
    }

    private static void AddTriggerTransition(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.03f;
        transition.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
    }

    private static void ConfigureScene(AnimatorController controller)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject skeleton = GameObject.Find("Skeleton Idle_0");
        if (skeleton == null) throw new InvalidOperationException("Não encontrei 'Skeleton Idle_0' na SampleScene.");

        Animator animator = skeleton.GetComponent<Animator>();
        if (animator == null) animator = skeleton.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        Rigidbody2D body = skeleton.GetComponent<Rigidbody2D>();
        if (body == null) body = skeleton.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CapsuleCollider2D capsule = skeleton.GetComponent<CapsuleCollider2D>();
        if (capsule == null) capsule = skeleton.AddComponent<CapsuleCollider2D>();
        capsule.direction = CapsuleDirection2D.Vertical;
        capsule.size = new Vector2(0.38f, 0.58f);
        capsule.offset = new Vector2(0f, 0.29f);

        SkeletonController ai = skeleton.GetComponent<SkeletonController>();
        if (ai == null) ai = skeleton.AddComponent<SkeletonController>();
        SerializedObject serializedAI = new SerializedObject(ai);
        serializedAI.FindProperty("animator").objectReferenceValue = animator;
        serializedAI.FindProperty("spriteRenderer").objectReferenceValue = skeleton.GetComponent<SpriteRenderer>();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            if (player.GetComponent<PlayerHealth2D>() == null) player.AddComponent<PlayerHealth2D>();
            serializedAI.FindProperty("player").objectReferenceValue = player.transform;
        }
        serializedAI.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}

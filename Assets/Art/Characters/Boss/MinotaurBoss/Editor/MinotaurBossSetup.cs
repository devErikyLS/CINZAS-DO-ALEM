// Minotaur Boss - setup automatico (Unity 2019.4+ / 2D).
// 1) AssetPostprocessor: configura e fatia as folhas em Art/Sprites assim que sao importadas.
// 2) Menu Tools > Minotaur Boss > Build Clips, Animator and Prefab: gera .anim, .controller e .prefab.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MinotaurBoss.EditorTools
{
    public static class BossConfig
    {
        public const int CellW = 576;      // largura fixa de TODAS as celulas
        public const int CellH = 416;      // altura fixa de TODAS as celulas
        public const int PPU   = 64;       // Pixels Per Unit (boss ~ 4 unidades de altura)

        public struct Anim { public string sheet; public string clip; public int frames; public float fps; public bool loop; }

        public static readonly Anim[] Anims =
        {
            new Anim { sheet = "Idle",         clip = "Idle",         frames = 6, fps = 8,  loop = true  },
            new Anim { sheet = "Walk",         clip = "Walk",         frames = 8, fps = 10, loop = true  },
            new Anim { sheet = "HammerAttack", clip = "AttackHammer", frames = 5, fps = 10, loop = false },
            new Anim { sheet = "Charge",       clip = "AttackCharge", frames = 7, fps = 12, loop = false },
            new Anim { sheet = "MagicCast",    clip = "CastMagic",    frames = 6, fps = 8,  loop = false },
            new Anim { sheet = "Death",        clip = "Death",        frames = 4, fps = 6,  loop = false },
        };

        public static void ConfigureTexture(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 8192;

            var defaults = importer.GetDefaultPlatformTextureSettings();
            defaults.maxTextureSize = 8192;
            importer.SetPlatformTextureSettings(defaults);
            foreach (string platform in new[] { "Standalone", "WebGL", "Android", "iPhone" })
            {
                var settings = importer.GetPlatformTextureSettings(platform);
                if (!settings.overridden) continue;
                settings.maxTextureSize = 8192;
                importer.SetPlatformTextureSettings(settings);
            }

            var spriteSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(spriteSettings);
            spriteSettings.spriteMeshType = SpriteMeshType.FullRect;
            spriteSettings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            spriteSettings.spritePivot = new Vector2(0.5f, 0f);
            importer.SetTextureSettings(spriteSettings);
        }
    }

    // ---------- 1) Importacao e recorte (Grid By Cell Size 576x416, pivo Bottom Center) ----------
    public class MinotaurBossSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/MinotaurBoss/Art/Sprites/")) return;
            string name = Path.GetFileNameWithoutExtension(assetPath);          // MinotaurBoss_Idle
            string sheet = name.Replace("MinotaurBoss_", "");
            var def = BossConfig.Anims.FirstOrDefault(a => a.sheet == sheet);
            if (def.frames == 0) return;

            var ti = (TextureImporter)assetImporter;
            BossConfig.ConfigureTexture(ti);                                    // Walk = 4608 px de largura

            var metas = new SpriteMetaData[def.frames];
            for (int i = 0; i < def.frames; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = name + "_" + i,
                    rect = new Rect(i * BossConfig.CellW, 0, BossConfig.CellW, BossConfig.CellH),
                    alignment = (int)SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0f)
                };
            }
#pragma warning disable 618
            ti.spritesheet = metas;
#pragma warning restore 618
        }
    }

    // ---------- 2) Geracao de clipes, Animator e prefab ----------
    public static class MinotaurBossBuilder
    {
        static string Root()
        {
            string guid = AssetDatabase.FindAssets("MinotaurBossSetup t:MonoScript").FirstOrDefault();
            string p = AssetDatabase.GUIDToAssetPath(guid);                      // .../MinotaurBoss/Editor/MinotaurBossSetup.cs
            return Path.GetDirectoryName(Path.GetDirectoryName(p)).Replace('\\', '/');
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static List<Sprite> LoadSprites(string root, string sheet)
        {
            string png = root + "/Art/Sprites/MinotaurBoss_" + sheet + ".png";
            return AssetDatabase.LoadAllAssetsAtPath(png).OfType<Sprite>()
                .OrderBy(sp => int.Parse(sp.name.Substring(sp.name.LastIndexOf('_') + 1))).ToList();
        }

        [MenuItem("Tools/Minotaur Boss/Build Clips, Animator and Prefab")]
        public static void Build()
        {
            string root = Root();
            EnsureFolder(root + "/Animations/Clips");
            EnsureFolder(root + "/Animator");
            EnsureFolder(root + "/Prefabs");

            var clips = new Dictionary<string, AnimationClip>();
            foreach (var a in BossConfig.Anims)
            {
                var sprites = LoadSprites(root, a.sheet);
                if (sprites.Count != a.frames)
                {
                    Debug.LogError("MinotaurBoss: " + a.sheet + " tem " + sprites.Count + " sprites (esperado " + a.frames + "). Reimporte as PNGs.");
                    return;
                }
                string path = root + "/Animations/Clips/MinotaurBoss_" + a.clip + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
                clip.frameRate = a.fps;
                clip.ClearCurves();

                var keys = new ObjectReferenceKeyframe[a.frames + 1];
                for (int i = 0; i < a.frames; i++) keys[i] = new ObjectReferenceKeyframe { time = i / a.fps, value = sprites[i] };
                keys[a.frames] = new ObjectReferenceKeyframe { time = a.frames / a.fps, value = sprites[a.frames - 1] }; // segura o ultimo quadro
                var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"); // Animator e SpriteRenderer no mesmo objeto (Visual)
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = a.loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);
                clips[a.clip] = clip;
            }

            string ctrlPath = root + "/Animator/MinotaurBoss.controller";
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (c == null)
            {
                c = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            }
            else
            {
                // Keep the controller and root state machine alive so an open Animator
                // window never retains a reference to an object destroyed by rebuilding.
                var oldStateMachine = c.layers[0].stateMachine;
                foreach (var transition in oldStateMachine.anyStateTransitions)
                    oldStateMachine.RemoveAnyStateTransition(transition);
                foreach (var transition in oldStateMachine.entryTransitions)
                    oldStateMachine.RemoveEntryTransition(transition);
                foreach (var child in oldStateMachine.states)
                    oldStateMachine.RemoveState(child.state);
                for (int i = c.parameters.Length - 1; i >= 0; i--)
                    c.RemoveParameter(i);
            }
            c.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            c.AddParameter("IsDead",   AnimatorControllerParameterType.Bool);
            c.AddParameter("Attack",   AnimatorControllerParameterType.Trigger);
            c.AddParameter("Charge",   AnimatorControllerParameterType.Trigger);
            c.AddParameter("Cast",     AnimatorControllerParameterType.Trigger);

            var sm = c.layers[0].stateMachine;
            AnimatorState Add(string n, int x, int y) { var s = sm.AddState(n, new Vector3(x, y, 0)); s.motion = clips[n]; return s; }
            var idle = Add("Idle", 300, 0);
            var walk = Add("Walk", 300, 100);
            var hammer = Add("AttackHammer", 600, -80);
            var charge = Add("AttackCharge", 600, 0);
            var cast = Add("CastMagic", 600, 80);
            var death = Add("Death", 600, 200);
            sm.defaultState = idle;

            var t = idle.AddTransition(walk); t.hasExitTime = false; t.duration = 0; t.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            t = walk.AddTransition(idle);     t.hasExitTime = false; t.duration = 0; t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");

            void AnyTo(AnimatorState s, string trigger, AnimatorState back)
            {
                var tr = sm.AddAnyStateTransition(s);
                tr.hasExitTime = false; tr.duration = 0; tr.canTransitionToSelf = false;
                tr.AddCondition(AnimatorConditionMode.If, 0, trigger);
                tr.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
                var ret = s.AddTransition(back); ret.hasExitTime = true; ret.exitTime = 1f; ret.duration = 0;
            }
            AnyTo(hammer, "Attack", idle);
            AnyTo(charge, "Charge", idle);
            AnyTo(cast,   "Cast",   idle);

            var d = sm.AddAnyStateTransition(death);
            d.hasExitTime = false; d.duration = 0; d.canTransitionToSelf = false;
            d.AddCondition(AnimatorConditionMode.If, 0, "IsDead");

            // Prefab: raiz com Transform Scale (1,1,1); visual e colisores separados em filhos.
            var go = new GameObject("MinotaurBoss");
            go.transform.localScale = Vector3.one;
            var vis = new GameObject("Visual"); vis.transform.SetParent(go.transform, false);
            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprites(root, "Idle")[0];
            var anim = vis.AddComponent<Animator>(); anim.runtimeAnimatorController = c;

            var body = go.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            body.gravityScale = 1f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var bodyCollider = go.AddComponent<CapsuleCollider2D>();
            bodyCollider.size = new Vector2(1.9f, 3.35f);
            bodyCollider.offset = new Vector2(0f, 1.68f);

            var bossHealth = go.AddComponent<Game.Combate.Vida>();
            var healthProperties = new SerializedObject(bossHealth);
            healthProperties.FindProperty("maxHealth").floatValue = 400f;
            healthProperties.FindProperty("destroyOnDeath").boolValue = false;
            healthProperties.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<MinotaurBossController>();

            var hurt = new GameObject("Hurtbox"); hurt.transform.SetParent(go.transform, false);
            var hb = hurt.AddComponent<BoxCollider2D>(); hb.isTrigger = true; hb.size = new Vector2(2.0f, 3.7f); hb.offset = new Vector2(0f, 1.85f);

            var hit = new GameObject("Hitbox_Hammer"); hit.transform.SetParent(go.transform, false);
            var hx = hit.AddComponent<BoxCollider2D>(); hx.isTrigger = true; hx.size = new Vector2(2.6f, 1.15f); hx.offset = new Vector2(-2.2f, 0.5f);
            hx.enabled = false;   // Ataques são resolvidos pelo controlador e usam a direção atual do chefe.

            string prefabPath = root + "/Prefabs/MinotaurBoss.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("MinotaurBoss: clipes, Animator e prefab gerados em " + root);
        }
    }

    [InitializeOnLoad]
    internal static class MinotaurBossAutoBuild
    {
        static MinotaurBossAutoBuild()
        {
            EditorApplication.delayCall += EnsureAssets;
        }

        private static void EnsureAssets()
        {
            string root = "Assets/Art/Characters/Boss/MinotaurBoss";
            bool reimported = false;
            foreach (var animation in BossConfig.Anims)
            {
                string path = root + "/Art/Sprites/MinotaurBoss_" + animation.sheet + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool platformNeedsResize = false;
                foreach (string platform in new[] { "Standalone", "WebGL", "Android", "iPhone" })
                {
                    var settings = importer.GetPlatformTextureSettings(platform);
                    if (settings.overridden && settings.maxTextureSize < 8192) platformNeedsResize = true;
                }
                bool defaultNeedsResize = importer.GetDefaultPlatformTextureSettings().maxTextureSize < 8192;
                if (!platformNeedsResize && !defaultNeedsResize && importer.spritePixelsPerUnit == BossConfig.PPU && importer.spriteImportMode == SpriteImportMode.Multiple)
                    continue;

                BossConfig.ConfigureTexture(importer);
                importer.SaveAndReimport();
                reimported = true;
            }

            string controllerPath = root + "/Animator/MinotaurBoss.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            bool controllerNeedsBuild = controller == null || controller.parameters.Length != 5 || controller.layers.Length == 0;
            if (!controllerNeedsBuild)
            {
                var states = controller.layers[0].stateMachine.states;
                controllerNeedsBuild = states.Length != 6 || controller.layers[0].stateMachine.defaultState == null;
            }

            if (!AssetDatabase.LoadAssetAtPath<GameObject>(root + "/Prefabs/MinotaurBoss.prefab") || reimported || controllerNeedsBuild)
                MinotaurBossBuilder.Build();
        }
    }
}
#endif

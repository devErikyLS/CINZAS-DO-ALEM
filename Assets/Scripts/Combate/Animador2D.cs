using System.Collections.Generic;
using UnityEngine;

namespace Game.Combate
{
    /// <summary>Reproduz sprites horizontais de 128 por 128 pixels dos personagens.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Animador2D : MonoBehaviour
    {
        private const int FrameSize = 128;
        private const float PixelsPerUnit = 128f;

        private sealed class SpriteAnimation
        {
            public Sprite[] Frames;
            public float FramesPerSecond;
            public bool Loop;
        }

        private readonly Dictionary<string, SpriteAnimation> animations = new Dictionary<string, SpriteAnimation>();
        private SpriteRenderer spriteRenderer;
        private SpriteAnimation currentAnimation;
        private string currentName;
        private string attackAnimationName = "Attack_1";
        private float frameTimer;
        private int currentFrameIndex;
        private float oneShotDuration;
        private float oneShotElapsed;
        private Vida damageable;
        private bool playingOneShot;
        private bool isDead;
        private bool wantsToMove;
        private bool isAirborne;

        public void Inicializar(string resourceFolder)
        {
            Inicializar(resourceFolder, "Attack_1", 12f);
        }

        public void Inicializar(string resourceFolder, string attackClipName, float attackFramesPerSecond = 12f)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            ReleaseAnimations();
            attackAnimationName = attackClipName;
            Load(resourceFolder, "Idle", 6f, true);
            Load(resourceFolder, "Walk", 10f, true);
            Load(resourceFolder, "Jump", 10f, true);
            Load(resourceFolder, attackAnimationName, attackFramesPerSecond, false);
            Load(resourceFolder, "Hurt", 12f, false);
            Load(resourceFolder, "Dead", 8f, false);

            Play("Idle");
        }

        public void DefinirDirecao(Vector2 direction)
        {
            if (spriteRenderer == null || Mathf.Abs(direction.x) < 0.01f)
                return;

            spriteRenderer.flipX = direction.x < 0f;
        }

        public void DefinirMovimento(bool moving)
        {
            wantsToMove = moving;
            if (isDead || playingOneShot)
                return;

            PlayLocomotion();
        }

        public void DefinirNoAr(bool airborne)
        {
            isAirborne = airborne;
            if (!isDead && !playingOneShot)
                PlayLocomotion();
        }

        public void ReproduzirAtaque(float duration)
        {
            PlayOneShot(attackAnimationName, duration);
        }

        public void ReproduzirDano()
        {
            PlayOneShot("Hurt", 0.22f);
        }

        public void ReproduzirMorte()
        {
            isDead = true;
            playingOneShot = false;
            Play("Dead");
        }

        public void ReiniciarParaNovaPartida()
        {
            isDead = false;
            playingOneShot = false;
            oneShotElapsed = 0f;
            frameTimer = 0f;
            wantsToMove = false;
            isAirborne = false;
            Play("Idle");
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            damageable = GetComponent<Vida>();
        }

        private void OnEnable()
        {
            if (damageable == null)
                damageable = GetComponent<Vida>();

            if (damageable != null)
            {
                damageable.VidaAlterada += HandleHealthChanged;
                damageable.Morreu += ReproduzirMorte;
            }
        }

        private void OnDisable()
        {
            if (damageable != null)
            {
                damageable.VidaAlterada -= HandleHealthChanged;
                damageable.Morreu -= ReproduzirMorte;
            }
        }

        private void Update()
        {
            if (currentAnimation == null || currentAnimation.Frames.Length == 0)
                return;

            float delta = isDead ? Time.unscaledDeltaTime : Time.deltaTime;
            if (playingOneShot)
            {
                oneShotElapsed += delta;
                if (oneShotElapsed >= oneShotDuration)
                {
                    playingOneShot = false;
                    if (isDead)
                    {
                        spriteRenderer.sprite = currentAnimation.Frames[currentAnimation.Frames.Length - 1];
                        return;
                    }

                    PlayLocomotion();
                    return;
                }
            }

            frameTimer += delta;
            float frameDuration = 1f / Mathf.Max(1f, currentAnimation.FramesPerSecond);
            while (frameTimer >= frameDuration)
            {
                frameTimer -= frameDuration;
                int next = currentFrameIndex + 1;

                if (next >= currentAnimation.Frames.Length)
                {
                    if (!currentAnimation.Loop)
                    {
                        next = currentAnimation.Frames.Length - 1;
                        frameTimer = 0f;
                    }
                    else
                    {
                        next = 0;
                    }
                }

                currentFrameIndex = next;
                spriteRenderer.sprite = currentAnimation.Frames[next];
            }
        }

        private void HandleHealthChanged(float current, float maximum)
        {
            if (!isDead)
                ReproduzirDano();
        }

        private void Load(string folder, string clipName, float framesPerSecond, bool loop)
        {
            Texture2D sheet = Resources.Load<Texture2D>(folder + "/" + clipName);
            if (sheet == null || sheet.width < FrameSize || sheet.height < FrameSize)
                return;

            int frameCount = sheet.width / FrameSize;
            Sprite[] frames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                frames[i] = Sprite.Create(sheet, new Rect(i * FrameSize, 0f, FrameSize, FrameSize),
                    new Vector2(0.5f, 0.5f), PixelsPerUnit);
                frames[i].name = clipName + "_" + i;
            }

            animations[clipName] = new SpriteAnimation
            {
                Frames = frames,
                FramesPerSecond = framesPerSecond,
                Loop = loop
            };
        }

        private void PlayOneShot(string clipName, float duration)
        {
            if (isDead || !animations.ContainsKey(clipName))
                return;

            oneShotDuration = Mathf.Max(0.05f, duration);
            oneShotElapsed = 0f;
            playingOneShot = true;
            Play(clipName);
        }

        private void Play(string clipName)
        {
            if (!animations.TryGetValue(clipName, out SpriteAnimation animation))
                return;

            if (currentName == clipName && currentAnimation == animation)
                return;

            currentName = clipName;
            currentAnimation = animation;
            frameTimer = 0f;
            currentFrameIndex = 0;
            spriteRenderer.sprite = animation.Frames[0];
        }

        private void PlayLocomotion()
        {
            if (isAirborne && animations.ContainsKey("Jump"))
                Play("Jump");
            else
                Play(wantsToMove ? "Walk" : "Idle");
        }

        private void OnDestroy()
        {
            ReleaseAnimations();
        }

        private void ReleaseAnimations()
        {
            foreach (SpriteAnimation animation in animations.Values)
            {
                foreach (Sprite frame in animation.Frames)
                {
                    if (frame != null)
                        Destroy(frame);
                }
            }

            animations.Clear();
        }

    }
}

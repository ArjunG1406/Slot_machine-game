using System.Collections;
using UnityEngine;

namespace SlotGame.Visuals
{
    /// <summary>
    /// Decides which effects play for each game event. SlotMachine reports what happened; this class
    /// turns it into particles, screen shake, light patterns and colour flashes. Every reference is
    /// optional, so a missing effect is skipped instead of breaking a spin.
    /// </summary>
    public sealed class FeedbackDirector : MonoBehaviour
    {
        [SerializeField] private UiParticles particles;
        [SerializeField] private CameraFilter filter;
        [SerializeField] private MarqueeLights marquee;
        [SerializeField] private ScreenShaker shaker;
        [SerializeField] private LeverView lever;
        [SerializeField] private RectTransform machine;

        private static readonly Color Gold = new Color(1f, 0.82f, 0.35f);
        private static readonly Color Hot = new Color(1f, 0.55f, 0.3f);

        private BurstSpec _coins;
        private BurstSpec _fountain;
        private BurstSpec _sparks;
        private BurstSpec _confetti;
        private BurstSpec _dust;
        private BurstSpec _mote;
        private BurstSpec _leverSparks;

        private void Awake()
        {
            MakeSpecs();
        }

        private void Start()
        {
            StartCoroutine(AmbientRoutine());
        }

        // ---- events from SlotMachine ----

        public void OnSpinStarted()
        {
            if (marquee != null) marquee.SetBase(MarqueeMode.Spin);
            if (shaker != null) shaker.Hit(0.12f);
            if (lever != null) Burst(_leverSparks, lever.KnobWorldPosition);
        }

        public void OnReelStopped(Vector3 reelBottomWorld)
        {
            Burst(_dust, reelBottomWorld);
            if (shaker != null) shaker.Hit(0.06f);
        }

        /// <param name="paylineWorld">World position of the winning symbol on each reel.</param>
        public void OnSpinFinished(WinTier tier, Vector3[] paylineWorld)
        {
            if (marquee != null) marquee.SetBase(MarqueeMode.Idle);
            if (tier == WinTier.None || paylineWorld == null || paylineWorld.Length == 0) return;

            for (int i = 0; i < paylineWorld.Length; i++) Burst(_sparks, paylineWorld[i]);
            Vector3 middle = paylineWorld[paylineWorld.Length / 2];

            switch (tier)
            {
                case WinTier.Small:
                    Coins(middle, 18);
                    if (shaker != null) shaker.Hit(0.2f);
                    if (filter != null) filter.Pulse(Gold, 0.18f);
                    if (marquee != null) marquee.Flash(MarqueeMode.Win, 1.8f);
                    break;

                case WinTier.Big:
                    Coins(MachineBottom(), 36);
                    Coins(middle, 14);
                    StartCoroutine(ConfettiRain(1.6f, 5, 0.05f));
                    if (shaker != null) shaker.Hit(0.45f);
                    if (filter != null) filter.Pulse(Hot, 0.3f);
                    if (marquee != null) marquee.Flash(MarqueeMode.Win, 2.5f);
                    break;

                case WinTier.Jackpot:
                    StartCoroutine(JackpotRoutine());
                    break;
            }
        }

        // ---- routines ----

        private IEnumerator JackpotRoutine()
        {
            if (filter != null) filter.Pulse(Gold, 0.55f);
            if (marquee != null) marquee.Flash(MarqueeMode.Jackpot, 3.6f);
            StartCoroutine(ConfettiRain(3.4f, 8, 0.04f));

            float t = 0f;
            float nextShake = 0f;
            var wait = new WaitForSeconds(0.05f);
            while (t < 3f)
            {
                Burst(_fountain, MachineBottom());

                if (t >= nextShake)
                {
                    nextShake += 0.5f;
                    if (shaker != null) shaker.Hit(0.35f);
                    if (filter != null) filter.Pulse(Gold, 0.25f);
                }

                yield return wait;
                t += 0.05f;
            }
        }

        private IEnumerator ConfettiRain(float seconds, int perTick, float tick)
        {
            if (particles == null) yield break;

            Rect layer = particles.LayerRect;
            var wait = new WaitForSeconds(tick);
            float t = 0f;
            while (t < seconds)
            {
                _confetti.Count = perTick;
                _confetti.SpreadX = layer.width / 2f;
                particles.BurstLocal(_confetti, 0f, layer.yMax + 40f);
                yield return wait;
                t += tick;
            }
        }

        // A few drifting gold specks around the machine while nothing is happening.
        private IEnumerator AmbientRoutine()
        {
            var wait = new WaitForSeconds(0.28f);
            while (true)
            {
                if (particles != null && machine != null)
                {
                    Vector2 c = particles.ToLocal(machine.position);
                    _mote.SpreadX = machine.rect.width * 0.6f;
                    _mote.SpreadY = machine.rect.height * 0.5f;
                    particles.BurstLocal(_mote, c.x, c.y);
                }
                yield return wait;
            }
        }

        // ---- helpers ----

        private void Burst(BurstSpec spec, Vector3 world)
        {
            if (particles != null) particles.Burst(spec, world);
        }

        private void Coins(Vector3 world, int count)
        {
            _coins.Count = count;
            Burst(_coins, world);
        }

        private Vector3 MachineBottom()
        {
            if (machine == null) return transform.position;
            return machine.TransformPoint(new Vector3(0f, -machine.rect.height / 2f, 0f));
        }

        private void MakeSpecs()
        {
            _coins = new BurstSpec
            {
                Kind = ParticleKind.Coin, Count = 20, AngleMin = 55f, AngleMax = 125f,
                SpeedMin = 650f, SpeedMax = 1150f, LifeMin = 1.5f, LifeMax = 2.3f,
                SizeMin = 36f, SizeMax = 52f, Gravity = 1900f, Drag = 0.15f, SpinMax = 14f,
                SpreadX = 30f, SpreadY = 10f
            };

            _fountain = new BurstSpec
            {
                Kind = ParticleKind.Coin, Count = 6, AngleMin = 70f, AngleMax = 110f,
                SpeedMin = 900f, SpeedMax = 1500f, LifeMin = 1.6f, LifeMax = 2.4f,
                SizeMin = 36f, SizeMax = 52f, Gravity = 1900f, Drag = 0.12f, SpinMax = 14f,
                SpreadX = 80f, SpreadY = 10f
            };

            _sparks = new BurstSpec
            {
                Kind = ParticleKind.Star, Count = 14, AngleMin = 0f, AngleMax = 360f,
                SpeedMin = 80f, SpeedMax = 260f, LifeMin = 0.6f, LifeMax = 1f,
                SizeMin = 26f, SizeMax = 54f, R = 1f, G = 0.92f, B = 0.55f, Drag = 1.5f,
                SpreadX = 50f, SpreadY = 50f
            };

            _confetti = new BurstSpec
            {
                Kind = ParticleKind.Square, Count = 6, AngleMin = 250f, AngleMax = 290f,
                SpeedMin = 150f, SpeedMax = 300f, LifeMin = 2.6f, LifeMax = 3.6f,
                SizeMin = 16f, SizeMax = 26f, Gravity = 120f, Drag = 0.4f, SpinMax = 8f,
                Palette = new[]
                {
                    1f, 0.35f, 0.40f,
                    1f, 0.82f, 0.30f,
                    0.4f, 0.85f, 1f,
                    0.6f, 1f, 0.5f,
                    0.85f, 0.5f, 1f
                }
            };

            _dust = new BurstSpec
            {
                Kind = ParticleKind.Soft, Count = 7, AngleMin = 0f, AngleMax = 180f,
                SpeedMin = 60f, SpeedMax = 160f, LifeMin = 0.4f, LifeMax = 0.7f,
                SizeMin = 50f, SizeMax = 90f, R = 0.9f, G = 0.85f, B = 0.75f, A = 0.35f,
                Drag = 2f, SpreadX = 70f, SpreadY = 6f
            };

            _mote = new BurstSpec
            {
                Kind = ParticleKind.Soft, Count = 1, AngleMin = 80f, AngleMax = 100f,
                SpeedMin = 15f, SpeedMax = 35f, LifeMin = 3f, LifeMax = 5f,
                SizeMin = 8f, SizeMax = 16f, R = 1f, G = 0.85f, B = 0.45f, A = 0.5f
            };

            _leverSparks = new BurstSpec
            {
                Kind = ParticleKind.Star, Count = 10, AngleMin = 0f, AngleMax = 360f,
                SpeedMin = 150f, SpeedMax = 380f, LifeMin = 0.4f, LifeMax = 0.7f,
                SizeMin = 30f, SizeMax = 60f, R = 1f, G = 0.5f, B = 0.4f, Drag = 2f
            };
        }
    }
}

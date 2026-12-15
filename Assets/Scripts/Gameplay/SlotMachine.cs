using System;
using System.Collections;
using SlotGame.Data;
using SlotGame.Hud;
using SlotGame.Visuals;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Runs one spin from start to finish: debit, decide the outcome, animate the reels,
    /// check the payline, pay out. It coordinates only; odds, payouts and scroll math live
    /// in the Core classes, and the effects live in FeedbackDirector.
    /// A spin starts when the lever is pulled (or Space is pressed).
    /// </summary>
    public sealed class SlotMachine : MonoBehaviour
    {
        [SerializeField] private SlotConfig config;
        [SerializeField] private ReelController[] reels;
        [SerializeField] private HudView hud;
        [SerializeField] private LeverView lever;
        [SerializeField] private Button restartButton;
        [SerializeField] private FeedbackDirector feedback;

        [Header("Optional audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip spinClip;
        [SerializeField] private AudioClip stopClip;
        [SerializeField] private AudioClip winClip;

        private CreditWallet _wallet;
        private SymbolPicker _picker;
        private WinEvaluator _evaluator;
        private IRng _outcomeRng;
        private IRng _cosmeticRng;
        private bool _ready;
        private bool _spinning;

        /// <summary>Raised after the last reel settles and any payout is credited.</summary>
        public event Action<SpinResult> SpinCompleted;

        public CreditWallet Wallet { get { return _wallet; } }

        private void Awake()
        {
            string error = null;
            if (config == null || !config.Validate(out error))
            {
                Debug.LogError("Slot machine setup problem: " + (config == null ? "no SlotConfig assigned." : error));
                return;
            }

            if (reels == null || reels.Length != config.ReelCount)
            {
                Debug.LogError("The scene has " + (reels == null ? 0 : reels.Length) + " reels but SlotConfig asks for "
                               + config.ReelCount + ". Run Slot Game > Build Project to rebuild the scene.");
                return;
            }

            if (hud == null || lever == null || restartButton == null)
            {
                Debug.LogError("The scene is missing the HUD, the lever or the restart button. Run Slot Game > Rebuild Everything.");
                return;
            }

            _wallet = new CreditWallet(config.StartCredits);
            _picker = new SymbolPicker(config.BuildWeights());
            _evaluator = new WinEvaluator(config.BuildMultipliers());

            _outcomeRng = CreateOutcomeRng();
            _cosmeticRng = new RngService(); // separate stream: animation never touches the outcome sequence
            _ready = true;
        }

        private void Start()
        {
            if (!_ready) return;

            Func<int> filler = () => _picker.Pick(_cosmeticRng);
            int[][] resting = OutcomeBuilder.Build(reels.Length, _picker, _cosmeticRng, _cosmeticRng);
            for (int i = 0; i < reels.Length; i++) reels[i].Initialize(config, filler, resting[i]);

            hud.Bind(_wallet, config);
            lever.Pulled += Spin;
            restartButton.onClick.AddListener(Restart);
            RefreshControls();
        }

        private void OnDestroy()
        {
            if (lever != null) lever.Pulled -= Spin;
            if (restartButton != null) restartButton.onClick.RemoveListener(Restart);
        }

        private void Update()
        {
            if (_ready && KeyInput.SpacePressed()) lever.PullAuto();
        }

        /// <summary>Starts a spin. Ignored while reels are moving or when the balance is below the bet.</summary>
        public void Spin()
        {
            if (!_ready || _spinning) return;
            if (!_wallet.TryDebit(config.Bet)) return;
            StartCoroutine(SpinRoutine());
        }

        private void Restart()
        {
            if (!_ready || _spinning) return;
            _wallet.Reset(config.StartCredits);
            hud.SetLastWin(0);
            RefreshControls();
        }

        private IEnumerator SpinRoutine()
        {
            _spinning = true;
            RefreshControls();
            hud.HideBanner();
            if (feedback != null) feedback.OnSpinStarted();

            // The result is fixed here, before anything moves.
            int[][] outcome = OutcomeBuilder.Build(reels.Length, _picker, _outcomeRng, _cosmeticRng);

            Play(spinClip);
            var running = new Coroutine[reels.Length];
            for (int i = 0; i < reels.Length; i++)
            {
                float seconds = config.SpinDuration + i * config.ReelStagger;
                running[i] = StartCoroutine(reels[i].Spin(outcome[i], seconds));
            }

            for (int i = 0; i < reels.Length; i++)
            {
                yield return running[i];
                Play(stopClip);
                if (feedback != null) feedback.OnReelStopped(reels[i].BottomWorldPosition);
            }

            var line = new int[reels.Length];
            var positions = new Vector3[reels.Length];
            for (int i = 0; i < reels.Length; i++)
            {
                line[i] = outcome[i][OutcomeBuilder.PaylineRow];
                positions[i] = reels[i].PaylineWorldPosition;
            }
            SpinResult result = _evaluator.Evaluate(line, config.Bet);

            WinTier tier = WinTiers.FromMultiplier(result.IsWin ? result.Multiplier : 0,
                                                   config.BigWinMultiplier, config.JackpotMultiplier);
            if (result.IsWin)
            {
                _wallet.Credit(result.Payout);
                for (int i = 0; i < reels.Length; i++) reels[i].Highlight();
                hud.ShowWin(result.Payout, result.Multiplier, tier);
                Play(winClip);
            }
            hud.SetLastWin(result.Payout);
            if (feedback != null) feedback.OnSpinFinished(tier, positions);

            _spinning = false;
            RefreshControls();

            Action<SpinResult> handler = SpinCompleted;
            if (handler != null) handler(result);
        }

        private void RefreshControls()
        {
            bool canAfford = _wallet.Balance >= config.Bet;
            lever.SetLocked(_spinning || !canAfford);
            hud.SetHint(!_spinning && canAfford);
            hud.ShowOutOfCredits(!_spinning && !canAfford);
        }

        private IRng CreateOutcomeRng()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (config.ForcedSeed != 0) return new RngService(config.ForcedSeed);
#endif
            return new RngService();
        }

        private void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SlotGame.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Hud
{
    /// <summary>Credits, bet, last win, pay table, win banner and the out-of-credits panel.</summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private Text creditsText;
        [SerializeField] private Text betText;
        [SerializeField] private Text lastWinText;
        [SerializeField] private Text payTableText;
        [SerializeField] private CanvasGroup bannerGroup;
        [SerializeField] private Text bannerText;
        [SerializeField] private GameObject outOfCreditsPanel;
        [SerializeField] private Text hintText;

        private const float CountUpSeconds = 0.5f;
        private const float PopSeconds = 0.4f;
        private const float BannerHoldSeconds = 1.5f;
        private const float BannerFadeSeconds = 0.4f;

        private CreditWallet _wallet;
        private int _shownCredits;
        private Coroutine _countUp;
        private Coroutine _banner;

        public void Bind(CreditWallet wallet, SlotConfig config)
        {
            if (_wallet != null) _wallet.BalanceChanged -= OnBalanceChanged;
            _wallet = wallet;
            _wallet.BalanceChanged += OnBalanceChanged;

            _shownCredits = wallet.Balance;
            creditsText.text = "CREDITS  " + _shownCredits;
            betText.text = "BET  " + config.Bet;
            lastWinText.text = "LAST WIN  0";
            payTableText.text = BuildPayTable(config);
            HideBanner();
            ShowOutOfCredits(false);
        }

        private void OnDestroy()
        {
            if (_wallet != null) _wallet.BalanceChanged -= OnBalanceChanged;
        }

        public void SetLastWin(int amount)
        {
            lastWinText.text = "LAST WIN  " + amount;
        }

        public void ShowOutOfCredits(bool visible)
        {
            outOfCreditsPanel.SetActive(visible);
        }

        public void HideBanner()
        {
            if (_banner != null) StopCoroutine(_banner);
            _banner = null;
            bannerGroup.alpha = 0f;
        }

        public void SetHint(bool visible)
        {
            if (hintText != null) hintText.gameObject.SetActive(visible);
        }

        public void ShowWin(int payout, int multiplier, WinTier tier)
        {
            HideBanner();

            string label = tier == WinTier.Jackpot ? "JACKPOT" : (tier == WinTier.Big ? "BIG WIN" : "WIN");
            bannerText.text = label + "  +" + payout + "   (x" + multiplier + ")";
            bannerText.fontSize = tier == WinTier.Jackpot ? 100 : (tier == WinTier.Big ? 82 : 64);
            bannerText.color = tier == WinTier.Jackpot ? new Color(1f, 0.45f, 0.85f)
                             : (tier == WinTier.Big ? new Color(1f, 0.6f, 0.25f) : new Color(1f, 0.84f, 0.31f));

            _banner = StartCoroutine(BannerRoutine());
        }

        private void OnBalanceChanged(int oldBalance, int newBalance)
        {
            if (_countUp != null) StopCoroutine(_countUp);
            _countUp = null;

            if (newBalance > oldBalance && isActiveAndEnabled)
            {
                _countUp = StartCoroutine(CountUpRoutine(_shownCredits, newBalance));
            }
            else
            {
                _shownCredits = newBalance;
                creditsText.text = "CREDITS  " + newBalance;
            }
        }

        private IEnumerator CountUpRoutine(int from, int to)
        {
            float t = 0f;
            while (t < CountUpSeconds)
            {
                t += Time.deltaTime;
                float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / CountUpSeconds));
                _shownCredits = Mathf.RoundToInt(Mathf.Lerp(from, to, eased));
                creditsText.text = "CREDITS  " + _shownCredits;
                yield return null;
            }
            _shownCredits = to;
            creditsText.text = "CREDITS  " + to;
            _countUp = null;
        }

        private IEnumerator BannerRoutine()
        {
            Transform banner = bannerGroup.transform;
            bannerGroup.alpha = 1f;

            float t = 0f;
            while (t < PopSeconds)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(0.6f, 1f, EaseOutBack(Mathf.Clamp01(t / PopSeconds)));
                banner.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            banner.localScale = Vector3.one;

            yield return new WaitForSeconds(BannerHoldSeconds);

            t = 0f;
            while (t < BannerFadeSeconds)
            {
                t += Time.deltaTime;
                bannerGroup.alpha = 1f - Mathf.Clamp01(t / BannerFadeSeconds);
                yield return null;
            }
            bannerGroup.alpha = 0f;
            _banner = null;
        }

        private static float EaseOutBack(float u)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = u - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        private static string BuildPayTable(SlotConfig config)
        {
            var rows = new List<KeyValuePair<string, int>>();
            for (int i = 0; i < config.Symbols.Count; i++)
            {
                SymbolData s = config.Symbols[i];
                rows.Add(new KeyValuePair<string, int>(s.Id, config.PayTable.GetMultiplier(s.Id)));
            }
            rows.Sort((a, b) => b.Value.CompareTo(a.Value));

            var sb = new StringBuilder();
            sb.AppendLine("PAYS  (" + config.ReelCount + " in a row)");
            foreach (KeyValuePair<string, int> row in rows)
                sb.AppendLine(row.Key + "   x" + row.Value + "  =  " + (row.Value * config.Bet));
            return sb.ToString();
        }
    }
}

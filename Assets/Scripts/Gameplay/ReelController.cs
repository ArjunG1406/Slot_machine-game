using System;
using System.Collections;
using SlotGame.Data;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Puts one reel on screen. All scroll math lives in ReelMotion; this class creates the five
    /// cells, feeds the motion the frame time, and copies positions and sprites onto the cells.
    /// The reel object needs a RectMask2D so only the three middle cells show.
    /// </summary>
    public sealed class ReelController : MonoBehaviour
    {
        [SerializeField] private SymbolView cellPrefab;

        private ReelMotion _motion;
        private SymbolView[] _cells;
        private RectTransform[] _cellRects;
        private SymbolData[] _symbols;
        private int _shownVersion = -1;

        public bool IsSpinning { get { return _motion != null && _motion.IsSpinning; } }

        /// <summary>World position of the symbol on the payline (the middle row).</summary>
        public Vector3 PaylineWorldPosition { get { return _cellRects[ReelMotion.PaylineCell].position; } }

        /// <summary>World position of the bottom edge of the reel window, centred.</summary>
        public Vector3 BottomWorldPosition
        {
            get
            {
                var rect = (RectTransform)transform;
                return rect.TransformPoint(new Vector3(0f, -rect.rect.height / 2f, 0f));
            }
        }

        /// <param name="initialRows">Symbol indices at rest: top, middle, bottom.</param>
        /// <param name="filler">Returns a random symbol index for cells that scroll past unseen.</param>
        public void Initialize(SlotConfig config, Func<int> filler, int[] initialRows)
        {
            _symbols = new SymbolData[config.Symbols.Count];
            for (int i = 0; i < _symbols.Length; i++) _symbols[i] = config.Symbols[i];

            var settings = new ReelMotionSettings
            {
                CellSize = SlotLayout.CellSize,
                Speed = config.SpinSpeed,
                WindUpTime = config.WindUpTime,
                WindUpDistance = config.WindUpDistance,
                SettleTime = config.SettleTime,
                Overshoot = config.Overshoot
            };
            _motion = new ReelMotion(settings, filler, initialRows);

            var self = (RectTransform)transform;
            self.sizeDelta = new Vector2(SlotLayout.CellSize, SlotLayout.CellSize * ReelMotion.Rows);

            _cells = new SymbolView[ReelMotion.CellCount];
            _cellRects = new RectTransform[ReelMotion.CellCount];
            for (int k = 0; k < ReelMotion.CellCount; k++)
            {
                SymbolView cell = cellPrefab != null
                    ? Instantiate(cellPrefab, transform)
                    : SymbolView.Create(transform, SlotLayout.CellSize, 12f);
                cell.name = "Cell" + k;
                var rect = (RectTransform)cell.transform;
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(SlotLayout.CellSize, SlotLayout.CellSize);
                _cells[k] = cell;
                _cellRects[k] = rect;
            }

            Apply();
        }

        /// <summary>Spins and lands on the given symbols. Runs until the reel has fully settled.</summary>
        /// <param name="result">Symbol indices to land on: top, middle, bottom.</param>
        public IEnumerator Spin(int[] result, float spinSeconds)
        {
            ClearHighlight();
            _motion.Start(result, spinSeconds);
            while (_motion.IsSpinning)
            {
                _motion.Update(Time.deltaTime);
                Apply();
                yield return null;
            }
            Apply();
        }

        /// <summary>Pulses the symbol on the payline.</summary>
        public void Highlight()
        {
            _cells[ReelMotion.PaylineCell].StartPulse();
        }

        public void ClearHighlight()
        {
            for (int k = 0; k < _cells.Length; k++) _cells[k].StopPulse();
        }

        private void Apply()
        {
            for (int k = 0; k < _cellRects.Length; k++)
                _cellRects[k].anchoredPosition = new Vector2(0f, _motion.CellCenterY(k));

            if (_motion.Version == _shownVersion) return;
            _shownVersion = _motion.Version;
            for (int k = 0; k < _cells.Length; k++) _cells[k].SetSymbol(_symbols[_motion.GetCell(k)]);
        }
    }
}

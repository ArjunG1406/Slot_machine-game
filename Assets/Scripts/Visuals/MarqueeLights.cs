using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Visuals
{
    /// <summary>
    /// A ring of bulbs along the machine frame. They breathe at rest, chase while the reels spin,
    /// and blink on a win. Put it on a RectTransform with a centred pivot whose size is the outline
    /// the bulbs should follow.
    /// </summary>
    public sealed class MarqueeLights : MonoBehaviour
    {
        [SerializeField] private float spacing = 46f;
        [SerializeField] private float bulbSize = 18f;

        private int _count;
        private Image[] _core;
        private Image[] _halo;
        private MarqueeMode _base = MarqueeMode.Idle;
        private MarqueeMode _override = MarqueeMode.Idle;
        private float _overrideUntil = -1f;
        private float _time;

        private static readonly Color Off = new Color(0.35f, 0.26f, 0.12f, 1f);
        private static readonly Color On = new Color(1f, 0.93f, 0.62f, 1f);

        private void Awake()
        {
            Build();
        }

        /// <summary>The steady mode: Idle or Spin.</summary>
        public void SetBase(MarqueeMode mode)
        {
            _base = mode;
        }

        /// <summary>Shows a mode (usually Win or Jackpot) for a few seconds, then falls back to the base mode.</summary>
        public void Flash(MarqueeMode mode, float seconds)
        {
            _override = mode;
            _overrideUntil = _time + seconds;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            MarqueeMode mode = _time < _overrideUntil ? _override : _base;

            for (int i = 0; i < _count; i++)
            {
                float b = MarqueePattern.Brightness(i, _count, _time, mode);
                Color tint = mode == MarqueeMode.Jackpot
                    ? Color.HSVToRGB((i * 0.07f + _time * 0.3f) % 1f, 0.55f, 1f)
                    : On;

                _core[i].color = Color.Lerp(Off, tint, b);
                _halo[i].color = new Color(tint.r, tint.g, tint.b, b * 0.55f);
            }
        }

        private void Build()
        {
            var rect = (RectTransform)transform;
            float width = rect.sizeDelta.x;
            float height = rect.sizeDelta.y;

            int count = Mathf.Max(8, Mathf.RoundToInt(2f * (width + height) / spacing));
            _count = count - (count % 2); // an even count keeps the alternating blink in step all the way round

            var xs = new float[_count];
            var ys = new float[_count];
            MarqueePattern.Positions(width, height, _count, xs, ys);

            _core = new Image[_count];
            _halo = new Image[_count];
            for (int i = 0; i < _count; i++)
            {
                _halo[i] = NewBulb("Halo" + i, rect, xs[i], ys[i], bulbSize * 2.6f);
                _core[i] = NewBulb("Bulb" + i, rect, xs[i], ys[i], bulbSize);
            }
        }

        private static Image NewBulb(string name, Transform parent, float x, float y, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(size, size);

            var image = go.GetComponent<Image>();
            image.sprite = GeneratedSprites.Get(SpriteKind.Soft);
            image.raycastTarget = false;
            return image;
        }
    }
}

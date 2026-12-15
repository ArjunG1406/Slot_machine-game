using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Visuals
{
    /// <summary>
    /// A screen-wide look applied over the whole picture: warm colour grade, soft centre glow,
    /// darkened corners (vignette), light film grain, and a colour flash that wins can trigger.
    /// It is built from images on the canvas, so it needs no package and works in every render
    /// pipeline. Put it on a full-screen RectTransform that is the last child of the canvas.
    /// Press F in play mode to switch it off and on.
    /// </summary>
    public sealed class CameraFilter : MonoBehaviour
    {
        [SerializeField] private bool onAtStart = true;
        [SerializeField, Range(0f, 1f)] private float vignette = 0.85f;
        [SerializeField, Range(0f, 0.3f)] private float warmTint = 0.07f;
        [SerializeField, Range(0f, 0.3f)] private float centerGlow = 0.06f;
        [SerializeField, Range(0f, 0.2f)] private float grain = 0.05f;

        private GameObject _content;
        private Image _vignetteImage;
        private Image _flashImage;
        private Image _grainImage;
        private Sprite[] _noise;
        private Color _flashColor = Color.white;
        private float _flash;
        private float _grainTimer;
        private int _grainFrame;
        private float _time;

        public bool IsOn { get { return _content != null && _content.activeSelf; } }

        private void Awake()
        {
            Build();
            SetOn(onAtStart);
        }

        public void SetOn(bool on)
        {
            if (_content != null) _content.SetActive(on);
        }

        public void Toggle()
        {
            SetOn(!IsOn);
        }

        /// <summary>Flashes a colour from the centre of the screen. Strength is the starting opacity.</summary>
        public void Pulse(Color color, float strength)
        {
            _flashColor = color;
            _flash = Mathf.Max(_flash, Mathf.Clamp01(strength));
        }

        private void Update()
        {
            if (SlotGame.Gameplay.KeyInput.FilterTogglePressed()) Toggle();
            if (!IsOn) return;

            float dt = Time.deltaTime;
            _time += dt;

            _flash = Mathf.MoveTowards(_flash, 0f, dt * 1.8f);
            _flashImage.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flash);

            // The corners breathe a little, and darken further during a flash.
            float breathing = 1f + 0.04f * Mathf.Sin(_time * 0.8f);
            _vignetteImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01(vignette * breathing + _flash * 0.15f));

            _grainTimer += dt;
            if (_grainTimer >= 1f / 12f)
            {
                _grainTimer = 0f;
                _grainFrame = (_grainFrame + 1) % _noise.Length;
                _grainImage.sprite = _noise[_grainFrame];
            }
        }

        private void Build()
        {
            var self = (RectTransform)transform;
            Stretch(self);

            _content = new GameObject("Content", typeof(RectTransform));
            _content.transform.SetParent(transform, false);
            Stretch((RectTransform)_content.transform);

            Transform parent = _content.transform;
            NewLayer("Glow", parent, SpriteKind.Veil, new Color(1f, 0.92f, 0.75f, centerGlow));
            NewLayer("Tint", parent, SpriteKind.Square, new Color(1f, 0.78f, 0.5f, warmTint));
            _flashImage = NewLayer("Flash", parent, SpriteKind.Veil, new Color(1f, 1f, 1f, 0f));
            _vignetteImage = NewLayer("Vignette", parent, SpriteKind.Vignette, new Color(1f, 1f, 1f, vignette));

            _noise = new[]
            {
                GeneratedSprites.Get(SpriteKind.Noise0),
                GeneratedSprites.Get(SpriteKind.Noise1),
                GeneratedSprites.Get(SpriteKind.Noise2)
            };
            _grainImage = NewLayer("Grain", parent, SpriteKind.Noise0, new Color(1f, 1f, 1f, grain));
            _grainImage.type = Image.Type.Tiled;
        }

        private static Image NewLayer(string name, Transform parent, SpriteKind kind, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);
            var image = go.GetComponent<Image>();
            image.sprite = GeneratedSprites.Get(kind);
            image.color = color;
            image.raycastTarget = false; // the filter must never block clicks
            return image;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}

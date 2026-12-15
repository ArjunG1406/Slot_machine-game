using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Visuals
{
    /// <summary>
    /// Draws a ParticleSim with a pool of UI images, so particles sit inside the canvas and follow
    /// its draw order. Put it on a full-stage RectTransform with a centred pivot. Positions are in
    /// the local space of that rectangle, y up.
    /// </summary>
    public sealed class UiParticles : MonoBehaviour
    {
        [SerializeField] private int capacity = 500;

        private ParticleSim _sim;
        private RectTransform _layer;
        private RectTransform[] _rects;
        private Image[] _images;
        private bool[] _active;
        private ParticleKind[] _shownKind;
        private IRng _rng;

        public Rect LayerRect { get { return _layer.rect; } }
        public int AliveCount { get { return _sim.AliveCount; } }

        private void Awake()
        {
            _layer = (RectTransform)transform;
            _sim = new ParticleSim(capacity);
            _rng = new RngService();

            _rects = new RectTransform[capacity];
            _images = new Image[capacity];
            _active = new bool[capacity];
            _shownKind = new ParticleKind[capacity];

            for (int i = 0; i < capacity; i++)
            {
                var go = new GameObject("P" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_layer, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                var image = go.GetComponent<Image>();
                image.raycastTarget = false;
                go.SetActive(false);
                _rects[i] = rt;
                _images[i] = image;
            }
        }

        /// <summary>Converts a world position to this layer's local space.</summary>
        public Vector2 ToLocal(Vector3 world)
        {
            Vector3 local = _layer.InverseTransformPoint(world);
            return new Vector2(local.x, local.y);
        }

        public void Burst(BurstSpec spec, Vector3 worldPosition)
        {
            Vector2 p = ToLocal(worldPosition);
            ParticleBurst.Emit(_sim, _rng, spec, p.x, p.y);
        }

        public void BurstLocal(BurstSpec spec, float x, float y)
        {
            ParticleBurst.Emit(_sim, _rng, spec, x, y);
        }

        public void Clear()
        {
            _sim.Clear();
        }

        private void LateUpdate()
        {
            _sim.Update(Time.deltaTime);

            for (int i = 0; i < capacity; i++)
            {
                if (!_sim.Alive[i])
                {
                    if (_active[i])
                    {
                        _rects[i].gameObject.SetActive(false);
                        _active[i] = false;
                    }
                    continue;
                }

                if (!_active[i])
                {
                    _rects[i].gameObject.SetActive(true);
                    _active[i] = true;
                    _shownKind[i] = (ParticleKind)(-1);
                }
                Draw(i);
            }
        }

        private void Draw(int i)
        {
            ParticleKind kind = _sim.Kind[i];
            Image image = _images[i];
            RectTransform rt = _rects[i];

            if (_shownKind[i] != kind)
            {
                image.sprite = GeneratedSprites.Get(SpriteFor(kind));
                _shownKind[i] = kind;
            }

            float progress = _sim.Progress(i);
            float size = _sim.Size[i];
            float sx = 1f, sy = 1f;
            float height = size;
            float rotation = _sim.Rot[i] * Mathf.Rad2Deg;

            switch (kind)
            {
                case ParticleKind.Star:
                    sx = sy = 0.3f + 0.7f * Mathf.Sin(progress * Mathf.PI);
                    break;
                case ParticleKind.Coin:
                    sx = Mathf.Max(0.12f, Mathf.Abs(Mathf.Cos(_sim.Rot[i]))); // spinning edge-on
                    rotation = 0f;
                    break;
                case ParticleKind.Square:
                    height = size * 0.6f;
                    sy = Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(_sim.Rot[i] * 0.7f + 1f))); // fluttering
                    break;
                case ParticleKind.Soft:
                    sx = sy = 0.6f + 0.8f * progress;
                    break;
            }

            rt.sizeDelta = new Vector2(size, height);
            rt.anchoredPosition = new Vector2(_sim.X[i], _sim.Y[i]);
            rt.localScale = new Vector3(sx, sy, 1f);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotation);
            image.color = new Color(_sim.R[i], _sim.G[i], _sim.B[i], _sim.Alpha(i));
        }

        private static SpriteKind SpriteFor(ParticleKind kind)
        {
            switch (kind)
            {
                case ParticleKind.Star: return SpriteKind.Star;
                case ParticleKind.Coin: return SpriteKind.Coin;
                case ParticleKind.Square: return SpriteKind.Square;
                default: return SpriteKind.Soft;
            }
        }
    }
}

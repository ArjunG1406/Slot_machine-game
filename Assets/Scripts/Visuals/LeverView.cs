using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.Visuals
{
    /// <summary>
    /// The pull handle. Put this on an empty RectTransform: that point is the pivot the arm swings around.
    /// The bracket, arm, hub and knob are drawn in code. Grab the knob and pull it down, or click it, or call PullAuto().
    /// Pulled fires once when the handle is far enough down.
    /// </summary>
    public sealed class LeverView : MonoBehaviour
    {
        [SerializeField] private float armLength = 270f;
        [SerializeField] private float restAngle = 60f;     // degrees from the +x axis; 60 points up and to the right
        [SerializeField] private float pulledAngle = -60f;  // pulled down and to the right
        [SerializeField] private float bracketLength = 130f;

        private const float ClickMovePixels = 12f;

        private LeverModel _model;
        private RectTransform _root;
        private RectTransform _arm;
        private RectTransform _knob;
        private Image _halo;
        private bool _holding;
        private bool _moved;
        private Vector2 _grabScreen;
        private float _time;
        private float _punch;
        private float _haloAlpha;

        /// <summary>Raised when the handle passes the trigger point.</summary>
        public event Action Pulled;

        public bool Locked { get { return _model != null && _model.Locked; } }

        /// <summary>Where the knob is right now, in world space.</summary>
        public Vector3 KnobWorldPosition
        {
            get { return _knob != null ? _knob.position : transform.position; }
        }

        private void Awake()
        {
            _root = (RectTransform)transform;
            _model = new LeverModel(restAngle, pulledAngle);
            _model.Triggered += OnTriggered;
            Build();
            ApplyPose();
        }

        private void OnDestroy()
        {
            if (_model != null) _model.Triggered -= OnTriggered;
        }

        public void SetLocked(bool locked)
        {
            if (_model != null) _model.SetLocked(locked);
        }

        /// <summary>Pulls the handle without the pointer. Returns false while it is locked or already moving.</summary>
        public bool PullAuto()
        {
            return _model != null && _model.AutoPull();
        }

        // ---- pointer input, called by LeverKnobHandle ----

        public void KnobDown(PointerEventData e)
        {
            if (!_model.Grab()) return;
            _holding = true;
            _moved = false;
            _grabScreen = e.position;
        }

        public void KnobDrag(PointerEventData e)
        {
            if (!_holding) return;
            if ((e.position - _grabScreen).sqrMagnitude > ClickMovePixels * ClickMovePixels) _moved = true;

            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, e.position, e.pressEventCamera, out local)) return;

            float angle = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
            _model.DragTo(Mathf.Clamp(angle, pulledAngle, restAngle));
        }

        public void KnobUp(PointerEventData e)
        {
            if (!_holding) return;
            _holding = false;

            _model.Release();
            if (!_moved) _model.AutoPull(); // a plain click pulls the handle by itself
        }

        // ---- animation ----

        private void Update()
        {
            float dt = Time.deltaTime;
            _time += dt;
            _model.Update(dt);
            ApplyPose();

            bool ready = !_model.Locked && _model.State == LeverState.Rest;
            float targetAlpha = ready ? 0.35f + 0.25f * (0.5f + 0.5f * Mathf.Sin(_time * 4f)) : 0f;
            _haloAlpha = Mathf.MoveTowards(_haloAlpha, targetAlpha, dt * 2f);
            _halo.color = new Color(1f, 0.35f, 0.3f, _haloAlpha);
            float haloScale = 1f + (ready ? 0.1f * Mathf.Sin(_time * 4f) : 0f);
            _halo.rectTransform.localScale = new Vector3(haloScale, haloScale, 1f);

            _punch = Mathf.MoveTowards(_punch, 0f, dt * 2.5f);
            float s = 1f + _punch;
            _knob.localScale = new Vector3(s, s, 1f);
        }

        private void ApplyPose()
        {
            // The arm is drawn pointing up, so an angle measured from +x needs 90 degrees taken off.
            _arm.localRotation = Quaternion.Euler(0f, 0f, _model.Angle - 90f);
            _knob.localRotation = Quaternion.Inverse(_arm.localRotation); // keeps the ball's highlight upright
        }

        private void OnTriggered()
        {
            _punch = 0.28f;
            Action handler = Pulled;
            if (handler != null) handler();
        }

        // ---- drawing ----

        private void Build()
        {
            // Bracket from the machine to the pivot.
            Image bracket = NewImage("Bracket", _root, SpriteKind.Rounded, new Color(0.45f, 0.33f, 0.10f), true);
            Place(bracket.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-bracketLength / 2f, 0f), new Vector2(bracketLength, 34f));

            // Arm: pivot at its bottom end so it swings around the lever origin.
            Image arm = NewImage("Arm", _root, SpriteKind.Rounded, new Color(0.82f, 0.84f, 0.90f), true);
            _arm = arm.rectTransform;
            Place(_arm, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(22f, armLength));

            Image stripe = NewImage("Highlight", _arm, SpriteKind.Rounded, new Color(1f, 1f, 1f, 0.55f), true);
            // Children are anchored to the arm's centre, which sits half an arm length above the pivot.
            Place(stripe.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-4f, 0f), new Vector2(6f, armLength - 24f));

            _halo = NewImage("Halo", _arm, SpriteKind.Soft, new Color(1f, 0.35f, 0.3f, 0f), false);
            Place(_halo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, armLength / 2f), new Vector2(190f, 190f));

            Image knob = NewImage("Knob", _arm, SpriteKind.Ball, Color.white, false);
            knob.raycastTarget = true;
            _knob = knob.rectTransform;
            Place(_knob, new Vector2(0.5f, 0.5f), new Vector2(0f, armLength / 2f), new Vector2(104f, 104f));
            knob.gameObject.AddComponent<LeverKnobHandle>().Init(this);

            // Hub over the base of the arm.
            Image hub = NewImage("Hub", _root, SpriteKind.Coin, Color.white, false);
            Place(hub.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78f, 78f));
        }

        private static Image NewImage(string name, Transform parent, SpriteKind kind, Color color, bool sliced)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = GeneratedSprites.Get(kind);
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Place(RectTransform rt, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }
    }
}

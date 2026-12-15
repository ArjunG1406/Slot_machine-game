using UnityEngine;

namespace SlotGame.Visuals
{
    /// <summary>Shakes the RectTransform it sits on. Call Hit with a strength from 0 to 1.</summary>
    public sealed class ScreenShaker : MonoBehaviour
    {
        private RectTransform _target;
        private Vector2 _basePosition;
        private readonly ShakeModel _shake = new ShakeModel();

        private void Awake()
        {
            _target = (RectTransform)transform;
            _basePosition = _target.anchoredPosition;
        }

        public void Hit(float strength)
        {
            _shake.AddTrauma(strength);
        }

        private void LateUpdate()
        {
            _shake.Update(Time.deltaTime);
            _target.anchoredPosition = _basePosition + new Vector2(_shake.OffsetX, _shake.OffsetY);
            _target.localRotation = Quaternion.Euler(0f, 0f, _shake.Angle);
        }
    }
}

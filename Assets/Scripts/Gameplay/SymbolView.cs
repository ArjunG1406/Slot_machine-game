using System.Collections;
using SlotGame.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>One cell of a reel: shows a sprite, and can pulse to mark a win.</summary>
    public sealed class SymbolView : MonoBehaviour
    {
        [SerializeField] private Image icon;

        private Coroutine _pulse;

        /// <summary>Builds a cell entirely in code. Used when no cell prefab is assigned.</summary>
        public static SymbolView Create(Transform parent, float size, float padding)
        {
            var root = new GameObject("Cell", typeof(RectTransform), typeof(SymbolView));
            root.transform.SetParent(parent, false);
            ((RectTransform)root.transform).sizeDelta = new Vector2(size, size);

            var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(root.transform, false);
            var iconRect = (RectTransform)iconObject.transform;
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(padding, padding);
            iconRect.offsetMax = new Vector2(-padding, -padding);

            var image = iconObject.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;

            var view = root.GetComponent<SymbolView>();
            view.icon = image;
            return view;
        }

        public void SetSymbol(SymbolData symbol)
        {
            Sprite sprite = symbol != null ? symbol.Sprite : null;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }

        public void StartPulse()
        {
            StopPulse();
            if (isActiveAndEnabled) _pulse = StartCoroutine(PulseRoutine());
        }

        public void StopPulse()
        {
            if (_pulse != null) StopCoroutine(_pulse);
            _pulse = null;
            transform.localScale = Vector3.one;
        }

        private IEnumerator PulseRoutine()
        {
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                float s = 1f + 0.12f * (0.5f - 0.5f * Mathf.Cos(t * 8f)); // starts at 1, peaks at 1.12
                transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
        }
    }
}

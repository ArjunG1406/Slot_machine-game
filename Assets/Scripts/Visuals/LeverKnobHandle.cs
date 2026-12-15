using UnityEngine;
using UnityEngine.EventSystems;

namespace SlotGame.Visuals
{
    /// <summary>Sits on the lever knob and forwards pointer events to the LeverView.</summary>
    public sealed class LeverKnobHandle : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private LeverView _view;

        public void Init(LeverView view)
        {
            _view = view;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_view != null) _view.KnobDown(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_view != null) _view.KnobDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_view != null) _view.KnobUp(eventData);
        }
    }
}

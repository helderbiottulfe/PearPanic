using UnityEngine;
using UnityEngine.EventSystems;

namespace PearlPanic
{
    /// <summary>Makes buttons grow a little when hovered or selected with keyboard / gamepad, and click.</summary>
    public class ButtonJuice : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IPointerClickHandler, ISubmitHandler
    {
        float scale = 1f;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerClick(PointerEventData eventData) => Sfx.Play("click");

        public void OnSubmit(BaseEventData eventData) => Sfx.Play("click");

        public void OnSelect(BaseEventData eventData)
        {
            Sfx.Play("select", 0.6f);
        }

        void OnDisable()
        {
            scale = 1f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            bool selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            float target = selected ? 1.07f + Mathf.Sin(Time.unscaledTime * 6f) * 0.012f : 1f;
            scale = Mathf.Lerp(scale, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
            transform.localScale = Vector3.one * scale;
        }
    }
}

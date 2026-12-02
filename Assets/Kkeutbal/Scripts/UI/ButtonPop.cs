using UnityEngine;
using UnityEngine.UI;

namespace Kkeutbal
{
    /// <summary>버튼에 마우스를 올리면 살짝 커지는 효과.</summary>
    public sealed class ButtonPop : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        private float target = 1f;
        private Button button;

        private void Awake() => button = GetComponent<Button>();

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (button == null || button.interactable) target = 1.06f;
        }

        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData) => target = 1f;

        private void OnDisable()
        {
            target = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}

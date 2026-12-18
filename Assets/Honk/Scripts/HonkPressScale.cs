using UnityEngine;
using UnityEngine.EventSystems;

namespace Honk
{
    /// <summary>버튼을 누르는 동안 살짝 작아졌다가 떼면 돌아온다 (시간이 멈춘 설정창에서도 동작).</summary>
    public class HonkPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float pressedScale = 0.9f;
        bool pressed;
        float k;

        public void OnPointerDown(PointerEventData e) => pressed = true;
        public void OnPointerUp(PointerEventData e) => pressed = false;
        public void OnPointerExit(PointerEventData e) => pressed = false;

        void OnDisable()
        {
            pressed = false;
            k = 0f;
            if (transform.localScale == lastSet && lastFactor > 0f) transform.localScale /= lastFactor;
            lastFactor = 1f;
        }

        // 다른 스크립트가 localScale을 매 프레임 바꾸는 버튼(시작 버튼 맥박)도 있어서,
        // 지난 프레임에 곱한 값은 되돌린 뒤 다시 곱한다 (계속 작아지지 않게)
        Vector3 lastSet;
        float lastFactor = 1f;

        void LateUpdate()
        {
            var s = transform.localScale;
            if (s == lastSet && lastFactor > 0f) s /= lastFactor;
            k = Mathf.MoveTowards(k, pressed ? 1f : 0f, Time.unscaledDeltaTime * 12f);
            float f = Mathf.Lerp(1f, pressedScale, k);
            transform.localScale = lastSet = s * f;
            lastFactor = f;
        }
    }
}

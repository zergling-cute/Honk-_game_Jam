using System;
using UnityEngine;

namespace Honk
{
    /// <summary>던진 아이템이 목표까지 포물선으로 날아가는 연출. 도착하면 콜백을 부르고 사라진다.</summary>
    public class ItemProjectile : MonoBehaviour
    {
        [Tooltip("확성기 음파처럼 날아가며 커지는 연출")]
        public bool growScale;
        public float growTo = 4f;
        public float spinSpeed = 540f;

        Vector3 from;
        Func<Vector3> target;
        Action onArrive;
        float duration;
        float arc;
        float t;
        Vector3 baseScale;
        bool launched;

        public void Launch(Vector3 start, Func<Vector3> targetGetter, float flightTime, float arcHeight, Action arrive)
        {
            from = start;
            target = targetGetter;
            duration = Mathf.Max(0.05f, flightTime);
            arc = arcHeight;
            onArrive = arrive;
            t = 0f;
            baseScale = transform.localScale;
            transform.position = start;
            launched = true;
        }

        void Update()
        {
            if (!launched) return;

            t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(from, target(), k);
            p.y += arc * 4f * k * (1f - k);
            transform.position = p;

            if (growScale) transform.localScale = baseScale * Mathf.Lerp(1f, growTo, k);
            else transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            if (t >= 1f)
            {
                launched = false;
                onArrive?.Invoke();
                Destroy(gameObject);
            }
        }
    }
}

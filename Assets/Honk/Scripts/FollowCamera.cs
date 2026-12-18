using UnityEngine;

namespace Honk
{
    /// <summary>농부 뒤 위쪽에서 길 앞쪽을 내려다보는 세로 화면용 카메라.</summary>
    public class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public float height = 6.5f;
        public float back = 7f;
        public float lookAhead = 12f;
        public float lookHeight = 1f;
        [Range(0f, 1f)] public float lateralFollow = 0.6f;
        public float smoothing = 8f;

        Camera view;
        float x;

        float laneWidth;
        void Start()
        {
            view = GetComponent<Camera>();
            laneWidth = target.GetComponent<FarmerController>().config.laneWidth;
        }

        void LateUpdate()
        {
            if (!target) return;
            Vector3 t = target.position;
            float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            x = Mathf.Lerp(x, t.x * lateralFollow, k);
            // Fit the outside lanes even on a narrow portrait display.
            float halfWidth = HonkLanes.Count * laneWidth * 0.5f;
            float slope = view.aspect * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            // Keep the farmer clear of the bottom HUD in landscape.
            float depth = Mathf.Max(Mathf.Max(back, height * 2f), halfWidth / Mathf.Max(0.1f, slope));
            float margin = Mathf.Max(0f, depth * slope - halfWidth);
            x = Mathf.Clamp(x, -margin, margin);
            transform.position = new Vector3(x, Mathf.Max(height, depth * 0.6f), t.z - depth);
            transform.LookAt(new Vector3(x * 0.5f, lookHeight, t.z + lookAhead));
        }
    }
}

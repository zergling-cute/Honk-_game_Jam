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

        float x;

        void LateUpdate()
        {
            if (!target) return;
            Vector3 t = target.position;
            float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            x = Mathf.Lerp(x, t.x * lateralFollow, k);
            transform.position = new Vector3(x, height, t.z - back);
            transform.LookAt(new Vector3(x * 0.5f, lookHeight, t.z + lookAhead));
        }
    }
}

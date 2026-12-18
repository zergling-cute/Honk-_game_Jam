using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 농부 뒤 위쪽에서 길 앞쪽을 내려다보는 세로 화면용 카메라.
    /// 거위를 놓쳤을 때는 거위 옆을 돌아 앞으로 가서, 달려오는 거위(앞, 오른쪽)와
    /// 넘어진 농부(뒤, 왼쪽)가 함께 보이는 구도에서 멈춘다 (놓친 결과 그림과 같은 구도).
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public float height = 8.5f;
        public float back = 8f;
        public float lookAhead = 12f;
        public float lookHeight = 1f;
        [Range(0f, 1f)] public float lateralFollow = 0.5f;
        public float smoothing = 8f;

        [Header("놓쳤을 때 구도 (거위 기준)")]
        [Tooltip("거위에서 본 카메라 위치. x = 옆, y = 높이, z = 앞")]
        public Vector3 escapeOffset = new Vector3(1.3f, 1.7f, 4.2f);
        [Tooltip("넘어진 농부에서 본 바라보는 점. x를 줄이면 농부가 화면 왼쪽으로 더 간다")]
        public Vector3 escapeLook = new Vector3(-1.6f, 0.4f, 0f);

        [Header("잡았을 때 구도 (거위 기준)")]
        [Tooltip("거위에서 본 카메라 위치. 거위와 뒤에서 뛰는 농부의 앞모습이 함께 보인다")]
        public Vector3 catchOffset = new Vector3(1.1f, 2.3f, 5.8f);
        [Tooltip("농부에서 본 바라보는 점")]
        public Vector3 catchLook = new Vector3(0f, 1.6f, 0f);

        float x;
        GameManager game;
        bool inScene;
        float startAngle, startRadius, startHeight;
        Vector3 startLook;

        void LateUpdate()
        {
            if (!target) return;
            Vector3 t = target.position;
            float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            x = Mathf.Lerp(x, t.x * lateralFollow, k);
            Vector3 pos = new Vector3(x, height, t.z - back);
            Vector3 look = new Vector3(x * 0.5f, lookHeight, t.z + lookAhead);

            if (!game) game = FindFirstObjectByType<GameManager>();
            bool scene = game && game.goose && (game.IsEnding || (inScene && (game.State == GameState.Escaped || game.State == GameState.Caught || game.IsPaused)));
            if (scene)
            {
                Vector3 g = game.goose.transform.position;
                g.y = 0f;
                if (!inScene)
                {
                    // 지금 카메라 자리에서 출발한다
                    inScene = true;
                    Vector3 from = pos - g;
                    startAngle = Mathf.Repeat(Mathf.Atan2(from.x, from.z), Mathf.PI * 2f);
                    startRadius = new Vector2(from.x, from.z).magnitude;
                    startHeight = pos.y;
                    startLook = look - g;
                }
                bool ended = game.State == GameState.Escaped || game.State == GameState.Caught;
                float p = ended ? 1f : game.EndingProgress;
                p = p * p * (3f - 2f * p);
                Vector3 endOffset = game.EndingCaught ? catchOffset : escapeOffset;
                Vector3 lookOffset = game.EndingCaught ? catchLook : escapeLook;
                float endAngle = Mathf.Atan2(endOffset.x, endOffset.z);
                float endRadius = new Vector2(endOffset.x, endOffset.z).magnitude;
                float angle = Mathf.Lerp(startAngle, endAngle, p);
                float radius = Mathf.Lerp(startRadius, endRadius, p);
                pos = g + new Vector3(Mathf.Sin(angle) * radius, Mathf.Lerp(startHeight, endOffset.y, p), Mathf.Cos(angle) * radius);
                Vector3 endLook = new Vector3(t.x, 0f, t.z) + lookOffset - g;
                look = g + Vector3.Lerp(startLook, endLook, p);
            }
            else inScene = false;

            transform.position = pos;
            transform.LookAt(look);
        }
    }
}

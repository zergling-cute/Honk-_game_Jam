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
        GameManager game;
        bool inScene;
        float startAngle, startRadius, startHeight;
        Vector3 startLook;
        // 끝 연출 구도 (거위에서 본 카메라 자리와, 바라보는 점의 농부 기준 위치)
        static readonly Vector3 EscapeOffset = new Vector3(1.8f, 2.4f, 7f), EscapeLook = new Vector3(-0.8f, 0.6f, 0f);
        static readonly Vector3 CatchOffset = new Vector3(1.1f, 2.3f, 5.8f), CatchLook = new Vector3(0f, 1.6f, 0f);
        void Start()
        {
            view = GetComponent<Camera>();
            var farmer = target.GetComponent<FarmerController>();
            laneWidth = farmer.config.laneWidth;
            game = farmer.game;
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
            var position = new Vector3(x, Mathf.Max(height, depth * 0.6f), t.z - depth);
            var look = new Vector3(x * 0.5f, lookHeight, t.z + lookAhead);
            if (game && game.HasEndScene) Orbit(t, ref position, ref look);
            else inScene = false;
            transform.position = position;
            transform.LookAt(look);
        }

        // 추격 카메라 자리에서 거위 앞쪽으로 돌아가 두 주인공을 함께 비춘다.
        void Orbit(Vector3 farmer, ref Vector3 position, ref Vector3 look)
        {
            Vector3 goose = game.goose.transform.position;
            goose.y = 0f;
            if (!inScene)
            {
                inScene = true;
                Vector3 from = position - goose;
                startAngle = Mathf.Repeat(Mathf.Atan2(from.x, from.z), Mathf.PI * 2f);
                startRadius = new Vector2(from.x, from.z).magnitude;
                startHeight = position.y;
                startLook = look - goose;
            }
            bool caught = game.State == GameState.Caught;
            Vector3 offset = caught ? CatchOffset : EscapeOffset;
            float p = Mathf.SmoothStep(0f, 1f, game.SceneProgress);
            float angle = Mathf.Lerp(startAngle, Mathf.Atan2(offset.x, offset.z), p);
            float radius = Mathf.Lerp(startRadius, new Vector2(offset.x, offset.z).magnitude, p);
            position = goose + new Vector3(Mathf.Sin(angle) * radius, Mathf.Lerp(startHeight, offset.y, p), Mathf.Cos(angle) * radius);
            Vector3 end = new Vector3(farmer.x, 0f, farmer.z) + (caught ? CatchLook : EscapeLook) - goose;
            look = goose + Vector3.Lerp(startLook, end, p);
        }
    }
}

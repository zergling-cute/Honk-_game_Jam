using UnityEngine;

namespace Honk
{
    /// <summary>길 위의 장애물. 부딪히면 넘어지며 판정이 꺼진다.</summary>
    public class Obstacle : MonoBehaviour
    {
        public ObstacleKind kind = ObstacleKind.Jump;
        public int lane;
        public Transform visual;

        public bool Knocked { get; private set; }
        public float Z => transform.position.z;

        float knockT = -1f;

        public void Knock()
        {
            if (Knocked) return;
            Knocked = true;
            var col = GetComponent<Collider>();
            if (col) col.enabled = false;
            knockT = 0f;
        }

        void Update()
        {
            if (knockT < 0f || knockT >= 1f || !visual) return;
            knockT = Mathf.Min(1f, knockT + Time.deltaTime * 3f);
            // 농부가 달려오는 반대쪽(길 앞)으로 밀려 넘어간다.
            visual.localRotation = Quaternion.Euler(80f * knockT, 0f, 0f);
            visual.localPosition = new Vector3(0f, 0f, 0.6f * knockT);
        }
    }
}

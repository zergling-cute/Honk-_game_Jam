using UnityEngine;

namespace Honk
{
    /// <summary>길 위에 놓인 아이템 상자. 농부가 지나가면 주워진다.</summary>
    public class ItemPickup : MonoBehaviour
    {
        public ItemType type;
        public Transform visual;

        float seed;
        Transform art;

        void Awake()
        {
            if (visual) art = ItemArt.Attach(visual, type, 1.7f);
        }

        void OnEnable()
        {
            seed = Random.value * 10f;
        }

        void Update()
        {
            if (!visual) return;
            if (art) ItemArt.Face(art, Mathf.Sin((Time.time + seed) * 2f) * 8f);
            else visual.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            visual.localPosition = new Vector3(0f, 1f + Mathf.Sin((Time.time + seed) * 3f) * 0.15f, 0f);
        }

        public void Collect()
        {
            Destroy(gameObject);
        }
    }
}

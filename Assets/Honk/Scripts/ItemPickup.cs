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
            if (!visual) return;
            // 옥수수와 확성기는 3D 모델로 놓고 돌린다. 투망은 그림을 그대로 쓴다.
            string model = type == ItemType.Corn ? "CornModel" : type == ItemType.Megaphone ? "MegaphoneModel" : null;
            if (model != null && Resources.Load<GameObject>("Props/" + model))
            {
                foreach (Transform old in visual) old.gameObject.SetActive(false);
                PropModels.Attach(visual, model, 1.5f, 1.5f, true);
            }
            else art = ItemArt.Attach(visual, type, 1.7f);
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

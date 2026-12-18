using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 아이템 그림(Resources/Items). 버튼, 날아가는 아이템, 길 위 아이템이 같은 그림을 쓴다.
    /// 같은 이름의 PNG로 덮어쓰면 그림만 바뀐다.
    /// </summary>
    public static class ItemArt
    {
        static readonly Sprite[] sprites = new Sprite[3];

        public static Sprite Get(ItemType type)
        {
            int i = (int)type;
            if (!sprites[i])
            {
                var texture = Resources.Load<Texture2D>("Items/" + type);
                if (!texture) return null;
                // 그림 가로가 1유닛이 되게 만들고, 크기는 붙이는 쪽에서 정한다.
                sprites[i] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    Vector2.one * 0.5f, texture.width, 0, SpriteMeshType.FullRect);
            }
            return sprites[i];
        }

        /// <summary>root의 도형을 끄고 아이템 그림을 붙인다. 그림이 없으면 도형을 그대로 두고 null을 돌려준다.</summary>
        public static Transform Attach(Transform root, ItemType type, float size)
        {
            var sprite = Get(type);
            if (!sprite) return null;
            foreach (Transform old in root) old.gameObject.SetActive(false);
            var art = new GameObject("Art", typeof(SpriteRenderer));
            art.transform.SetParent(root, false);
            art.transform.localScale = Vector3.one * size;
            art.GetComponent<SpriteRenderer>().sprite = sprite;
            return art.transform;
        }

        /// <summary>그림이 항상 카메라를 보게 한다. roll은 화면에서 도는 각도.</summary>
        public static void Face(Transform art, float roll)
        {
            var camera = Camera.main;
            if (art && camera) art.rotation = camera.transform.rotation * Quaternion.Euler(0f, 0f, roll);
        }
    }
}

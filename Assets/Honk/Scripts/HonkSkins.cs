using UnityEngine;
using UnityEngine.EventSystems;

namespace Honk
{
    /// <summary>
    /// 농부와 거위의 스킨(텍스처 바꿔 입기). 고른 번호는 PlayerPrefs에 저장된다.
    /// 스킨 목록은 HonkArt의 farmerSkins / gooseSkins (0번이 기본).
    /// </summary>
    public static class HonkSkins
    {
        const string FarmerKey = "honk_skin_farmer";
        const string GooseKey = "honk_skin_goose";
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        static MaterialPropertyBlock block;

        static Texture2D[] List(HonkArtSet art, bool goose) => !art ? null : goose ? art.gooseSkins : art.farmerSkins;

        public static int Count(HonkArtSet art, bool goose)
        {
            var list = List(art, goose);
            return list == null ? 0 : list.Length;
        }

        public static int Selected(HonkArtSet art, bool goose)
        {
            int count = Count(art, goose);
            if (count <= 0) return 0;
            return Mathf.Clamp(PlayerPrefs.GetInt(goose ? GooseKey : FarmerKey, 0), 0, count - 1);
        }

        public static void Select(bool goose, int index)
        {
            PlayerPrefs.SetInt(goose ? GooseKey : FarmerKey, index);
            PlayerPrefs.Save();
        }

        /// <summary>지금 고른 스킨의 텍스처. 스킨이 없으면 null (모델 원래 재질 그대로)</summary>
        public static Texture2D Current(HonkArtSet art, bool goose)
        {
            var list = List(art, goose);
            if (list == null || list.Length == 0) return null;
            return list[Selected(art, goose)];
        }

        /// <summary>모델의 모든 렌더러에 텍스처를 입힌다 (재질은 건드리지 않고 렌더러별 값만 바꿈).</summary>
        public static void Apply(Transform model, Texture texture)
        {
            if (!model || !texture) return;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                r.GetPropertyBlock(block);
                block.SetTexture(BaseMap, texture);
                block.SetTexture(MainTex, texture);
                r.SetPropertyBlock(block);
            }
        }
    }

    /// <summary>UI 위에서 좌우로 끌면 대상(3D 모델)을 돌린다.</summary>
    public class HonkDragRotate : MonoBehaviour, IDragHandler
    {
        public Transform target;
        public float degreesPerPixel = 0.45f;

        public void OnDrag(PointerEventData eventData)
        {
            if (target) target.Rotate(0f, -eventData.delta.x * degreesPerPixel, 0f, Space.World);
        }
    }
}

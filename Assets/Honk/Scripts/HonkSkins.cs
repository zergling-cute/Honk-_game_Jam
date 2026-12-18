using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 농부와 거위의 스킨(모델 텍스처 바꿔 입기). 고른 번호는 PlayerPrefs에 저장한다.
    /// 0번은 모델의 원래 재질이고, 1번부터는 Resources/Skins/Farmer1, Goose1 … 순서다.
    /// </summary>
    public static class HonkSkins
    {
        static MaterialPropertyBlock block;

        static string Name(bool goose) => goose ? "Goose" : "Farmer";

        public static int Count(bool goose)
        {
            int count = 1;
            while (Resources.Load<Texture2D>("Skins/" + Name(goose) + count)) count++;
            return count;
        }

        public static int Selected(bool goose) =>
            Mathf.Clamp(PlayerPrefs.GetInt("honk_skin_" + Name(goose), 0), 0, Count(goose) - 1);

        public static void Select(bool goose, int index)
        {
            PlayerPrefs.SetInt("honk_skin_" + Name(goose), index);
            PlayerPrefs.Save();
        }

        /// <summary>고른 스킨을 모델에 입힌다. 재질은 건드리지 않고 렌더러별 값만 바꾼다.</summary>
        public static void Apply(Transform model, bool goose)
        {
            if (!model) return;
            int index = Selected(goose);
            var texture = index > 0 ? Resources.Load<Texture2D>("Skins/" + Name(goose) + index) : null;
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            if (texture)
            {
                block.SetTexture("_BaseMap", texture);
                block.SetTexture("_MainTex", texture);
            }
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.SetPropertyBlock(texture ? block : null);
        }
    }
}
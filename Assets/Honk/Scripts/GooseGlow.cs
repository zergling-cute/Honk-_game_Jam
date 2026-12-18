using System.Collections.Generic;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 거위 모델 테두리를 노랗게 번쩍이게 한다 (잡을 수 있을 때).
    /// 모델의 렌더러마다 테두리용 머티리얼을 한 장 더 얹었다가, 끌 때 다시 뗀다.
    /// </summary>
    public class GooseGlow : MonoBehaviour
    {
        public Color colorA = new Color(1f, 0.82f, 0.05f, 1f);
        public Color colorB = new Color(1f, 1f, 0.6f, 1f);
        [Tooltip("테두리 두께 (m). 번쩍일 때 min~max 사이를 오간다")]
        public float minWidth = 0.05f;
        public float maxWidth = 0.13f;
        public float flashSpeed = 11f;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int WidthId = Shader.PropertyToID("_Width");

        Material material;
        bool shaderMissing;
        bool on;
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Material[]> originals = new List<Material[]>();

        public void Set(Transform root, bool glow)
        {
            if (glow && !on) TurnOn(root);
            else if (!glow && on) TurnOff();
            if (!on || !material) return;

            float t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * flashSpeed);
            material.SetColor(ColorId, Color.Lerp(colorA, colorB, t));
            material.SetFloat(WidthId, Mathf.Lerp(minWidth, maxWidth, t));
        }

        void TurnOn(Transform root)
        {
            if (shaderMissing || !root) return;
            if (!material)
            {
                var shader = Resources.Load<Shader>("HonkOutline");
                if (!shader) shader = Shader.Find("Honk/Outline");
                if (!shader)
                {
                    shaderMissing = true;
                    Debug.LogWarning("[Honk] 테두리 셰이더(Resources/HonkOutline)를 찾지 못해 거위 테두리 빛을 끕니다.");
                    return;
                }
                material = new Material(shader) { name = "GooseGlow", hideFlags = HideFlags.HideAndDontSave };
            }

            renderers.Clear();
            originals.Clear();
            foreach (var r in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                var mats = r.sharedMaterials;
                var stacked = new Material[mats.Length + 1];
                mats.CopyTo(stacked, 0);
                stacked[mats.Length] = material;
                renderers.Add(r);
                originals.Add(mats);
                r.sharedMaterials = stacked;
            }
            on = true;
        }

        void TurnOff()
        {
            for (int i = 0; i < renderers.Count; i++)
                if (renderers[i]) renderers[i].sharedMaterials = originals[i];
            renderers.Clear();
            originals.Clear();
            on = false;
        }

        void OnDisable()
        {
            if (on) TurnOff();
        }

        void OnDestroy()
        {
            if (material) Destroy(material);
        }
    }
}

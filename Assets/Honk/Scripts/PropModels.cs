using System.Collections.Generic;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 사용자가 준 3D 모델(Resources/Props). 원본 크기와 원점이 제각각이라 원하는 크기에 맞춰 붙인다.
    /// 그림은 같은 이름 + "_tex" 파일을 입힌다.
    /// </summary>
    public static class PropModels
    {
        /// <summary>
        /// parent 밑에 모델을 붙인다. 가로·깊이 중 긴 쪽이 width, 높이가 height를 넘지 않게 키운다.
        /// centered면 모델 가운데가, 아니면 바닥 가운데가 parent 위치에 온다. 모델이 없으면 null.
        /// </summary>
        public static Transform Attach(Transform parent, string name, float width, float height, bool centered = false, float yaw = 0f)
        {
            var model = Resources.Load<GameObject>("Props/" + name);
            if (!model) return null;
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var prop = Object.Instantiate(model, holder, false);
            prop.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * prop.transform.localRotation;

            // 꺼진 원본 틀에서도 재야 해서 Renderer.bounds 대신 메시 꼭짓점 범위를 쓴다.
            var bounds = new Bounds();
            bool first = true;
            foreach (var filter in prop.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh.bounds;
                var toHolder = holder.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mesh.center + Vector3.Scale(mesh.extents,
                        new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var p = toHolder.MultiplyPoint3x4(corner);
                    if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                    else bounds.Encapsulate(p);
                }
            }
            if (first) return holder;
            float scale = Mathf.Min(width / Mathf.Max(bounds.size.x, bounds.size.z), height / bounds.size.y);
            var anchor = centered ? bounds.center : new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            prop.transform.localScale *= scale;
            prop.transform.localPosition = (prop.transform.localPosition - anchor) * scale;

            // FBX에 딸려 온 재질에는 그림이 연결되지 않아, 전용 URP 재질(PropBase)에 그림을 끼워 쓴다.
            var material = Skin(name);
            if (material)
                foreach (var renderer in prop.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var slots = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < slots.Length; i++) slots[i] = material;
                    renderer.sharedMaterials = slots;
                }
            return holder;
        }

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        static Material Skin(string name)
        {
            if (materials.TryGetValue(name, out var material) && material) return material;
            var texture = Resources.Load<Texture2D>("Props/" + name + "_tex");
            var source = Resources.Load<Material>("Props/PropBase");
            if (!texture || !source) return null;
            material = new Material(source) { name = name };
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_MainTex", texture);
            materials[name] = material;
            return material;
        }
    }
}

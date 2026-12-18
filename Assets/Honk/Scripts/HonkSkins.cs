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

        // ---- 맵 스킨 (0번 = 기본 맵, 1번부터 HonkArt.mapSkins)
        const string MapKey = "honk_skin_map";

        public static int MapCount(HonkArtSet art) => 1 + (art && art.mapSkins != null ? art.mapSkins.Length : 0);

        public static int MapSelected(HonkArtSet art) => Mathf.Clamp(PlayerPrefs.GetInt(MapKey, 0), 0, MapCount(art) - 1);

        public static void SelectMap(int index)
        {
            PlayerPrefs.SetInt(MapKey, index);
            PlayerPrefs.Save();
        }

        /// <summary>지금 고른 맵 스킨. 기본 맵이면 null</summary>
        public static MapSkin CurrentMap(HonkArtSet art)
        {
            int index = MapSelected(art);
            return index <= 0 ? null : art.mapSkins[index - 1];
        }

        const string AccessoryName = "SkinAccessory";

        /// <summary>
        /// 모델의 모든 렌더러에 텍스처를 입힌다 (재질은 건드리지 않고 렌더러별 값만 바꿈).
        /// 텍스처 이름에 따라 머리에 붙는 장식도 달아 준다 (Rudolph = 사슴뿔 머리띠 + 빨간 코, Santa = 산타 모자).
        /// </summary>
        public static void Apply(Transform model, Texture texture)
        {
            if (!model) return;
            RemoveAccessory(model);
            if (!texture) return;
            if (block == null) block = new MaterialPropertyBlock();
            Renderer body = null;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                r.GetPropertyBlock(block);
                block.SetTexture(BaseMap, texture);
                block.SetTexture(MainTex, texture);
                r.SetPropertyBlock(block);
                if (!body || r is SkinnedMeshRenderer) body = r;
            }
            if (!body) return;
            if (texture.name.Contains("Rudolph")) BuildRudolph(model, body);
            else if (texture.name.Contains("Santa")) BuildSanta(model, body);
        }

        // ---------------------------------------------------------------- 머리 장식

        static void RemoveAccessory(Transform model)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t && t.name == AccessoryName)
                {
                    t.name = AccessoryName + " (old)";
                    if (Application.isPlaying) Object.Destroy(t.gameObject);
                    else Object.DestroyImmediate(t.gameObject);
                }
            }
        }

        static Transform FindHead(Transform model)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith("Head")) return t; // mixamorig:Head (HeadTop_End 는 제외됨)
            return null;
        }

        /// <summary>
        /// 머리 뼈에 붙는 빈 장식 뿌리를 만든다. 안쪽 좌표는 "모델 키 = 1" 기준이라,
        /// (0, 0.35, 0)은 머리 뼈에서 키의 35%만큼 위, z는 앞쪽이다. 뼈에 붙어 있어 달리는 동작을 따라 움직인다.
        /// </summary>
        static Transform AccessoryRoot(Transform model, Renderer body)
        {
            var head = FindHead(model);
            if (!head) return null;
            float height = body.bounds.size.y;
            if (height < 0.01f) return null;
            var root = new GameObject(AccessoryName).transform;
            root.SetParent(head, false);
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            var lossy = head.lossyScale;
            root.localScale = new Vector3(height / Mathf.Max(1e-5f, lossy.x), height / Mathf.Max(1e-5f, lossy.y), height / Mathf.Max(1e-5f, lossy.z));
            return root;
        }

        static Material Paint(Renderer body, Color color)
        {
            var m = new Material(body.sharedMaterial) { name = "SkinAccessory" };
            m.mainTexture = null;
            m.color = color;
            return m;
        }

        static void Part(Transform root, PrimitiveType shape, Material material, Vector3 position, Quaternion rotation, Vector3 scale, Mesh mesh = null)
        {
            var go = GameObject.CreatePrimitive(shape);
            var col = go.GetComponent<Collider>();
            if (col)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.name = "Part";
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            if (mesh) go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>a에서 b까지 이어지는 둥근 막대</summary>
        static void Stick(Transform root, Material material, Vector3 a, Vector3 b, float radius)
        {
            Vector3 d = b - a;
            float length = d.magnitude;
            if (length < 1e-5f) return;
            // 캡슐 기본 크기: 높이 2, 반지름 0.5
            Part(root, PrimitiveType.Capsule, material, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d / length),
                new Vector3(radius * 2f, length * 0.5f + radius, radius * 2f));
        }

        /// <summary>루돌프: 빨간 머리띠 + 갈색 사슴뿔 한 쌍 + 부리 끝의 빨간 공 코 (거위 모델 기준 위치).</summary>
        static void BuildRudolph(Transform model, Renderer body)
        {
            var root = AccessoryRoot(model, body);
            if (!root) return;
            var red = Paint(body, new Color(0.86f, 0.08f, 0.1f));
            var brown = Paint(body, new Color(0.47f, 0.28f, 0.12f));

            // 코: 부리 끝 (머리 뼈에서 위로 키의 11.7%, 앞으로 27.4%)
            Part(root, PrimitiveType.Sphere, red, new Vector3(0f, 0.117f, 0.285f), Quaternion.identity, Vector3.one * 0.115f);

            // 머리띠: 머리 위를 넘어가는 빨간 반원
            Vector3 center = new Vector3(0f, 0.15f, -0.02f);
            const float bandRadius = 0.175f;
            Vector3 previous = center + new Vector3(-bandRadius, 0f, 0f);
            for (int i = 1; i <= 8; i++)
            {
                float angle = Mathf.PI * i / 8f;
                Vector3 next = center + new Vector3(-Mathf.Cos(angle) * bandRadius, Mathf.Sin(angle) * bandRadius, 0f);
                Stick(root, red, previous, next, 0.012f);
                previous = next;
            }

            // 뿔: 머리띠 양쪽 위에서 바깥 위로 뻗고 가지가 두 개
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 b0 = center + new Vector3(side * bandRadius * 0.62f, bandRadius * 0.78f, 0f);
                Vector3 tip = b0 + new Vector3(side * 0.085f, 0.2f, -0.02f);
                Stick(root, brown, b0, tip, 0.016f);
                Vector3 mid = Vector3.Lerp(b0, tip, 0.45f);
                Stick(root, brown, mid, mid + new Vector3(side * 0.08f, 0.055f, 0.03f), 0.013f);
                Vector3 upper = Vector3.Lerp(b0, tip, 0.75f);
                Stick(root, brown, upper, upper + new Vector3(side * -0.045f, 0.075f, 0.02f), 0.012f);
            }
        }

        /// <summary>산타: 밀짚모자 윗부분을 덮는 빨간 고깔 + 흰 테 + 끝의 흰 방울 (농부 모델 기준 위치).</summary>
        static void BuildSanta(Transform model, Renderer body)
        {
            var root = AccessoryRoot(model, body);
            if (!root) return;
            var red = Paint(body, new Color(0.84f, 0.1f, 0.1f));
            var white = Paint(body, new Color(0.97f, 0.97f, 0.98f));

            // 모자 꼭대기는 머리 뼈에서 키의 34.8% 위. 챙은 그보다 아래에 있다
            Part(root, PrimitiveType.Cylinder, white, new Vector3(0f, 0.255f, 0f), Quaternion.identity, new Vector3(0.3f, 0.025f, 0.3f));
            // 고깔: 살짝 뒤로 기울인다 (원뿔 기본 크기: 밑면 반지름 0.5, 높이 1, 밑면 중심이 원점)
            var tilt = Quaternion.Euler(-18f, 0f, 8f);
            Vector3 coneBase = new Vector3(0f, 0.27f, 0f);
            const float coneHeight = 0.3f;
            Part(root, PrimitiveType.Cube, red, coneBase, tilt, new Vector3(0.27f, coneHeight, 0.27f), ConeMesh());
            Part(root, PrimitiveType.Sphere, white, coneBase + tilt * new Vector3(0f, coneHeight, 0f), Quaternion.identity, Vector3.one * 0.085f);
        }

        static Mesh cone;

        /// <summary>밑면 반지름 0.5, 높이 1인 원뿔 (밑면 중심이 원점)</summary>
        static Mesh ConeMesh()
        {
            if (cone) return cone;
            const int seg = 20;
            var vertices = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * 2f * i / seg;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var n = (dir + Vector3.up * 0.5f).normalized;
                vertices.Add(dir * 0.5f); normals.Add(n);
                vertices.Add(Vector3.up); normals.Add(n);
            }
            for (int i = 0; i < seg; i++)
            {
                int k = i * 2;
                triangles.Add(k); triangles.Add(k + 1); triangles.Add(k + 2);
            }
            int center = vertices.Count;
            vertices.Add(Vector3.zero); normals.Add(Vector3.down);
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * 2f * i / seg;
                vertices.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.5f); normals.Add(Vector3.down);
            }
            for (int i = 0; i < seg; i++)
            {
                triangles.Add(center); triangles.Add(center + 1 + i); triangles.Add(center + 2 + i);
            }
            cone = new Mesh { name = "HonkCone" };
            cone.SetVertices(vertices);
            cone.SetNormals(normals);
            cone.SetTriangles(triangles, 0);
            cone.RecalculateBounds();
            return cone;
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

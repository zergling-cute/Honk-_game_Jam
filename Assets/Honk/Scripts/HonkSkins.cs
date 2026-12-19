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
        const string AccessoryName = "SkinAccessory";

        // 맵 스킨: 0 기본, 1 가을, 2 크리스마스
        public static readonly string[] MapNames = { "Default", "Autumn", "Christmas" };
        public static int MapSelected => Mathf.Clamp(PlayerPrefs.GetInt("honk_skin_Map", 0), 0, MapNames.Length - 1);

        public static void SelectMap(int index)
        {
            PlayerPrefs.SetInt("honk_skin_Map", index);
            PlayerPrefs.Save();
        }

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
            RemoveAccessory(model);
            SkinnedMeshRenderer body = null;
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.SetPropertyBlock(texture ? block : null);
                if (!body) body = renderer;
            }
            // 2번 스킨: 거위는 루돌프(뿔과 빨간 코), 농부는 산타 모자
            if (!body || index != 2) return;
            if (goose) BuildRudolph(model, body);
            else BuildSanta(model, body);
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

}
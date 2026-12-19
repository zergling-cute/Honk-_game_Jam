using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Honk.EditorTools
{
    /// <summary>
    /// 길가 배경 모델(Assets/Honk/Art/Models/Scenery)을 게임에 연결한다.
    /// Barn / AppleTree / AppleBox 각각 "이름.fbx + 이름.png"가 있으면 재질과 프리팹을 만들고,
    /// 정해 둔 키가 되도록 크기를 맞춰 HonkArt의 배경 칸(sceneryBarn, sceneryTree, sceneryBox)에 넣는다.
    /// 파일이 들어오면 자동으로 실행되고, 메뉴 Honk > Setup Scenery Models 로 다시 할 수 있다.
    /// </summary>
    public class HonkSceneryModelSetup : AssetPostprocessor
    {
        const string Dir = "Assets/Honk/Art/Models/Scenery";
        const string ArtPath = "Assets/Honk/Art/HonkArt.asset";

        // 이름, 게임 안 키(m)
        static readonly string[] Names = { "Barn", "AppleTree", "AppleBox" };
        static readonly float[] Heights = { 6f, 6f, 1.1f };

        static bool queued;

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
            {
                string path = p.Replace('\\', '/');
                if (path.StartsWith(Dir + "/") && (path.EndsWith(".fbx") || path.EndsWith(".obj") || path.EndsWith(".png")))
                {
                    Queue();
                    return;
                }
            }
        }

        // 스크립트보다 모델 파일이 먼저 들어온 경우: 프리팹이 아직 없는 것이 있으면 한 번 만든다
        [InitializeOnLoadMethod]
        static void AfterReload()
        {
            EditorApplication.delayCall += () =>
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Dir }))
                {
                    string file = System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                    if (file.Contains("_") && !AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(file)))
                    {
                        Queue();
                        return;
                    }
                }
                var all = new System.Collections.Generic.List<string>(Names);
                all.AddRange(PropNames);
                foreach (var name in all)
                {
                    if (!AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/" + name + ".fbx")) continue;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(name));
                    // 프리팹이 없거나, 예전 방식(루트 크기가 1이 아님)으로 만들어져 있으면 다시 만든다
                    if (!prefab || (prefab.transform.localScale - Vector3.one).sqrMagnitude > 0.0001f)
                    {
                        Queue();
                        return;
                    }
                }
            };
        }

        static void Queue()
        {
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += () =>
            {
                queued = false;
                Setup();
            };
        }

        static string PrefabPath(string name) => Dir + "/" + name + "Scenery.prefab";

        [MenuItem("Honk/Setup Scenery Models (길가 배경 모델 연결)")]
        public static void Setup()
        {
            var art = AssetDatabase.LoadAssetAtPath<HonkArtSet>(ArtPath);
            if (!art)
            {
                Debug.LogWarning("[Honk] HonkArt.asset이 없어 배경 모델을 연결하지 못했습니다.");
                return;
            }
            try
            {
                string report = "";
                for (int i = 0; i < Names.Length; i++)
                {
                    string name = Names[i];
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/" + name + ".fbx");
                    if (!model) continue;
                    var material = EnsureMaterial(name);
                    var prefab = BuildPrefab(name, model, material, out Bounds bounds);
                    if (!prefab) continue;

                    float height = bounds.size.y < 0.0001f ? Heights[i] : bounds.size.y;
                    float scale = Heights[i] / height;
                    var slot = i == 0 ? art.sceneryBarn : i == 1 ? art.sceneryTree : art.sceneryBox;
                    slot.prefab = prefab;
                    slot.scale = scale;
                    // 바닥에 닿고, 가로세로 가운데가 놓는 자리에 오게
                    slot.positionOffset = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, -bounds.center.z * scale);
                    slot.rotationOffset = Vector3.zero;
                    report += " · " + name + " " + bounds.size.ToString("0.##") + " → 키 " + Heights[i] + "m (배율 " + scale.ToString("0.##") + ")";
                }
                // 장애물과 아이템 모델 (같은 폴더에 HayBale / Corn / Megaphone .fbx + .png)
                report += SetupProp("HayBale", 1.05f, false, new[] { art.hayBale }, new[] { 1f });
                report += SetupProp("Corn", 1f, true, new[] { art.cornPickup, art.cornProjectile }, new[] { 1f, 0.8f });
                report += SetupProp("Megaphone", 0.95f, true, new[] { art.megaphonePickup }, new[] { 1f });
                report += SetupVariants();
                EditorUtility.SetDirty(art);
                AssetDatabase.SaveAssets();
                if (report.Length > 0) Debug.Log("[Honk] 길가 배경 모델 설정 완료" + report);
                HonkSkinSetup.Refresh(); // 맵 스킨 목록에 새 모델을 반영
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Honk] 배경 모델 설정 중 오류: " + e);
            }
        }

        static readonly string[] PropNames = { "HayBale", "Corn", "Megaphone" };

        /// <summary>
        /// 장애물이나 아이템 모델 하나를 연결한다. centered = 모델 한가운데가 놓는 자리에 오게(떠서 도는 아이템),
        /// 아니면 바닥 가운데가 놓는 자리에 오게(땅에 놓이는 장애물). 칸마다 크기 배율(factors)을 따로 줄 수 있다.
        /// </summary>
        static string SetupProp(string name, float height, bool centered, ModelSlot[] slots, float[] factors)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/" + name + ".fbx");
            if (!model) return "";
            var material = EnsureMaterial(name);
            var prefab = BuildPrefab(name, model, material, out Bounds bounds);
            if (!prefab) return "";
            float scale = bounds.size.y < 0.0001f ? 1f : height / bounds.size.y;
            for (int i = 0; i < slots.Length; i++)
            {
                float s = scale * factors[i];
                slots[i].prefab = prefab;
                slots[i].scale = s;
                slots[i].positionOffset = centered
                    ? -bounds.center * s
                    : new Vector3(-bounds.center.x * s, -bounds.min.y * s, -bounds.center.z * s);
                slots[i].rotationOffset = Vector3.zero;
            }
            return " · " + name + " " + bounds.size.ToString("0.##") + " → 키 " + height + "m";
        }

        /// <summary>
        /// 맵 스킨용 교체 모델: "Barn_스킨이름", "AppleTree_스킨이름", "AppleBox_스킨이름" 모델 파일(.obj / .fbx)이 있으면
        /// 같은 이름의 .png를 입혀, 크기와 위치가 맞춰진 프리팹(이름Scenery.prefab)으로 만든다.
        /// 맵 스킨 목록(HonkSkinSetup)이 이 프리팹을 찾아 그 스킨의 프랍으로 쓴다.
        /// </summary>
        static string SetupVariants()
        {
            string report = "";
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                for (int i = 0; i < Names.Length; i++)
                {
                    if (!file.StartsWith(Names[i] + "_")) continue;
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!model) continue;
                    var material = EnsureMaterial(file);
                    if (BuildReadyPrefab(file, model, material, Heights[i])) report += " · " + file + " (교체 모델, 키 " + Heights[i] + "m)";
                }
            }
            return report;
        }

        /// <summary>빈 뿌리 아래에 모델을 넣고, 키가 height가 되고 바닥 가운데가 원점에 오게 맞춘 프리팹을 만든다.</summary>
        static GameObject BuildReadyPrefab(string name, GameObject model, Material material, float height)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(name + "Scenery");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                var instance = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
                if (!instance)
                {
                    instance = Object.Instantiate(model);
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(instance, scene);
                }
                instance.transform.SetParent(root.transform, false);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
                foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    if (mats == null || mats.Length == 0) mats = new Material[1];
                    for (int i = 0; i < mats.Length; i++) mats[i] = material;
                    r.sharedMaterials = mats;
                }
                foreach (var c in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                var bounds = MeasureBounds(root);
                float scale = bounds.size.y < 0.0001f ? 1f : height / bounds.size.y;
                instance.transform.localScale = Vector3.one * scale;
                instance.transform.localPosition = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, -bounds.center.z * scale);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(name));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static Material EnsureMaterial(string name)
        {
            string path = Dir + "/" + name + ".mat";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/" + name + ".png");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                Shader shader = null;
                if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null) shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            if (texture)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.15f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.15f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject BuildPrefab(string name, GameObject model, Material material, out Bounds bounds)
        {
            // 열려 있는 씬을 건드리지 않도록 임시 씬에서 조립한다
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
                if (!instance)
                {
                    instance = Object.Instantiate(model);
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(instance, scene);
                }
                instance.name = name + "Scenery";
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;
                // 메시 하나짜리 FBX는 루트에 크기 값이 들어 있다. 1로 맞춰야 아래에서 잰 크기와 게임에서 놓는 크기가 같아진다
                instance.transform.localScale = Vector3.one;

                foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    if (mats == null || mats.Length == 0) mats = new Material[1];
                    for (int i = 0; i < mats.Length; i++) mats[i] = material;
                    r.sharedMaterials = mats;
                }
                foreach (var c in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                bounds = MeasureBounds(instance);
                return PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath(name));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>모델이 차지하는 상자 (모델 루트 기준 좌표).</summary>
        static Bounds MeasureBounds(GameObject root)
        {
            bool any = false;
            var result = new Bounds(Vector3.zero, Vector3.zero);
            var toRoot = root.transform.worldToLocalMatrix;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var filter = r.GetComponent<MeshFilter>();
                var mesh = filter ? filter.sharedMesh : null;
                if (!mesh) continue;
                var b = mesh.bounds;
                var m = toRoot * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var p = m.MultiplyPoint3x4(corner);
                    if (!any)
                    {
                        result = new Bounds(p, Vector3.zero);
                        any = true;
                    }
                    else result.Encapsulate(p);
                }
            }
            return result;
        }
    }
}

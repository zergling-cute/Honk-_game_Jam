using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Honk.EditorTools
{
    /// <summary>
    /// 농부 3D 모델(Assets/Honk/Art/Models/Farmer/Run_Forward.fbx)을 게임에 연결한다.
    /// FBX가 들어오면 자동으로 실행되고, 메뉴 Honk > Setup Farmer Model 로 다시 할 수 있다.
    ///
    /// 만드는 것 (같은 폴더):
    /// - Farmer.mat        : Farmer.png 텍스처를 입힌 재질
    /// - FarmerRun.anim    : FBX의 달리기 동작을 복사해서 반복 재생으로 바꾸고, 앞으로 나아가는 움직임을 뺀 것(제자리 달리기)
    /// - Farmer.controller : 달리기 상태 하나. RunRate 파라미터가 재생 배율 (멈추면 0, 가속하면 빨라짐)
    /// - Farmer.prefab     : FBX + 재질 + 애니메이터
    /// 그리고 HonkArt의 농부 칸에 프리팹을 넣고, 키가 TargetHeight가 되도록 크기 배율을 계산해 넣는다.
    /// </summary>
    public class HonkFarmerModelSetup : AssetPostprocessor
    {
        public const string Dir = "Assets/Honk/Art/Models/Farmer";
        public const string FbxPath = Dir + "/Run_Forward.fbx";
        public const string TexturePath = Dir + "/Farmer.png";
        const string MaterialPath = Dir + "/Farmer.mat";
        const string ClipPath = Dir + "/FarmerRun.anim";
        const string ControllerPath = Dir + "/Farmer.controller";
        const string PrefabPath = Dir + "/Farmer.prefab";
        const string ArtPath = "Assets/Honk/Art/HonkArt.asset";
        const string RunRateParam = "RunRate";

        /// <summary>게임 안에서 농부 키(m). 거위(2m)보다 조금 큰 어른 키.</summary>
        const float TargetHeight = 2.3f;
        /// <summary>달릴 때 발끝이 땅에 살짝 파묻히는 것을 줄이려고 모델을 이만큼 띄운다(m).</summary>
        const float GroundLift = 0.04f;

        static bool queued;

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
            {
                string path = p.Replace('\\', '/');
                if (path == FbxPath || path == TexturePath)
                {
                    Queue();
                    return;
                }
            }
        }

        // 스크립트보다 모델 파일이 먼저 들어온 경우: 프리팹이 아직 없으면 한 번 만든다
        [InitializeOnLoadMethod]
        static void AfterReload()
        {
            EditorApplication.delayCall += () =>
            {
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath)) return;
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath))
                {
                    Queue();
                    return;
                }
                // 예전 방식(좌우 맞춤)으로 연결돼 있으면 한 번 다시 맞춘다
                var art = AssetDatabase.LoadAssetAtPath<HonkArtSet>(ArtPath);
                if (art && art.farmer.prefab && AssetDatabase.GetAssetPath(art.farmer.prefab).StartsWith(Dir + "/")
                    && Mathf.Abs(art.farmer.positionOffset.x) > 0.001f) Queue();
            };
        }

        static void Queue()
        {
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += () =>
            {
                queued = false;
                Setup(false);
            };
        }

        [MenuItem("Honk/Setup Farmer Model (농부 3D 모델 연결)")]
        static void Menu() => Setup(true);

        /// <summary>force = true면 농부 칸에 다른 모델이 들어 있어도 덮어쓴다.</summary>
        public static void Setup(bool force)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (!model)
            {
                if (force) Debug.LogWarning("[Honk] 농부 모델 파일이 없습니다: " + FbxPath);
                return;
            }

            try
            {
                var material = EnsureMaterial(out string materialInfo);
                var clip = EnsureRunClip(out string clipInfo);
                var controller = EnsureController(clip);
                var prefab = BuildPrefab(model, material, controller, out Bounds bounds, out string modelInfo);
                if (!prefab)
                {
                    Debug.LogWarning("[Honk] 농부 프리팹을 만들지 못했습니다: " + PrefabPath);
                    return;
                }
                AssetDatabase.SaveAssets();

                float height = bounds.size.y;
                if (height < 0.0001f)
                {
                    Debug.LogWarning("[Honk] 농부 모델의 크기를 재지 못했습니다. HonkArt의 농부 칸에서 Scale을 직접 맞춰 주세요.");
                    height = TargetHeight;
                }
                float scale = TargetHeight / height;
                string artInfo = AssignToArt(prefab, bounds, scale, force);

                Debug.Log("[Honk] 농부 3D 모델 설정 완료 · " + modelInfo +
                          " · 원래 키 " + height.ToString("0.###") + "m → 배율 " + scale.ToString("0.##") + " (게임 안 키 " + TargetHeight + "m)" +
                          " · " + materialInfo + " · " + clipInfo + " · " + artInfo);

                // 플레이 중이면 바로 보이게 다시 적용
                if (Application.isPlaying)
                {
                    var gm = Object.FindAnyObjectByType<GameManager>();
                    if (gm) gm.ApplyArt();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Honk] 농부 모델 설정 중 오류: " + e);
            }
        }

        // ---------------------------------------------------------------- 재질

        static Material EnsureMaterial(out string info)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material)
            {
                Shader shader = null;
                if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null) shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                material = new Material(shader) { name = "Farmer" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            if (texture)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.2f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.2f);
            EditorUtility.SetDirty(material);
            info = texture ? "텍스처 Farmer.png (" + material.shader.name + ")" : "텍스처 없음(" + TexturePath + ")";
            return material;
        }

        // ---------------------------------------------------------------- 달리기 애니메이션

        static AnimationClip EnsureRunClip(out string info)
        {
            AnimationClip source = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
            {
                var c = asset as AnimationClip;
                if (c && !c.name.StartsWith("__preview__"))
                {
                    source = c;
                    break;
                }
            }
            if (!source)
            {
                info = "FBX에 애니메이션 없음";
                return AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            }

            // FBX 안의 동작은 고칠 수 없으므로 복사본을 만들어 고친다
            var temp = new AnimationClip();
            EditorUtility.CopySerialized(source, temp);
            temp.hideFlags = HideFlags.None;
            temp.name = "FarmerRun";

            var settings = AnimationUtility.GetAnimationClipSettings(temp);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(temp, settings);

            string motion = RemoveForwardMotion(temp);
            info = "달리기 '" + source.name + "' " + source.length.ToString("0.##") + "초 반복 · " + motion;

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (!clip)
            {
                AssetDatabase.CreateAsset(temp, ClipPath);
                clip = temp;
            }
            else
            {
                EditorUtility.CopySerialized(temp, clip);
                clip.name = "FarmerRun";
                Object.DestroyImmediate(temp);
                EditorUtility.SetDirty(clip);
            }
            return clip;
        }

        /// <summary>
        /// 달리면서 앞으로 나아가는 움직임(루트 모션)을 뺀다. 게임이 농부 위치를 직접 움직이므로 제자리 달리기여야 한다.
        /// 위치 Z 곡선 중 처음과 끝의 차이가 가장 큰 뼈(엉덩이)를 찾아, 일정하게 나아가는 만큼만 빼고 흔들림은 남긴다.
        /// </summary>
        static string RemoveForwardMotion(AnimationClip clip)
        {
            EditorCurveBinding best = default;
            AnimationCurve bestCurve = null;
            float bestDrift = 0f;
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.type != typeof(Transform) || binding.propertyName != "m_LocalPosition.z") continue;
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                if (curve == null || curve.length < 2) continue;
                float drift = curve[curve.length - 1].value - curve[0].value;
                if (Mathf.Abs(drift) > Mathf.Abs(bestDrift))
                {
                    bestDrift = drift;
                    best = binding;
                    bestCurve = curve;
                }
            }
            if (bestCurve == null || Mathf.Abs(bestDrift) < 0.005f) return "제자리 동작(앞으로 나아가는 움직임 없음)";

            var keys = bestCurve.keys;
            float t0 = keys[0].time;
            float span = Mathf.Max(0.0001f, keys[keys.Length - 1].time - t0);
            float slope = bestDrift / span;
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].value -= slope * (keys[i].time - t0);
                keys[i].inTangent -= slope;
                keys[i].outTangent -= slope;
            }
            AnimationUtility.SetEditorCurve(clip, best, new AnimationCurve(keys));

            // 확인: 다시 읽어서 남은 차이를 잰다
            var check = AnimationUtility.GetEditorCurve(clip, best);
            float left = check != null && check.length > 1 ? check[check.length - 1].value - check[0].value : float.NaN;
            return "앞으로 " + bestDrift.ToString("0.###") + "m 나아가던 움직임 제거 (뼈 '" + best.path + "', 남은 차이 " + left.ToString("0.####") + "m)";
        }

        // ---------------------------------------------------------------- 애니메이터

        static AnimatorController EnsureController(AnimationClip clip)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            bool hasParam = false;
            foreach (var p in controller.parameters)
                if (p.name == RunRateParam) hasParam = true;
            if (!hasParam)
            {
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = RunRateParam,
                    type = AnimatorControllerParameterType.Float,
                    defaultFloat = 1f,
                });
            }

            var machine = controller.layers[0].stateMachine;
            AnimatorState run = null;
            foreach (var child in machine.states)
                if (child.state && child.state.name == "Run") run = child.state;
            if (!run) run = machine.AddState("Run");
            if (clip) run.motion = clip;
            run.speed = 1f;
            run.speedParameter = RunRateParam;
            run.speedParameterActive = true;
            machine.defaultState = run;
            EditorUtility.SetDirty(run);
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---------------------------------------------------------------- 프리팹

        static GameObject BuildPrefab(GameObject model, Material material, RuntimeAnimatorController controller, out Bounds bounds, out string info)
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
                instance.name = "Farmer";
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;

                int renderers = 0;
                foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    if (mats == null || mats.Length == 0) mats = new Material[1];
                    for (int i = 0; i < mats.Length; i++) mats[i] = material;
                    r.sharedMaterials = mats;
                    var skinned = r as SkinnedMeshRenderer;
                    if (skinned) skinned.updateWhenOffscreen = true; // 크기를 키워도 화면에서 잘려 사라지지 않게
                    renderers++;
                }

                var animator = instance.GetComponent<Animator>();
                if (!animator) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                bounds = MeasureBounds(instance);
                int transforms = instance.GetComponentsInChildren<Transform>(true).Length;
                info = "렌더러 " + renderers + "개, 트랜스폼 " + transforms + "개, 크기 " + bounds.size.ToString("0.###");

                return PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>기본 자세(바인드 포즈)에서 모델이 차지하는 상자. 모델 루트 기준 좌표.</summary>
        static Bounds MeasureBounds(GameObject root)
        {
            bool any = false;
            var result = new Bounds(Vector3.zero, Vector3.zero);
            var toRoot = root.transform.worldToLocalMatrix;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = null;
                var skinned = r as SkinnedMeshRenderer;
                if (skinned) mesh = skinned.sharedMesh;
                else
                {
                    var filter = r.GetComponent<MeshFilter>();
                    if (filter) mesh = filter.sharedMesh;
                }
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

        // ---------------------------------------------------------------- 아트 세트

        static string AssignToArt(GameObject prefab, Bounds bounds, float scale, bool force)
        {
            var art = AssetDatabase.LoadAssetAtPath<HonkArtSet>(ArtPath);
            if (!art) return "HonkArt.asset이 없어 연결하지 못함 (Honk > Build Prototype Scene 먼저)";

            var current = art.farmer.prefab;
            bool ours = !current || AssetDatabase.GetAssetPath(current).StartsWith(Dir + "/");
            if (!ours && !force) return "HonkArt 농부 칸에 다른 모델이 들어 있어 그대로 둠 (바꾸려면 Honk > Setup Farmer Model)";

            art.farmer.prefab = prefab;
            art.farmer.scale = scale;
            // 발이 땅에 닿고 좌우 가운데에 오게
            // 이 모델은 기본 자세가 옆으로 치우쳐 있지만(약 0.75m) 달리기 동작은 가운데에서 재생되므로 좌우는 맞추지 않는다
            art.farmer.positionOffset = new Vector3(0f, -bounds.min.y * scale + GroundLift, 0f);
            art.farmer.rotationOffset = Vector3.zero;
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            return "HonkArt 농부 칸에 연결";
        }
    }
}

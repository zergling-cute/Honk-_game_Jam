using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Honk.EditorTools
{
    /// <summary>
    /// 메뉴 Honk > Build Prototype Scene 한 번으로 플레이 가능한 프로토타입 씬을 만든다.
    /// 그래픽은 기본 도형(큐브, 캡슐, 구)으로 만들고, 나중에 각 Visual 자식만 실제 모델로 바꾸면 된다.
    /// </summary>
    public static class HonkSceneBuilder
    {
        const string GeneratedDir = "Assets/Honk/Generated";
        const string MaterialDir = "Assets/Honk/Generated/Materials";
        const string ScenePath = "Assets/Honk/Generated/HonkPrototype.unity";
        const string ConfigPath = "Assets/Honk/Generated/HonkConfig.asset";
        const string ArtDir = "Assets/Honk/Art";
        public const string ArtPath = "Assets/Honk/Art/HonkArt.asset";

        /// <summary>스크립트가 컴파일될 때마다 설정 에셋을 새 버전 값으로 한 번 옮긴다(씬을 다시 만들지 않아도 적용).</summary>
        [InitializeOnLoadMethod]
        static void AutoMigrateConfig()
        {
            EditorApplication.delayCall += () =>
            {
                var config = AssetDatabase.LoadAssetAtPath<HonkConfig>(ConfigPath);
                if (config != null && config.Migrate())
                {
                    EditorUtility.SetDirty(config);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[Honk] HonkConfig를 새 버전 값으로 업데이트했습니다 (v" + HonkConfig.CurrentDataVersion + ").");
                }
            };
        }

        [MenuItem("Honk/Build Prototype Scene", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder("Assets/Honk");
            EnsureFolder(GeneratedDir);
            EnsureFolder(MaterialDir);

            var config = AssetDatabase.LoadAssetAtPath<HonkConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<HonkConfig>();
                config.Migrate();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            else if (config.Migrate())
            {
                EditorUtility.SetDirty(config);
                Debug.Log("[Honk] 예전 HonkConfig를 레인 5개용 값으로 업데이트했습니다.");
            }

            var art = LoadOrCreateArt();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var m = new Palette();

            // 환경
            var sky = new Color32(158, 216, 245, 255);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.64f, 0.66f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = sky;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 150f;

            var sun = new GameObject("Sun");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 게임 관리 오브젝트
            var gameRoot = new GameObject("HonkGame");
            var input = gameRoot.AddComponent<SwipeInput>();
            var gm = gameRoot.AddComponent<GameManager>();
            var track = gameRoot.AddComponent<TrackSpawner>();
            var items = gameRoot.AddComponent<ItemSystem>();
            var hud = gameRoot.AddComponent<HonkHUD>();

            // 농부
            var farmerGO = new GameObject("Farmer");
            var farmerCol = farmerGO.AddComponent<CapsuleCollider>();
            farmerCol.isTrigger = true;
            farmerCol.center = new Vector3(0f, 0.9f, 0f);
            farmerCol.height = 1.8f;
            farmerCol.radius = 0.4f;
            var rb = farmerGO.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var farmer = farmerGO.AddComponent<FarmerController>();
            var farmerVisual = BuildFarmerVisual(farmerGO.transform, m);

            // 거위
            var gooseGO = new GameObject("Goose");
            var goose = gooseGO.AddComponent<GooseAI>();
            var gooseVisual = BuildGooseVisual(gooseGO.transform, m, out var netVisual, out var stunVisual);

            // 카메라
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = sky;
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            camGO.AddComponent<AudioListener>();
            var follow = camGO.AddComponent<FollowCamera>();
            follow.target = farmerGO.transform;
            camGO.transform.position = new Vector3(0f, follow.height, -follow.back);
            camGO.transform.LookAt(new Vector3(0f, follow.lookHeight, follow.lookAhead));

            // 원본(템플릿) 오브젝트: 실행 중 복제해서 쓴다
            var templates = new GameObject("Templates (inactive)").transform;
            var ground = BuildGround(templates, m, config);
            var hay = BuildObstacle(templates, "HayBale", ObstacleKind.Jump, new Vector3(1.7f, 0.9f, 1f), m);
            var cart = BuildObstacle(templates, "Cart", ObstacleKind.Block, new Vector3(1.8f, 1.9f, 2.2f), m);
            var mud = BuildObstacle(templates, "MudPuddle", ObstacleKind.Slow, new Vector3(1.6f, 0.3f, 1.6f), m);
            var feathers = BuildObstacle(templates, "FeatherPile", ObstacleKind.Slow, new Vector3(1.4f, 0.3f, 1.4f), m);
            var netPickup = BuildPickup(templates, "NetPickup", ItemType.Net, m);
            var megaPickup = BuildPickup(templates, "MegaphonePickup", ItemType.Megaphone, m);
            var cornPickup = BuildPickup(templates, "CornPickup", ItemType.Corn, m);
            var netProj = BuildProjectile(templates, "NetProjectile", ItemType.Net, m);
            var megaProj = BuildProjectile(templates, "MegaphoneWave", ItemType.Megaphone, m);
            var cornProj = BuildProjectile(templates, "CornProjectile", ItemType.Corn, m);
            for (int i = 0; i < templates.childCount; i++) templates.GetChild(i).gameObject.SetActive(false);

            // 연결
            gm.art = art; hud.art = art;
            gm.config = config; gm.farmer = farmer; gm.goose = goose; gm.track = track; gm.items = items; gm.input = input;

            farmer.config = config; farmer.game = gm; farmer.input = input; farmer.items = items; farmer.visual = farmerVisual;

            goose.config = config; goose.game = gm; goose.track = track;
            goose.visual = gooseVisual; goose.netVisual = netVisual; goose.stunVisual = stunVisual;

            track.config = config; track.farmer = farmerGO.transform;
            track.groundChunk = ground;
            track.hayBale = hay; track.cart = cart; track.mudPuddle = mud; track.featherPile = feathers;
            track.netPickup = netPickup; track.megaphonePickup = megaPickup; track.cornPickup = cornPickup;

            items.config = config; items.game = gm; items.farmer = farmer; items.goose = goose; items.input = input;
            items.netProjectile = netProj; items.megaphoneWave = megaProj; items.cornProjectile = cornProj;

            hud.game = gm; hud.items = items; hud.config = config;

            // 아트 세트에 넣어 둔 모델이 있으면 씬에 바로 보이게 적용
            gm.ApplyArt();

            // 저장
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AddSceneToBuild(ScenePath);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorUtility.DisplayDialog("Honk!",
                "프로토타입 씬을 만들었습니다.\n\n" + ScenePath +
                "\n\nGame 뷰 해상도를 1080x1920(세로)로 맞추고 Play를 누르세요.\n" +
                "밸런스 수치: Generated/HonkConfig\n" +
                "모델과 UI 이미지: Art/HonkArt (인스펙터에 끌어다 넣기)", "확인");
        }

        [MenuItem("Honk/Select Art Set (모델, 이미지 넣기)", priority = 20)]
        public static void SelectArt()
        {
            EnsureFolder("Assets/Honk");
            var art = LoadOrCreateArt();
            Selection.activeObject = art;
            EditorGUIUtility.PingObject(art);
        }

        [MenuItem("Honk/Apply Art To Open Scene", priority = 21)]
        public static void ApplyArtToOpenScene()
        {
            var gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            if (gm == null)
            {
                EditorUtility.DisplayDialog("Honk!", "열린 씬에 HonkGame(GameManager)이 없습니다. 프로토타입 씬을 먼저 여세요.", "확인");
                return;
            }
            if (gm.art == null) gm.art = LoadOrCreateArt();
            var hud = gm.GetComponent<HonkHUD>();
            if (hud && hud.art == null) hud.art = gm.art;
            gm.ApplyArt();
            EditorUtility.SetDirty(gm);
            EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
            Debug.Log("[Honk] 아트 세트를 씬에 적용했습니다. 저장(Ctrl+S)하면 유지됩니다.");
        }

        static HonkArtSet LoadOrCreateArt()
        {
            var art = AssetDatabase.LoadAssetAtPath<HonkArtSet>(ArtPath);
            if (art != null) return art;
            EnsureFolder(ArtDir);
            art = ScriptableObject.CreateInstance<HonkArtSet>();
            AssetDatabase.CreateAsset(art, ArtPath);
            AssetDatabase.SaveAssets();
            return art;
        }

        [MenuItem("Honk/Open Prototype Scene", priority = 1)]
        public static void Open()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Honk!", "아직 씬이 없습니다. Honk > Build Prototype Scene을 먼저 실행하세요.", "확인");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        // ---------------------------------------------------------------- 캐릭터

        static Transform BuildFarmerVisual(Transform root, Palette m)
        {
            var v = NewChild(HonkArt.VisualName, root);
            var ph = NewChild(HonkArt.PlaceholderName, v);
            Prim(PrimitiveType.Capsule, "Body", ph, new Vector3(0f, 0.85f, 0f), new Vector3(0.8f, 0.75f, 0.6f), m.Overalls);
            Prim(PrimitiveType.Cube, "Shirt", ph, new Vector3(0f, 1.3f, 0f), new Vector3(0.82f, 0.32f, 0.62f), m.Shirt);
            Prim(PrimitiveType.Capsule, "ArmL", ph, new Vector3(-0.5f, 1.15f, 0f), new Vector3(0.22f, 0.35f, 0.22f), m.Shirt);
            Prim(PrimitiveType.Capsule, "ArmR", ph, new Vector3(0.5f, 1.15f, 0f), new Vector3(0.22f, 0.35f, 0.22f), m.Shirt);
            Prim(PrimitiveType.Cube, "BootL", ph, new Vector3(-0.18f, 0.08f, 0.05f), new Vector3(0.25f, 0.16f, 0.4f), m.Boot);
            Prim(PrimitiveType.Cube, "BootR", ph, new Vector3(0.18f, 0.08f, 0.05f), new Vector3(0.25f, 0.16f, 0.4f), m.Boot);
            Prim(PrimitiveType.Sphere, "Head", ph, new Vector3(0f, 1.85f, 0f), Vector3.one * 0.55f, m.Skin);
            Prim(PrimitiveType.Cylinder, "HatBrim", ph, new Vector3(0f, 2.08f, 0f), new Vector3(1.1f, 0.03f, 1.1f), m.Straw);
            Prim(PrimitiveType.Cylinder, "HatTop", ph, new Vector3(0f, 2.2f, 0f), new Vector3(0.55f, 0.12f, 0.55f), m.Straw);
            Prim(PrimitiveType.Cube, "NetBasket", ph, new Vector3(0f, 1.15f, -0.42f), new Vector3(0.6f, 0.6f, 0.3f), m.Wood);
            return v;
        }

        static Transform BuildGooseVisual(Transform root, Palette m, out GameObject netVisual, out Transform stunVisual)
        {
            var v = NewChild(HonkArt.VisualName, root);
            var ph = NewChild(HonkArt.PlaceholderName, v);
            Prim(PrimitiveType.Sphere, "Body", ph, new Vector3(0f, 0.75f, 0f), new Vector3(0.9f, 0.75f, 1.25f), m.White);
            Prim(PrimitiveType.Sphere, "Tail", ph, new Vector3(0f, 0.95f, -0.6f), new Vector3(0.45f, 0.35f, 0.4f), m.White);
            Prim(PrimitiveType.Sphere, "WingL", ph, new Vector3(-0.45f, 0.85f, -0.05f), new Vector3(0.15f, 0.45f, 0.8f), m.WhiteShade);
            Prim(PrimitiveType.Sphere, "WingR", ph, new Vector3(0.45f, 0.85f, -0.05f), new Vector3(0.15f, 0.45f, 0.8f), m.WhiteShade);
            Prim(PrimitiveType.Capsule, "Neck", ph, new Vector3(0f, 1.35f, 0.45f), new Vector3(0.24f, 0.42f, 0.24f), m.White);
            Prim(PrimitiveType.Sphere, "Head", ph, new Vector3(0f, 1.78f, 0.55f), new Vector3(0.42f, 0.4f, 0.48f), m.White);
            Prim(PrimitiveType.Cube, "Beak", ph, new Vector3(0f, 1.74f, 0.85f), new Vector3(0.16f, 0.12f, 0.32f), m.Orange);
            Prim(PrimitiveType.Cube, "Ribbon", ph, new Vector3(0f, 1.45f, 0.5f), new Vector3(0.32f, 0.1f, 0.32f), m.Red);
            Prim(PrimitiveType.Cylinder, "LegL", ph, new Vector3(-0.2f, 0.2f, 0f), new Vector3(0.08f, 0.2f, 0.08f), m.Orange);
            Prim(PrimitiveType.Cylinder, "LegR", ph, new Vector3(0.2f, 0.2f, 0f), new Vector3(0.08f, 0.2f, 0.08f), m.Orange);
            Prim(PrimitiveType.Cube, "FootL", ph, new Vector3(-0.2f, 0.03f, 0.08f), new Vector3(0.25f, 0.05f, 0.3f), m.Orange);
            Prim(PrimitiveType.Cube, "FootR", ph, new Vector3(0.2f, 0.03f, 0.08f), new Vector3(0.25f, 0.05f, 0.3f), m.Orange);

            // 투망에 걸렸을 때 덮이는 그물
            var net = NewChild("NetVisual", v);
            for (int i = -2; i <= 2; i++)
                Prim(PrimitiveType.Cube, "NetZ" + (i + 2), net, new Vector3(i * 0.2f, 1.12f, 0f), new Vector3(0.05f, 0.05f, 1.4f), m.Net);
            for (int j = -2; j <= 2; j++)
                Prim(PrimitiveType.Cube, "NetX" + (j + 2), net, new Vector3(0f, 1.12f, j * 0.28f), new Vector3(1.1f, 0.05f, 0.05f), m.Net);
            net.gameObject.SetActive(false);
            netVisual = net.gameObject;

            // 멈칫했을 때 머리 위에서 도는 별
            var stun = NewChild("StunStars", v);
            stun.localPosition = new Vector3(0f, 2.25f, 0.5f);
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI * 2f / 3f;
                Prim(PrimitiveType.Sphere, "Star" + k, stun, new Vector3(Mathf.Cos(a) * 0.35f, 0f, Mathf.Sin(a) * 0.35f), Vector3.one * 0.16f, m.Yellow);
            }
            stun.gameObject.SetActive(false);
            stunVisual = stun;
            return v;
        }

        // ---------------------------------------------------------------- 트랙

        static GameObject BuildGround(Transform parent, Palette m, HonkConfig config)
        {
            float len = config.chunkLength;
            float w = config.laneWidth;
            var root = NewChild("GroundChunk", parent);
            var g = NewChild(HonkArt.PlaceholderName, NewChild(HonkArt.VisualName, root));
            Prim(PrimitiveType.Cube, "Grass", g, new Vector3(0f, -0.3f, 0f), new Vector3(40f, 0.5f, len), m.Grass);
            float halfPath = w * HonkLanes.Count * 0.5f;
            Prim(PrimitiveType.Cube, "Path", g, new Vector3(0f, -0.05f, 0f), new Vector3(halfPath * 2f + 0.6f, 0.1f, len), m.Dirt);
            for (int i = 1; i < HonkLanes.Count; i++)
            {
                float x = -halfPath + i * w;
                Prim(PrimitiveType.Cube, "LaneLine" + i, g, new Vector3(x, 0.005f, 0f), new Vector3(0.08f, 0.02f, len), m.DirtLight);
            }

            float fenceX = halfPath + 1.2f;
            foreach (float side in new[] { -1f, 1f })
            {
                Prim(PrimitiveType.Cube, "Rail", g, new Vector3(side * fenceX, 0.7f, 0f), new Vector3(0.08f, 0.1f, len), m.Wood);
                for (int k = 0; k < 4; k++)
                {
                    float z = -len * 0.5f + k * len * 0.25f;
                    Prim(PrimitiveType.Cube, "Post", g, new Vector3(side * fenceX, 0.5f, z), new Vector3(0.15f, 1f, 0.15f), m.Wood);
                }
            }
            return root.gameObject;
        }

        static Obstacle BuildObstacle(Transform parent, string name, ObstacleKind kind, Vector3 size, Palette m)
        {
            var root = NewChild(name, parent);
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            var o = root.gameObject.AddComponent<Obstacle>();
            o.kind = kind;
            o.surface = name == "FeatherPile" ? SlowSurface.Feathers : name == "MudPuddle" ? SlowSurface.Mud : SlowSurface.Auto;
            o.visual = NewChild(HonkArt.VisualName, root);
            var v = NewChild(HonkArt.PlaceholderName, o.visual);

            switch (name)
            {
                case "HayBale":
                    Prim(PrimitiveType.Cube, "Hay", v, new Vector3(0f, 0.45f, 0f), new Vector3(1.7f, 0.9f, 1f), m.Hay);
                    Prim(PrimitiveType.Cube, "BandL", v, new Vector3(-0.42f, 0.45f, 0f), new Vector3(0.06f, 0.92f, 1.02f), m.Wood);
                    Prim(PrimitiveType.Cube, "BandR", v, new Vector3(0.42f, 0.45f, 0f), new Vector3(0.06f, 0.92f, 1.02f), m.Wood);
                    break;
                case "Cart":
                    Prim(PrimitiveType.Cube, "Bed", v, new Vector3(0f, 1f, 0f), new Vector3(1.7f, 1f, 2f), m.Wood);
                    Prim(PrimitiveType.Sphere, "Sack", v, new Vector3(0f, 1.65f, 0f), new Vector3(1.1f, 0.5f, 1.2f), m.Hay);
                    foreach (float sx in new[] { -0.9f, 0.9f })
                        foreach (float sz in new[] { -0.6f, 0.6f })
                            Prim(PrimitiveType.Cylinder, "Wheel", v, new Vector3(sx, 0.45f, sz), new Vector3(0.9f, 0.06f, 0.9f), m.Dark, new Vector3(0f, 0f, 90f));
                    break;
                case "MudPuddle":
                    Prim(PrimitiveType.Cylinder, "Mud", v, new Vector3(0f, 0.02f, 0f), new Vector3(1.6f, 0.02f, 1.6f), m.Mud);
                    break;
                default: // FeatherPile
                    Prim(PrimitiveType.Sphere, "F0", v, new Vector3(0f, 0.12f, 0f), new Vector3(0.6f, 0.25f, 0.6f), m.White);
                    Prim(PrimitiveType.Sphere, "F1", v, new Vector3(0.35f, 0.08f, 0.25f), new Vector3(0.35f, 0.16f, 0.35f), m.White);
                    Prim(PrimitiveType.Sphere, "F2", v, new Vector3(-0.3f, 0.08f, -0.2f), new Vector3(0.4f, 0.16f, 0.4f), m.WhiteShade);
                    Prim(PrimitiveType.Sphere, "F3", v, new Vector3(-0.1f, 0.06f, 0.4f), new Vector3(0.3f, 0.12f, 0.3f), m.White);
                    break;
            }
            return o;
        }

        static ItemPickup BuildPickup(Transform parent, string name, ItemType type, Palette m)
        {
            var root = NewChild(name, parent);
            var sphere = root.gameObject.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.8f;
            sphere.center = new Vector3(0f, 1f, 0f);
            var p = root.gameObject.AddComponent<ItemPickup>();
            p.type = type;
            Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.03f, 0f), new Vector3(1.2f, 0.02f, 1.2f), m.PickupRing);
            var v = NewChild(HonkArt.VisualName, root);
            v.localPosition = new Vector3(0f, 1f, 0f);
            p.visual = v;
            BuildItemShape(type, NewChild(HonkArt.PlaceholderName, v), m, 1f);
            return p;
        }

        static ItemProjectile BuildProjectile(Transform parent, string name, ItemType type, Palette m)
        {
            var root = NewChild(name, parent);
            var p = root.gameObject.AddComponent<ItemProjectile>();
            var ph = NewChild(HonkArt.PlaceholderName, NewChild(HonkArt.VisualName, root));
            switch (type)
            {
                case ItemType.Net:
                    Prim(PrimitiveType.Cube, "Net", ph, Vector3.zero, new Vector3(1.4f, 0.04f, 1.4f), m.Net);
                    foreach (float sx in new[] { -0.7f, 0.7f })
                        foreach (float sz in new[] { -0.7f, 0.7f })
                            Prim(PrimitiveType.Sphere, "Weight", ph, new Vector3(sx, 0f, sz), Vector3.one * 0.15f, m.Dark);
                    break;
                case ItemType.Megaphone:
                    p.growScale = true;
                    p.growTo = 4f;
                    Prim(PrimitiveType.Cylinder, "Wave", ph, Vector3.zero, new Vector3(0.6f, 0.02f, 0.6f), m.Yellow, new Vector3(90f, 0f, 0f));
                    break;
                default:
                    BuildItemShape(ItemType.Corn, ph, m, 0.8f);
                    break;
            }
            return p;
        }

        static void BuildItemShape(ItemType type, Transform v, Palette m, float s)
        {
            switch (type)
            {
                case ItemType.Net:
                    Prim(PrimitiveType.Sphere, "NetBall", v, Vector3.zero, Vector3.one * 0.6f * s, m.Net);
                    Prim(PrimitiveType.Cylinder, "Handle", v, new Vector3(0f, -0.45f * s, 0f), new Vector3(0.08f, 0.3f, 0.08f) * s, m.Wood);
                    break;
                case ItemType.Megaphone:
                    Prim(PrimitiveType.Cylinder, "Horn", v, Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f) * s, m.Yellow, new Vector3(90f, 0f, 0f));
                    Prim(PrimitiveType.Cylinder, "Bell", v, new Vector3(0f, 0f, 0.3f * s), new Vector3(0.6f, 0.06f, 0.6f) * s, m.Yellow, new Vector3(90f, 0f, 0f));
                    Prim(PrimitiveType.Cube, "Grip", v, new Vector3(0f, -0.25f * s, -0.1f * s), new Vector3(0.12f, 0.3f, 0.12f) * s, m.Dark);
                    break;
                default:
                    Prim(PrimitiveType.Capsule, "Cob", v, Vector3.zero, new Vector3(0.3f, 0.4f, 0.3f) * s, m.Corn);
                    Prim(PrimitiveType.Capsule, "HuskL", v, new Vector3(-0.14f * s, -0.12f * s, 0f), new Vector3(0.16f, 0.32f, 0.16f) * s, m.Leaf, new Vector3(0f, 0f, -20f));
                    Prim(PrimitiveType.Capsule, "HuskR", v, new Vector3(0.14f * s, -0.12f * s, 0f), new Vector3(0.16f, 0.32f, 0.16f) * s, m.Leaf, new Vector3(0f, 0f, 20f));
                    break;
            }
        }

        // ---------------------------------------------------------------- 도우미

        static Transform NewChild(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col) Object.DestroyImmediate(col);
            return go;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        static void AddSceneToBuild(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>프로토타입용 단색 머티리얼 모음. URP 프로젝트면 URP/Lit, 아니면 Standard 셰이더를 쓴다.</summary>
        class Palette
        {
            public readonly Material Overalls = Make("Overalls", new Color32(58, 98, 168, 255));
            public readonly Material Shirt = Make("Shirt", new Color32(206, 72, 60, 255));
            public readonly Material Skin = Make("Skin", new Color32(241, 201, 160, 255));
            public readonly Material Straw = Make("Straw", new Color32(232, 196, 92, 255));
            public readonly Material Boot = Make("Boot", new Color32(70, 52, 40, 255));
            public readonly Material Wood = Make("Wood", new Color32(138, 96, 56, 255));
            public readonly Material White = Make("GooseWhite", new Color32(250, 250, 246, 255));
            public readonly Material WhiteShade = Make("GooseWing", new Color32(222, 224, 220, 255));
            public readonly Material Orange = Make("GooseOrange", new Color32(242, 140, 40, 255));
            public readonly Material Red = Make("Ribbon", new Color32(214, 48, 49, 255));
            public readonly Material Net = Make("Net", new Color32(120, 86, 50, 255));
            public readonly Material Yellow = Make("Yellow", new Color32(255, 210, 63, 255));
            public readonly Material Grass = Make("Grass", new Color32(108, 176, 72, 255));
            public readonly Material Dirt = Make("Dirt", new Color32(196, 156, 104, 255));
            public readonly Material DirtLight = Make("DirtLight", new Color32(222, 190, 140, 255));
            public readonly Material Hay = Make("Hay", new Color32(234, 200, 96, 255));
            public readonly Material Mud = Make("Mud", new Color32(92, 64, 40, 255));
            public readonly Material Dark = Make("Dark", new Color32(52, 48, 46, 255));
            public readonly Material PickupRing = Make("PickupRing", new Color32(255, 236, 150, 255));
            public readonly Material Corn = Make("Corn", new Color32(255, 214, 64, 255));
            public readonly Material Leaf = Make("Leaf", new Color32(122, 184, 82, 255));

            static Shader shader;

            static Shader FindShader()
            {
                if (shader != null) return shader;
                if (GraphicsSettings.currentRenderPipeline != null)
                    shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                return shader;
            }

            static Material Make(string name, Color color)
            {
                string path = MaterialDir + "/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                var sh = FindShader();
                if (mat == null)
                {
                    mat = new Material(sh) { name = name };
                    AssetDatabase.CreateAsset(mat, path);
                }
                else if (sh != null && mat.shader != sh)
                {
                    mat.shader = sh;
                }
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.15f);
                EditorUtility.SetDirty(mat);
                return mat;
            }
        }
    }
}

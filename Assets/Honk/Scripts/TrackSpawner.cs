using System.Collections.Generic;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 농부 앞쪽으로 길 조각, 장애물, 아이템 상자를 계속 만들고 지나간 것은 지운다.
    /// 한 줄(row)에는 막힌 레인이 최대 2개라서 항상 지나갈 길이 세 개는 남는다.
    /// </summary>
    public partial class TrackSpawner : MonoBehaviour
    {
        public HonkConfig config;
        public Transform farmer;

        [Header("원본 (씬 안의 비활성 오브젝트)")]
        public GameObject groundChunk;
        public Obstacle hayBale;
        public Obstacle cart;
        public Obstacle mudPuddle;
        public ItemPickup netPickup;
        public ItemPickup megaphonePickup;
        public ItemPickup cornPickup;

        readonly List<GameObject> grounds = new List<GameObject>();
        readonly List<Obstacle> obstacles = new List<Obstacle>();
        readonly List<ItemPickup> pickups = new List<ItemPickup>();
        readonly int[] laneOrder = new int[HonkLanes.Count];

        Transform spawnRoot;
        float nextChunkZ;
        float nextRowZ;
        bool holdRows;
        bool keepGround; // 끝 연출에서 뒤쪽에 깐 바닥은 지우지 않는다.
        // 연출이 끝난 뒤 첫 줄이 나오는 거리. 너무 가까우면 눈앞에서 갑자기 생기고, 멀면 빈 길이 길다.
        const float ResumeAhead = 45f;

        /// <summary>깔린 장애물과 아이템을 치우고 ResumeRows까지 새로 만들지 않는다.</summary>
        public void HoldRows()
        {
            holdRows = true;
            foreach (var o in obstacles) if (o) Destroy(o.gameObject);
            foreach (var p in pickups) if (p) Destroy(p.gameObject);
            obstacles.Clear();
            pickups.Clear();
        }

        /// <summary>끝 연출: 길을 비우고, 돌아선 카메라에 보이도록 뒤쪽 바닥을 더 깐다.</summary>
        public void ClearForScene()
        {
            HoldRows();
            keepGround = true;
            if (!groundChunk || grounds.Count == 0) return;
            float length = config.chunkLength;
            float z = grounds[0].transform.position.z - length * 0.5f;
            while (z > farmer.position.z - 160f)
            {
                z -= length;
                grounds.Insert(0, MakeChunk(z));
            }
        }

        public void ResumeRows()
        {
            holdRows = false;
            nextRowZ = farmer.position.z + ResumeAhead;
        }

        void Awake()
        {
            for (int i = 0; i < laneOrder.Length; i++) laneOrder[i] = i;
            if (groundChunk)
            {
                LayoutGround(groundChunk.transform, config.laneWidth);
                StyleFence(groundChunk.transform);
                ApplyMap();
            }
            if (mudPuddle && mudPuddle.visual) StyleMud(mudPuddle.visual.Find("Mud"));
            BuildAppleBox();
            if (cart && cart.visual) StyleCart(cart.visual);
            StyleJumpObstacles();
            spawnRoot = new GameObject("Spawned Track").transform;
        }

        // 길 양옆의 막대 울타리를 울타리 모델로 바꾼다. 원본 길 조각에 붙여 두면 복제마다 따라온다.
        void StyleFence(Transform ground)
        {
            if (!Resources.Load<GameObject>("Props/Fence")) return;
            foreach (var part in ground.GetComponentsInChildren<Transform>(true))
                if (part.name == "Rail" || part.name == "Post") part.gameObject.SetActive(false);

            const float Length = 2.5f;
            float x = config.laneWidth * HonkLanes.Count * 0.5f + 1.2f;
            int count = Mathf.RoundToInt(config.chunkLength / Length);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < count; i++)
                {
                    var piece = PropModels.Attach(ground, "Fence", Length, 2f, false, 90f);
                    piece.localPosition = new Vector3(side * x, 0f, -config.chunkLength * 0.5f + (i + 0.5f) * Length);
                    // 조각이 많아서 그림자는 끈다.
                    foreach (var renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
        }

        Obstacle appleBox;

        // 기본 맵의 큰 장애물. 수레를 복제해 판정(점프 불가, 거위는 넘음)은 그대로 두고 모양만 사과 상자로 바꾼다.
        // StyleCart가 수레 모양을 붙이기 전에 복제해야 한다.
        void BuildAppleBox()
        {
            var box = Resources.Load<GameObject>("Maps/Scenery/AppleBoxScenery");
            if (!box || !cart || !cart.visual) return;
            appleBox = Instantiate(cart, cart.transform.parent);
            appleBox.name = "AppleBox";
            foreach (Transform old in appleBox.visual) old.gameObject.SetActive(false);
            var crate = Instantiate(box, appleBox.visual, false);
            crate.transform.localScale = box.transform.localScale * 0.75f; // 수레 높이(약 1.9), 레인 2.5 안
            foreach (var c in crate.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        }

        // 점프 장애물: 건초 자리는 밀더미. 점프 높이(1.6)보다 낮게 맞춘다.
        void StyleJumpObstacles()
        {
            if (!hayBale || !hayBale.visual) return;
            float width = config.laneWidth * 0.92f; // 옆 레인을 넘지 않는 선

            if (Resources.Load<GameObject>("Props/MillHeap"))
            {
                foreach (Transform old in hayBale.visual) old.gameObject.SetActive(false);
                PropModels.Attach(hayBale.visual, "MillHeap", width, 1.5f);
            }
        }

        Mesh wagon;
        Material[] wagonMaterials;

        // Batch the timber, wheel rims, spokes and tied bales once for all cart copies.
        void StyleCart(Transform visual)
        {
            var bed = visual.Find("Bed");
            if (!bed) return;
            var timber = bed.GetComponent<MeshRenderer>().sharedMaterial;
            var cube = bed.GetComponent<MeshFilter>().sharedMesh;
            var colors = new Color32[] {
                new Color32(76, 38, 22, 255), new Color32(186, 94, 42, 255),
                new Color32(235, 153, 69, 255), new Color32(48, 45, 47, 255),
                new Color32(255, 200, 55, 255), new Color32(255, 236, 154, 255)
            };
            wagonMaterials = new Material[colors.Length];
            var groups = new List<CombineInstance>[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                groups[i] = new List<CombineInstance>();
                wagonMaterials[i] = new Material(timber) { color = colors[i] };
            }
            void Board(int color, float x, float y, float z, float w, float h, float d, float angle = 0f)
            {
                groups[color].Add(new CombineInstance {
                    mesh = cube, transform = Matrix4x4.TRS(new Vector3(x, y, z),
                        Quaternion.Euler(0, 0, angle), new Vector3(w, h, d))
                });
            }

            Board(0, 0.21f, 0.63f, 0, 1.52f, 0.16f, 1.42f);
            Board(3, 0.25f, 0.51f, 0, 0.15f, 0.15f, 1.94f);
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 0.68f;
                // Two projecting shafts and raised slatted sides.
                Board(0, -0.7f, 0.51f, side * 0.48f, 0.95f, 0.11f, 0.12f, 17f);
                Board(2, -1.04f, 0.41f, side * 0.48f, 0.27f, 0.135f, 0.15f, 17f);
                for (int row = 0; row < 3; row++)
                {
                    float y = 0.79f + 0.19f * row;
                    Board(row == 2 ? 2 : 1, 0.21f, y, z, 1.56f, 0.155f, 0.08f);
                    Board(1, 0.21f + side * 0.72f, y, 0, 0.09f, 0.155f, 1.3f);
                }
                foreach (float x in new[] { -0.45f, 0.87f })
                {
                    Board(0, x, 0.96f, z * 1.08f, 0.11f, 0.83f, 0.09f);
                    Board(3, x, 1.19f, z * 1.16f, 0.065f, 0.065f, 0.03f);
                }

                float axle = side * 0.88f;
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * 22.5f;
                    float x = Mathf.Cos(angle * Mathf.Deg2Rad), y = Mathf.Sin(angle * Mathf.Deg2Rad);
                    Board(3, 0.25f + x * 0.49f, 0.53f + y * 0.49f, axle, 0.095f, 0.21f, 0.16f, angle);
                    Board(2, 0.25f + x * 0.421f, 0.53f + y * 0.421f, axle, 0.06f, 0.18f, 0.135f, angle);
                    if (i < 4) Board(2, 0.25f, 0.53f, axle, 0.85f, 0.067f, 0.09f, angle * 2f);
                }
                Board(0, 0.25f, 0.53f, axle, 0.23f, 0.23f, 0.26f, 45f);
                Board(2, 0.25f, 0.53f, side * 1.02f, 0.13f, 0.13f, 0.07f);

                float bale = 0.21f + side * 0.32f;
                float top = side == 1 ? 1.87f : 1.68f;
                Board(4, bale, top - 0.39f, 0, 0.6f, 0.78f, 1.2f);
                foreach (float band in new[] { -0.33f, 0.33f })
                    Board(0, bale, top - 0.39f, band, 0.615f, 0.81f, 0.055f);
                for (int i = 0; i < 4; i++)
                    Board(5, bale - 0.22f + 0.14f * i, top - 0.04f * (i % 2), 0, 0.055f, 0.025f, 1.22f);
                Board(2, bale, top - 0.2f, -0.605f, 0.47f, 0.055f, 0.02f);
            }

            var parts = new CombineInstance[groups.Length];
            for (int i = 0; i < groups.Length; i++)
            {
                var part = new Mesh();
                part.CombineMeshes(groups[i].ToArray());
                parts[i] = new CombineInstance { mesh = part };
            }
            wagon = new Mesh { name = "Farm cart" };
            wagon.CombineMeshes(parts, false, false);
            foreach (var part in parts) Destroy(part.mesh);
            foreach (Transform child in visual) child.gameObject.SetActive(false);
            visual.gameObject.AddComponent<MeshFilter>().sharedMesh = wagon;
            visual.gameObject.AddComponent<MeshRenderer>().sharedMaterials = wagonMaterials;
        }

        // 바닥 그림(Resources/Ground, 9:16). 그림 한 장이 길 조각 하나의 길이를 덮는다.
        Material sand;
        Material[] meadows;

        // map이 null이면 기본 바닥 그림, 아니면 그 맵의 그림.
        void StyleGround(Transform ground, string map)
        {
            float tileWidth = config.chunkLength * 9f / 16f;
            if (sand) Destroy(sand);
            if (meadows != null) foreach (var meadow in meadows) Destroy(meadow);
            meadows = null;
            sand = TiledMaterial(ground.Find("Path"), map == null ? "Ground/Sand" : "Maps/" + map + "_ground", tileWidth);
            if (sand) ground.Find("Path").GetComponent<MeshRenderer>().sharedMaterial = sand;
            var grass = ground.Find("Grass");
            var first = TiledMaterial(grass, map == null ? "Ground/Grass1" : "Maps/" + map + "_grassA", tileWidth);
            var second = TiledMaterial(grass, map == null ? "Ground/Grass2" : "Maps/" + map + "_grassB", tileWidth);
            if (first && second) meadows = new[] { first, second };
        }

        static Material TiledMaterial(Transform surface, string name, float tileWidth)
        {
            var texture = Resources.Load<Texture2D>(name);
            if (!surface || !texture) return null;
            var material = new Material(surface.GetComponent<MeshRenderer>().sharedMaterial)
            {
                color = Color.white,
                mainTexture = texture,
                mainTextureScale = new Vector2(surface.localScale.x / tileWidth, 1f)
            };
            return material;
        }

        Mesh mudMesh;
        Material wetMud, glint;

        // Build once on the template. All spawned puddles share the same mesh and materials.
        void StyleMud(Transform surface)
        {
            if (!surface) return;
            var renderer = surface.GetComponent<MeshRenderer>();
            var earth = renderer.sharedMaterial;
            wetMud = new Material(earth) { color = new Color32(139, 76, 46, 255) };
            wetMud.SetFloat("_Smoothness", 0.8f);
            glint = new Material(earth) { color = new Color32(245, 192, 133, 255) };
            renderer.sharedMaterials = new[] { earth, wetMud, glint };
            surface.localScale = Vector3.one;
            var vertices = new List<Vector3>();
            var faces = new[] { new List<int>(), new List<int>(), new List<int>() };

            void Patch(int layer, float x, float z, float rx, float rz, float roughness = 0f)
            {
                const int steps = 40;
                int center = vertices.Count;
                var origin = new Vector3(x, 0.018f + layer * 0.024f, z);
                vertices.Add(origin);
                for (int i = 0; i < steps; i++)
                {
                    float a = 2f * Mathf.PI * i / steps;
                    float r = 1f + roughness * (Mathf.Sin(5f * a) + 0.6f * Mathf.Cos(9f * a));
                    vertices.Add(origin + new Vector3(rx * Mathf.Sin(a) * r, 0f, rz * Mathf.Cos(a) * r));
                    faces[layer].Add(center);
                    faces[layer].Add(center + 1 + i);
                    faces[layer].Add(center + 1 + (i + 1) % steps);
                }
            }

            Patch(0, 0, 0, 0.91f, 0.91f, 0.12f);
            Patch(1, 0, 0, 0.73f, 0.72f, 0.11f);
            Patch(0, -0.92f, 0.55f, 0.14f, 0.1f);
            Patch(0, 0.81f, -0.67f, 0.17f, 0.13f);
            Patch(0, 1.01f, -0.46f, 0.07f, 0.06f);
            Patch(0, -0.54f, -0.92f, 0.09f, 0.08f);
            Patch(2, -0.21f, 0.31f, 0.27f, 0.048f);
            Patch(2, -0.39f, 0.16f, 0.11f, 0.038f);
            Patch(2, 0.29f, -0.29f, 0.18f, 0.048f);
            mudMesh = new Mesh { name = "Mud splatter", subMeshCount = faces.Length };
            mudMesh.SetVertices(vertices);
            for (int i = 0; i < faces.Length; i++) mudMesh.SetTriangles(faces[i], i);
            mudMesh.RecalculateNormals();
            surface.GetComponent<MeshFilter>().sharedMesh = mudMesh;
        }

        void OnDestroy()
        {
            if (sand) Destroy(sand);
            if (meadows != null) foreach (var meadow in meadows) Destroy(meadow);
            if (wagon) Destroy(wagon);
            if (wagonMaterials != null)
                foreach (var material in wagonMaterials) Destroy(material);
            if (mudMesh) Destroy(mudMesh);
            if (wetMud) Destroy(wetMud);
            if (glint) Destroy(glint);
        }

        // The saved prototype may still have only the two original lane dividers.
        public static void LayoutGround(Transform ground, float width)
        {
            var path = ground.Find("Path");
            var line = ground.Find("LaneLineL");
            if (!path || !line) return;
            float half = width * HonkLanes.Count * 0.5f;
            var size = path.localScale;
            size.x = 2f * half + 0.6f;
            path.localScale = size;
            foreach (Transform child in ground)
            {
                if (child.name != "Rail" && child.name != "Post") continue;
                var pos = child.localPosition;
                pos.x = Mathf.Sign(pos.x) * (half + 1.4f);
                child.localPosition = pos;
            }
            for (int i = 1; i < HonkLanes.Count; i++)
            {
                string key = i == HonkLanes.Center ? "LaneLineL" :
                    i == HonkLanes.Center + 1 ? "LaneLineR" : "Divider" + i;
                var divider = ground.Find(key);
                if (!divider)
                {
                    divider = Instantiate(line, ground, false);
                    divider.name = key;
                }
                divider.localPosition = new Vector3(i * width - half, 0.005f, 0f);
            }
        }

        public void ResetTrack()
        {
            holdRows = false;
            keepGround = false;
            foreach (var g in grounds) if (g) Destroy(g);
            foreach (var o in obstacles) if (o) Destroy(o.gameObject);
            foreach (var p in pickups) if (p) Destroy(p.gameObject);
            grounds.Clear();
            obstacles.Clear();
            pickups.Clear();

            float z = farmer.position.z;
            nextChunkZ = z - config.chunkLength;
            nextRowZ = z + config.safeStartLength;
            Fill();
        }

        void Update()
        {
            Fill();
            Cleanup();
        }

        void Fill()
        {
            float limit = farmer.position.z + config.spawnAhead;

            while (nextChunkZ < limit)
            {
                if (groundChunk) grounds.Add(MakeChunk(nextChunkZ));
                nextChunkZ += config.chunkLength;
            }

            while (!holdRows && nextRowZ < limit)
            {
                SpawnRow(nextRowZ);
                nextRowZ += Random.Range(config.rowSpacingMin, config.rowSpacingMax);
            }
        }

        GameObject MakeChunk(float startZ)
        {
            var chunk = Make(groundChunk, new Vector3(0f, 0f, startZ + config.chunkLength * 0.5f));
            Dress(chunk.transform, Mathf.Abs(Mathf.RoundToInt(startZ / config.chunkLength)));
            return chunk;
        }

        // 풀밭 1번과 2번이 길을 따라 번갈아 나오고, 길가에 소품을 놓는다.
        void Dress(Transform chunk, int index)
        {
            var grass = chunk.Find("Grass");
            if (meadows != null && grass) grass.GetComponent<MeshRenderer>().sharedMaterial = meadows[index % 2];
            Decorate(chunk, index);
        }

        void SpawnRow(float z)
        {
            for (int i = laneOrder.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (laneOrder[i], laneOrder[j]) = (laneOrder[j], laneOrder[i]);
            }

            int hardCount = 0;
            foreach (int lane in laneOrder)
            {
                if (Random.value < config.obstacleChance && hardCount < 2)
                {
                    var template = PickObstacle();
                    if (!template) continue;
                    if (template.kind != ObstacleKind.Slow) hardCount++;
                    SpawnObstacle(template, lane, z);
                }
                else if (Random.value < config.pickupChance)
                {
                    SpawnPickup(lane, z);
                }
            }
        }

        Obstacle PickObstacle()
        {
            float r = Random.value;
            if (r < config.jumpWeight) return hayBale;
            // 기본 맵은 수레 자리에 사과 상자, 나머지 맵은 수레.
            if (r < config.jumpWeight + config.blockWeight) return appleBox && HonkSkins.MapSelected == 0 ? appleBox : cart;
            return mudPuddle;
        }

        Obstacle SpawnObstacle(Obstacle template, int lane, float z)
        {
            var go = Make(template.gameObject, new Vector3(HonkLanes.X(lane, config.laneWidth), 0f, z));
            var o = go.GetComponent<Obstacle>();
            o.lane = lane;
            obstacles.Add(o);
            return o;
        }

        void SpawnPickup(int lane, float z)
        {
            ItemPickup template;
            switch (Random.Range(0, 3))
            {
                case 0: template = netPickup; break;
                case 1: template = megaphonePickup; break;
                default: template = cornPickup; break;
            }
            if (!template) return;
            var go = Make(template.gameObject, new Vector3(HonkLanes.X(lane, config.laneWidth), 0f, z));
            pickups.Add(go.GetComponent<ItemPickup>());
        }

        GameObject Make(GameObject template, Vector3 position)
        {
            var go = Instantiate(template, position, Quaternion.identity, spawnRoot);
            go.SetActive(true);
            return go;
        }

        void Cleanup()
        {
            float cut = farmer.position.z - config.despawnBehind;
            float half = config.chunkLength * 0.5f;

            grounds.RemoveAll(g =>
            {
                if (!g) return true;
                if (!keepGround && g.transform.position.z + half < cut) { Destroy(g); return true; }
                return false;
            });
            obstacles.RemoveAll(o =>
            {
                if (!o) return true;
                if (o.Z < cut) { Destroy(o.gameObject); return true; }
                return false;
            });
            pickups.RemoveAll(p =>
            {
                if (!p) return true;
                if (p.transform.position.z < cut) { Destroy(p.gameObject); return true; }
                return false;
            });
        }

        /// <summary>lane 레인에서 fromZ보다 앞, range 이내의 가장 가까운 장애물.</summary>
        public Obstacle FindAhead(int lane, float fromZ, float range, bool ignoreSlow)
        {
            Obstacle best = null;
            float bestZ = float.MaxValue;
            foreach (var o in obstacles)
            {
                if (!o || o.Knocked || o.lane != lane) continue;
                if (ignoreSlow && o.kind == ObstacleKind.Slow) continue;
                float z = o.Z;
                if (z > fromZ && z <= fromZ + range && z < bestZ)
                {
                    best = o;
                    bestZ = z;
                }
            }
            return best;
        }

        /// <summary>lane 레인에서 z 위치와 겹치는 장애물.</summary>
        public Obstacle FindAt(int lane, float z, float halfDepth, bool ignoreSlow)
        {
            foreach (var o in obstacles)
            {
                if (!o || o.Knocked || o.lane != lane) continue;
                if (ignoreSlow && o.kind == ObstacleKind.Slow) continue;
                if (Mathf.Abs(o.Z - z) <= halfDepth) return o;
            }
            return null;
        }
    }
}

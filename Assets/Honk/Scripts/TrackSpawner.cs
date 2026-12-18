using System.Collections.Generic;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 농부 앞쪽으로 길 조각, 장애물, 아이템 상자를 계속 만들고 지나간 것은 지운다.
    /// 한 줄(row)에는 막힌 레인이 최대 (레인 수 - 2)개라서 항상 지나갈 길이 둘은 남는다.
    /// </summary>
    public class TrackSpawner : MonoBehaviour
    {
        public HonkConfig config;
        public Transform farmer;

        [Header("원본 (씬 안의 비활성 오브젝트)")]
        public GameObject groundChunk;
        public Obstacle hayBale;
        public Obstacle cart;
        public Obstacle mudPuddle;
        public Obstacle featherPile;
        public ItemPickup netPickup;
        public ItemPickup megaphonePickup;
        public ItemPickup cornPickup;

        readonly List<GameObject> grounds = new List<GameObject>();
        readonly List<Obstacle> obstacles = new List<Obstacle>();
        readonly List<ItemPickup> pickups = new List<ItemPickup>();
        readonly int[] laneOrder = BuildLaneOrder();

        static int[] BuildLaneOrder()
        {
            var order = new int[HonkLanes.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            return order;
        }

        Transform spawnRoot;
        readonly List<Material> grassMaterials = new List<Material>(); // 길 조각마다 번갈아 쓰는 잔디
        int groundCount;
        GameManager game;
        HonkArtSet scenery; // 길가 배경 모델이 들어 있는 아트 세트
        float nextChunkZ;
        float nextRowZ;

        /// <summary>아트 세트의 모델을 길, 장애물, 아이템 상자 원본에 적용한다. 이후 복제되는 것은 모두 새 모델을 쓴다.</summary>
        public void ApplyArt(HonkArtSet art)
        {
            scenery = art;
            if (groundChunk) HonkArt.Apply(groundChunk.transform, art.ground);
            // 맵 스킨을 골랐으면 그 그림을, 아니면(또는 그 칸이 비었으면) 기본 그림을 쓴다
            var map = HonkSkins.CurrentMap(art);
            // 하늘: 크리스마스 맵은 눈, 그 밖에는 구름
            HonkWeather.Set(map != null && !string.IsNullOrEmpty(map.name) && map.name.Contains("Christmas"));
            Sprite groundSprite = map != null && map.ground ? map.ground : art.groundTexture;
            Sprite grassSpriteA = map != null && map.grassA ? map.grassA : art.grassTextureA;
            Sprite grassSpriteB = map != null && map.grassB ? map.grassB : art.grassTextureB;
            if (groundChunk && groundSprite)
            {
                // 기본 길(흙길 판)에 길 그림을 입힌다. 길 한 조각에 그림 한 장
                foreach (var r in groundChunk.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name != "Path" || !r.sharedMaterial) continue;
                    var mat = new Material(r.sharedMaterial) { name = "Path (textured)" };
                    mat.mainTexture = groundSprite.texture;
                    mat.color = Color.white;
                    r.sharedMaterial = mat;
                }
            }

            ApplyRoadEdge(map != null && map.roadEdge ? map.roadEdge : art.roadEdge);

            // 잔디 그림: 조각마다 번갈아 입힌다
            grassMaterials.Clear();
            if (groundChunk)
            {
                Renderer grass = null;
                foreach (var r in groundChunk.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "Grass" && r.sharedMaterial) grass = r;
                if (grass)
                {
                    foreach (var sprite in new[] { grassSpriteA, grassSpriteB })
                    {
                        if (!sprite) continue;
                        sprite.texture.wrapMode = TextureWrapMode.Repeat; // 가로로 이어 붙이려면 반복이어야 한다
                        var mat = new Material(grass.sharedMaterial) { name = "Grass (textured)" };
                        mat.mainTexture = sprite.texture;
                        mat.mainTextureScale = new Vector2(Mathf.Max(1f, art.grassTilesAcross), 1f);
                        mat.color = Color.white;
                        grassMaterials.Add(mat);
                    }
                }
            }
            if (hayBale) HonkArt.Apply(hayBale.transform, art.hayBale);
            if (cart) HonkArt.Apply(cart.transform, art.cart);
            if (mudPuddle) HonkArt.Apply(mudPuddle.transform, art.mudPuddle);
            if (featherPile) HonkArt.Apply(featherPile.transform, art.featherPile);
            if (netPickup) HonkArt.Apply(netPickup.transform, art.netPickup);
            if (megaphonePickup) HonkArt.Apply(megaphonePickup.transform, art.megaphonePickup);
            if (cornPickup) HonkArt.Apply(cornPickup.transform, art.cornPickup);
        }

        void Awake()
        {
            spawnRoot = new GameObject("Spawned Track").transform;
        }

        public void ResetTrack()
        {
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
                if (groundChunk)
                {
                    var chunk = Make(groundChunk, new Vector3(0f, 0f, nextChunkZ + config.chunkLength * 0.5f));
                    grounds.Add(chunk);
                    if (grassMaterials.Count > 0)
                    {
                        var mat = grassMaterials[groundCount % grassMaterials.Count];
                        foreach (var r in chunk.GetComponentsInChildren<Renderer>(true))
                            if (r.name == "Grass") r.sharedMaterial = mat;
                    }
                    Decorate(chunk.transform);
                    groundCount++;
                }
                nextChunkZ += config.chunkLength;
            }

            while (nextRowZ < limit)
            {
                SpawnRow(nextRowZ);
                nextRowZ += Random.Range(config.rowSpacingMin, config.rowSpacingMax);
            }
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
                if (Random.value < config.obstacleChance && hardCount < HonkLanes.Count - 2)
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
            if (r < config.jumpWeight + config.blockWeight) return cart;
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

        /// <summary>
        /// 길 조각 하나의 양옆을 꾸민다 (울타리 바깥이라 달리는 데는 영향 없음).
        /// 사과나무는 드문드문, 사과 상자는 울타리 바로 밖에 가끔, 헛간은 조각 4개마다 한쪽에 하나.
        /// 조각의 자식으로 붙이므로 조각이 치워질 때 같이 사라진다.
        /// </summary>
        void Decorate(Transform chunk)
        {
            if (!scenery) return;
            var map = HonkSkins.CurrentMap(scenery);
            Texture barnSkin = map != null ? map.barn : null, treeSkin = map != null ? map.tree : null, boxSkin = map != null ? map.box : null;
            // 맵 스킨이 프랍을 다른 모델로 바꾸면 그 모델을 그대로 쓴다 (그림은 모델에 이미 입혀져 있다)
            ModelSlot barnSlot = scenery.sceneryBarn, treeSlot = scenery.sceneryTree, boxSlot = scenery.sceneryBox;
            if (map != null && map.barnModel) { barnSlot = Ready(map.barnModel); barnSkin = null; }
            if (map != null && map.treeModel) { treeSlot = Ready(map.treeModel); treeSkin = null; }
            if (map != null && map.boxModel) { boxSlot = Ready(map.boxModel); boxSkin = null; }
            float half = config.chunkLength * 0.5f;
            float fence = config.laneWidth * HonkLanes.Count * 0.5f + 1.2f;
            foreach (float side in new[] { -1f, 1f })
            {
                bool barnHere = groundCount % 4 == 2 && (side < 0f) == (groundCount % 8 == 2);
                if (barnHere)
                {
                    // 길 쪽과 카메라 쪽을 비스듬히 바라보게
                    PlaceScenery(chunk, barnSlot, new Vector3(side * (fence + 8.3f), 0f, Random.Range(-2f, 2f)), 180f - side * 40f, 1f, barnSkin);
                }
                else
                {
                    int trees = Random.Range(1, 3);
                    for (int i = 0; i < trees; i++)
                    {
                        float z = Mathf.Lerp(-half, half, (i + Random.Range(0.2f, 0.8f)) / trees);
                        PlaceScenery(chunk, treeSlot, new Vector3(side * (fence + Random.Range(2.5f, 7f)), 0f, z), 180f + Random.Range(-30f, 30f), Random.Range(0.85f, 1.2f), treeSkin);
                    }
                }
                if (Random.value < 0.45f)
                {
                    float z = Random.Range(-half + 1f, half - 1f);
                    PlaceScenery(chunk, boxSlot, new Vector3(side * (fence + 1f), 0f, z), 180f + Random.Range(-35f, 35f), 1f, boxSkin);
                    if (Random.value < 0.5f)
                        PlaceScenery(chunk, boxSlot, new Vector3(side * (fence + 1.2f), 0f, z + 1.25f), 180f + Random.Range(-35f, 35f), 0.9f, boxSkin);
                }
            }
        }

        const string EdgeName = "RoadEdge";
        Material edgeMaterial;

        /// <summary>
        /// 길 양쪽 가장자리에 풀(눈)이 번져 들어온 띠를 덮는다. 길 조각 원본에 납작한 판 두 장을 붙여 두면 복제되는 조각마다 따라온다.
        /// 그림의 투명한 부분은 잘라 내고(알파 컷) 풀과 같은 재질로 그려서, 옆의 풀밭과 빛, 안개가 똑같이 먹는다.
        /// </summary>
        void ApplyRoadEdge(Sprite sprite)
        {
            if (!groundChunk) return;
            Renderer grass = null;
            foreach (var r in groundChunk.GetComponentsInChildren<Renderer>(true))
                if (r.name == "Grass" && r.sharedMaterial) grass = r;

            var holder = groundChunk.transform.Find(EdgeName);
            if (!sprite || !grass)
            {
                if (holder) holder.gameObject.SetActive(false);
                return;
            }
            if (!holder)
            {
                holder = new GameObject(EdgeName).transform;
                holder.SetParent(groundChunk.transform, false);
                float pathHalf = config.laneWidth * HonkLanes.Count * 0.5f + 0.3f;
                // 길 안쪽 0.9m에서 평평하게 시작해 울타리 쪽(바깥 0.9m)으로 갈수록 높아지는 풀 둔덕
                const float inward = 0.9f, outward = 0.9f, rise = 0.42f;
                float flat = inward + outward;
                float width = Mathf.Sqrt(flat * flat + rise * rise);
                float tilt = Mathf.Atan2(rise, flat) * Mathf.Rad2Deg;
                foreach (float side in new[] { -1f, 1f })
                {
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    var col = quad.GetComponent<Collider>();
                    if (col) Destroy(col);
                    quad.name = side < 0f ? "EdgeLeft" : "EdgeRight";
                    quad.transform.SetParent(holder, false);
                    quad.transform.localPosition = new Vector3(side * (pathHalf - inward + flat * 0.5f), 0.015f + rise * 0.5f, 0f);
                    // 눕힌 뒤, 바깥쪽이 들리게 기울인다
                    quad.transform.localRotation = Quaternion.Euler(0f, 0f, side * tilt) * Quaternion.Euler(90f, 0f, 0f);
                    // 그림의 오른쪽(풀)이 길 바깥을 향하게: 왼쪽 것은 좌우를 뒤집는다
                    quad.transform.localScale = new Vector3(side * width, config.chunkLength, 1f);
                    var qr = quad.GetComponent<Renderer>();
                    qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            holder.gameObject.SetActive(true);

            if (!edgeMaterial) edgeMaterial = new Material(grass.sharedMaterial) { name = "RoadEdge" };
            sprite.texture.wrapMode = TextureWrapMode.Repeat;
            edgeMaterial.mainTexture = sprite.texture;
            // 그림 한 장이 세로 5m쯤 되게 이어 붙인다
            float tileLength = (config.laneWidth * 0.65f) * sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
            edgeMaterial.mainTextureScale = new Vector2(1f, Mathf.Max(1f, Mathf.Round(config.chunkLength / Mathf.Max(0.5f, tileLength))));
            edgeMaterial.color = Color.white;
            // 알파 컷 (URP Lit과 Standard 둘 다 같은 키워드)
            if (edgeMaterial.HasProperty("_AlphaClip")) edgeMaterial.SetFloat("_AlphaClip", 1f);
            if (edgeMaterial.HasProperty("_Mode")) edgeMaterial.SetFloat("_Mode", 1f);
            if (edgeMaterial.HasProperty("_Cutoff")) edgeMaterial.SetFloat("_Cutoff", 0.5f);
            edgeMaterial.EnableKeyword("_ALPHATEST_ON");
            edgeMaterial.SetOverrideTag("RenderType", "TransparentCutout");
            edgeMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = edgeMaterial;
        }

        /// <summary>옷장의 맵 미리보기용 길 조각 하나: 지금 맵 스킨의 길, 잔디, 길가 프랍이 실제 게임과 같은 방식으로 놓인다.</summary>
        public GameObject MakePreviewChunk(Transform parent)
        {
            if (!groundChunk) return null;
            var chunk = Instantiate(groundChunk, parent);
            chunk.transform.localPosition = Vector3.zero;
            chunk.transform.localRotation = Quaternion.identity;
            chunk.SetActive(true);
            if (grassMaterials.Count > 0)
            {
                var mat = grassMaterials[groundCount % grassMaterials.Count];
                foreach (var r in chunk.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "Grass") r.sharedMaterial = mat;
            }
            Decorate(chunk.transform);
            groundCount++;
            foreach (var c in chunk.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            return chunk;
        }

        public float ChunkLength => config.chunkLength;

        /// <summary>크기와 위치가 이미 맞춰진 프리팹을 그대로 놓기 위한 칸</summary>
        static ModelSlot Ready(GameObject prefab) => new ModelSlot { prefab = prefab, scale = 1f };

        public static void PlaceScenery(Transform parent, ModelSlot slot, Vector3 localPosition, float yaw, float size, Texture skin = null)
        {
            if (slot == null || !slot.HasModel) return;
            var holder = new GameObject("Scenery").transform;
            holder.SetParent(parent, false);
            holder.localPosition = localPosition;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            holder.localScale = Vector3.one * size;
            var inst = Instantiate(slot.prefab, holder);
            inst.transform.localPosition = slot.positionOffset;
            inst.transform.localRotation = Quaternion.Euler(slot.rotationOffset);
            inst.transform.localScale = slot.prefab.transform.localScale * slot.scale;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            if (skin) HonkSkins.Apply(inst.transform, skin); // 맵 스킨
        }

        void SpawnPickup(int lane, float z)
        {
            // 거위가 멀수록 확성기(화면 전체 공격)가, 가까울수록 투망(맞히기 어려움)이 잘 나온다
            if (!game) game = FindFirstObjectByType<GameManager>();
            float far = game ? Mathf.InverseLerp(config.boostNearDistance, config.boostFarDistance, game.Distance) : 0.5f;
            float netWeight = Mathf.Lerp(config.pickupNearNetWeight, config.pickupRareWeight, far);
            float megaphoneWeight = Mathf.Lerp(config.pickupRareWeight, config.pickupFarMegaphoneWeight, far);
            const float cornWeight = 1f;
            float roll = Random.value * (netWeight + megaphoneWeight + cornWeight);
            ItemPickup template = roll < netWeight ? netPickup : roll < netWeight + megaphoneWeight ? megaphonePickup : cornPickup;
            if (!template) return;
            var go = Make(template.gameObject, new Vector3(HonkLanes.X(lane, config.laneWidth), 0f, z));
            pickups.Add(go.GetComponent<ItemPickup>());
        }

        public void SpawnFeatherPile(int lane, float z)
        {
            if (featherPile) SpawnObstacle(featherPile, lane, z);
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
                if (g.transform.position.z + half < cut) { Destroy(g); return true; }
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

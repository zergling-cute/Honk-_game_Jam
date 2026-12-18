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
        float nextChunkZ;
        float nextRowZ;

        /// <summary>아트 세트의 모델을 길, 장애물, 아이템 상자 원본에 적용한다. 이후 복제되는 것은 모두 새 모델을 쓴다.</summary>
        public void ApplyArt(HonkArtSet art)
        {
            if (groundChunk) HonkArt.Apply(groundChunk.transform, art.ground);
            if (groundChunk && art.groundTexture)
            {
                // 기본 길(흙길 판)에 길 그림을 입힌다. 길 한 조각에 그림 한 장
                foreach (var r in groundChunk.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name != "Path" || !r.sharedMaterial) continue;
                    var mat = new Material(r.sharedMaterial) { name = "Path (textured)" };
                    mat.mainTexture = art.groundTexture.texture;
                    mat.color = Color.white;
                    r.sharedMaterial = mat;
                }
            }

            // 잔디 그림: 조각마다 번갈아 입힌다
            grassMaterials.Clear();
            if (groundChunk)
            {
                Renderer grass = null;
                foreach (var r in groundChunk.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "Grass" && r.sharedMaterial) grass = r;
                if (grass)
                {
                    foreach (var sprite in new[] { art.grassTextureA, art.grassTextureB })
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

        void SpawnPickup(int lane, float z)
        {
            ItemPickup template;
            switch (Random.Range(0, 3)) // 아이템 3종
            {
                case 0: template = netPickup; break;
                case 1: template = megaphonePickup; break;
                default: template = cornPickup; break;
            }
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

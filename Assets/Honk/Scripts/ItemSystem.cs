using System;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 방해 아이템 3종(투망, 확성기, 옥수수)의 보유 수, 선택, 재사용 대기, 발사를 처리한다.
    /// 투망: 같은 레인일 때만 명중, 거위 감속.
    /// 확성기: 레인 상관없이 즉시 명중, 거위 멈칫. 재사용 대기가 길다.
    /// 옥수수: 던지면 거위가 농부 쪽으로 한 레인만 끌려와 멈춰 먹는다.
    /// </summary>
    public class ItemSystem : MonoBehaviour
    {
        public HonkConfig config;
        public GameManager game;
        public FarmerController farmer;
        public GooseAI goose;
        public SwipeInput input;

        [Header("투사체 원본 (씬 안의 비활성 오브젝트)")]
        public ItemProjectile netProjectile;
        public ItemProjectile cornProjectile;

        readonly int[] charges = new int[3];
        readonly float[] readyAt = new float[3];

        public event Action OnChanged;

        public event Action OnShout;
        public event Action<ItemType> OnHit;
        public event Action OnMiss;
        public event Action<ItemType> OnUsed;
        /// <summary>재사용 대기 중인 아이템을 누른 경우.</summary>
        public event Action<ItemType> OnBlocked;
        Mesh castNet;
        Material cord, rim;

        void Awake()
        {
            if (!netProjectile || !goose.netVisual) return;
            var source = netProjectile.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            cord = new Material(source) { color = new Color32(255, 228, 156, 255) };
            rim = new Material(source) { color = new Color32(40, 69, 92, 255) };
            castNet = BuildCastNet();
            AttachNet(goose.netVisual.transform, 1.08f, 0.1f);
        }

        void AttachNet(Transform root, float scale, float offset)
        {
            foreach (Transform old in root) old.gameObject.SetActive(false);
            var shape = new GameObject("CastNet", typeof(MeshFilter), typeof(MeshRenderer));
            shape.transform.SetParent(root, false);
            shape.transform.localPosition = Vector3.up * offset;
            shape.transform.localScale = Vector3.one * scale;
            shape.GetComponent<MeshFilter>().sharedMesh = castNet;
            shape.GetComponent<MeshRenderer>().sharedMaterials = new[] { cord, rim };
        }

        // Stagger the knots on successive rings to create an open diamond weave.
        static Mesh BuildCastNet()
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new[] { new System.Collections.Generic.List<int>(), new System.Collections.Generic.List<int>() };
            void Strand(Vector3 a, Vector3 b, float width, int material)
            {
                int start = vertices.Count;
                var frame = Quaternion.FromToRotation(Vector3.forward, b - a);
                var indices = triangles[material];
                for (int i = 0; i < 5; i++)
                {
                    float theta = i * Mathf.PI * 0.5f;
                    Vector3 side = frame * new Vector3(Mathf.Cos(theta), Mathf.Sin(theta), 0f) * width;
                    vertices.Add(a + side);
                    vertices.Add(b + side);
                    if (i == 0) continue;
                    int j = start + 2 * i;
                    indices.Add(j - 2); indices.Add(j); indices.Add(j - 1);
                    indices.Add(j); indices.Add(j + 1); indices.Add(j - 1);
                }
            }
            Vector3 Knot(int row, int index)
            {
                float angle = (index + row * 0.5f) * Mathf.PI / 6f;
                float r = Mathf.Sin(row * Mathf.PI / 10f);
                return new Vector3(r * Mathf.Cos(angle), 1.5f * Mathf.Cos(row * Mathf.PI / 10f), r * Mathf.Sin(angle));
            }
            for (int i = 0; i < 12; i++)
            {
                for (int row = 1; row <= 5; row++)
                {
                    Strand(Knot(row, i), Knot(row - 1, i), 0.031f, 0);
                    if (row > 1) Strand(Knot(row, i), Knot(row - 1, i + 1), 0.031f, 0);
                }
                var edge = Knot(5, i);
                Strand(edge, Knot(5, i + 1), 0.054f, 1);
                Strand(edge - Vector3.up * 0.07f, edge + Vector3.up * 0.09f, 0.11f, 1);
            }
            var mesh = new Mesh { name = "Weighted cast net", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            for (int i = 0; i < 2; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            return mesh;
        }

        void OnDestroy()
        {
            if (castNet) Destroy(castNet);
            if (cord) Destroy(cord);
            if (rim) Destroy(rim);
        }

        void OnEnable()
        {
            if (!input) return;
            input.OnSelectSlot += UseSlot;
        }

        void OnDisable()
        {
            if (!input) return;
            input.OnSelectSlot -= UseSlot;
        }

        public static string Name(ItemType type)
        {
            switch (type)
            {
                case ItemType.Net: return "투망";
                case ItemType.Megaphone: return "확성기";
                default: return "옥수수";
            }
        }

        ItemProjectile flying;
        float unlockAt;
        float lockDuration;
        public bool Locked => flying || Time.time < unlockAt;
        public float Lock01 => flying ? 1f :
            Mathf.Clamp01((unlockAt - Time.time) / Mathf.Max(0.001f, lockDuration));

        public void ResetItems()
        {
            if (flying) Destroy(flying.gameObject);
            flying = null;
            unlockAt = 0f;
            for (int i = 0; i < charges.Length; i++)
            {
                charges[i] = config.startingCharges;
                readyAt[i] = 0f;
            }
            OnChanged?.Invoke();
        }

        public int GetCharges(ItemType type) => charges[(int)type];

        public float CooldownOf(ItemType type)
        {
            switch (type)
            {
                case ItemType.Net: return config.netCooldown;
                case ItemType.Megaphone: return config.megaphoneCooldown;
                default: return config.cornCooldown;
            }
        }

        /// <summary>남은 재사용 대기 비율(1 = 방금 사용, 0 = 준비 완료).</summary>
        public float Cooldown01(ItemType type)
        {
            float cd = CooldownOf(type);
            if (cd <= 0f) return 0f;
            return Mathf.Clamp01((readyAt[(int)type] - Time.time) / cd);
        }

        public void Add(ItemType type)
        {
            int i = (int)type;
            if (charges[i] >= config.maxCharges)
            {
                game.Notify(Name(type) + " 가득 참");
                return;
            }
            charges[i]++;
            game.Notify(Name(type) + " 획득!");
            OnChanged?.Invoke();
        }

        public void UseSlot(int index)
        {
            if (!game.IsPlaying || game.Escaping || goose.Fleeing || index < 0 || index >= charges.Length) return;
            var type = (ItemType)index;
            if (Locked || Time.time < readyAt[index])
            {
                OnBlocked?.Invoke(type);
                return;
            }
            if (charges[index] <= 0) return;
            if (type != ItemType.Megaphone && !Launch(type)) return;

            charges[index]--;
            readyAt[index] = Time.time + CooldownOf(type);
            if (type == ItemType.Megaphone)
            {
                ApplyHit(type, farmer.Lane);
                OnShout?.Invoke();
            }
            OnUsed?.Invoke(type);
            OnChanged?.Invoke();
        }

        bool Launch(ItemType type)
        {
            bool net = type == ItemType.Net;
            var projectile = Spawn(net ? netProjectile : cornProjectile);
            if (!projectile) return false;
            flying = projectile;
            int lane = farmer.Lane;
            projectile.unfoldNet = net;
            if (type == ItemType.Corn && Resources.Load<GameObject>("Props/CornModel"))
            {
                // 던진 옥수수도 3D 모델. art가 비어 있으면 투사체가 통째로 돈다.
                foreach (Transform old in projectile.transform) old.gameObject.SetActive(false);
                PropModels.Attach(projectile.transform, "CornModel", 1.2f, 1.2f, true);
            }
            else projectile.art = ItemArt.Attach(projectile.transform, type, net ? 2.6f : 1.4f);
            projectile.Launch(farmer.transform.position + new Vector3(0f, 1.6f, 0.5f),
                // 옥수수는 거위가 실제로 끌려갈 차선(농부 쪽 한 칸)에 떨어진다.
                () => new Vector3(HonkLanes.X(net ? lane : goose.CornLane(lane), config.laneWidth),
                    net ? 0.12f : 0.2f, goose.transform.position.z + (net ? 0f : 1.5f)),
                config.projectileFlightTime, config.projectileArc + (net ? 0f : 1f),
                () =>
                {
                    if (projectile != flying) return;
                    flying = null;
                    ApplyHit(type, lane);
                });
            return true;
        }

        void ApplyHit(ItemType type, int lane)
        {
            if (!game.IsPlaying || Time.time < unlockAt) return;
            if (type == ItemType.Net && goose.Lane != lane)
            {
                game.Notify("빗나갔다! 같은 레인에서 던져라");
                OnMiss?.Invoke();
                return;
            }

            lockDuration = Mathf.Max(0f, config.itemHitLockTime);
            unlockAt = Time.time + lockDuration;
            switch (type)
            {
                case ItemType.Net:
                    goose.ApplyNet();
                    game.Notify("투망 명중! 거위가 느려졌다");
                    break;
                case ItemType.Megaphone:
                    goose.ApplyMegaphone();
                    game.Notify("거기 서! 거위가 멈칫했다");
                    break;
                default:
                    goose.ApplyCorn(lane);
                    game.Notify("옥수수다! 거위가 끌려온다");
                    break;
            }
            OnHit?.Invoke(type);
        }

        static ItemProjectile Spawn(ItemProjectile template)
        {
            if (!template) return null;
            var p = Instantiate(template);
            p.gameObject.SetActive(true);
            return p;
        }
    }
}

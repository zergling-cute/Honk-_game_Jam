using System;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 방해 아이템 3종(투망, 확성기, 옥수수)의 보유 수, 선택, 재사용 대기, 발사를 처리한다.
    /// 투망: 같은 레인일 때만 명중, 거위 감속.
    /// 확성기: 레인 상관없이 즉시 명중, 거위 멈칫. 재사용 대기가 길다.
    /// 옥수수: 농부가 있는 레인으로 던지면 거위가 그 레인으로 끌려와 멈춰 먹는다.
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
        public ItemProjectile megaphoneWave;
        public ItemProjectile cornProjectile;

        readonly int[] charges = new int[3];
        readonly float[] readyAt = new float[3];

        public int Selected { get; private set; }
        public event Action OnChanged;

        void OnEnable()
        {
            if (!input) return;
            input.OnUseItem += UseSelected;
            input.OnSelectSlot += Select;
        }

        void OnDisable()
        {
            if (!input) return;
            input.OnUseItem -= UseSelected;
            input.OnSelectSlot -= Select;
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

        public void ResetItems()
        {
            for (int i = 0; i < charges.Length; i++)
            {
                charges[i] = config.startingCharges;
                readyAt[i] = 0f;
            }
            Selected = 0;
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
            if (charges[Selected] == 0) Selected = i;
            game.Notify(Name(type) + " 획득!");
            OnChanged?.Invoke();
        }

        public void Select(int index)
        {
            if (index < 0 || index >= charges.Length) return;
            Selected = index;
            OnChanged?.Invoke();
        }

        public void UseSelected()
        {
            if (!game.IsPlaying) return;

            int i = Selected;
            var type = (ItemType)i;

            if (charges[i] <= 0)
            {
                game.Notify(Name(type) + " 없음! 길에서 주워라");
                return;
            }
            if (Time.time < readyAt[i])
            {
                game.Notify("아직 준비 중");
                return;
            }

            charges[i]--;
            readyAt[i] = Time.time + CooldownOf(type);
            Launch(type);

            if (charges[i] == 0)
            {
                for (int k = 1; k < charges.Length; k++)
                {
                    int next = (i + k) % charges.Length;
                    if (charges[next] > 0)
                    {
                        Selected = next;
                        break;
                    }
                }
            }
            OnChanged?.Invoke();
        }

        void Launch(ItemType type)
        {
            Vector3 from = farmer.transform.position + new Vector3(0f, 1.6f, 0.5f);
            int lane = farmer.Lane;
            float laneX = HonkLanes.X(lane, config.laneWidth);

            switch (type)
            {
                case ItemType.Net:
                {
                    var p = Spawn(netProjectile);
                    if (!p) return;
                    p.Launch(from,
                        () => new Vector3(laneX, 0.8f, goose.transform.position.z),
                        config.projectileFlightTime, config.projectileArc,
                        () =>
                        {
                            if (goose.Lane == lane)
                            {
                                goose.ApplyNet();
                                game.Notify("투망 명중! 거위가 느려졌다");
                            }
                            else
                            {
                                game.Notify("빗나갔다! 같은 레인에서 던져라");
                            }
                        });
                    break;
                }
                case ItemType.Megaphone:
                {
                    var p = Spawn(megaphoneWave);
                    if (!p) return;
                    p.Launch(from,
                        () => goose.transform.position + Vector3.up,
                        0.35f, 0f,
                        () =>
                        {
                            goose.ApplyMegaphone();
                            game.Notify("거기 서! 거위가 멈칫했다");
                        });
                    break;
                }
                default:
                {
                    var p = Spawn(cornProjectile);
                    if (!p) return;
                    p.Launch(from,
                        () => new Vector3(laneX, 0.2f, goose.transform.position.z + 1.5f),
                        config.projectileFlightTime, config.projectileArc + 1f,
                        () =>
                        {
                            goose.ApplyCorn(lane);
                            game.Notify("옥수수다! 거위가 끌려온다");
                        });
                    break;
                }
            }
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

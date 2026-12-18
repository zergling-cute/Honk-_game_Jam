using System;
using System.Collections;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 방해 아이템 3종(투망, 확성기, 옥수수)의 보유 수, 선택, 재사용 대기, 발사를 처리한다.
    /// 투망: 같은 레인일 때만 명중, 거위 감속.
    /// 확성기: 날아가는 물건 없이, 화난 농부가 뜬 뒤 거위가 놀라 멈칫한다. 재사용 대기가 길다.
    /// 옥수수: 던지면 거위가 군침을 흘리고, 옥수수 쪽으로 한 레인 끌려와 멈춰 먹는다.
    /// 투망과 확성기는 재사용 대기를 공유하고, 옥수수만 따로 돈다.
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
        float sharedReadyAt;      // 투망 + 확성기 공유
        float sharedCooldown = 1f;

        // 아이템마다 따로 쿨타임 (honk-prototype 브랜치 방식). 예전에는 투망과 확성기가 쿨타임을 같이 썼다
        static bool IsShared(ItemType type) => false;

        float unlockAt;
        float lockDuration = 1f;
        /// <summary>아이템이 거위에게 맞은 직후: 잠깐 모든 아이템을 못 쓴다</summary>
        public bool Locked => Time.time < unlockAt;

        public void LockAfterHit()
        {
            lockDuration = Mathf.Max(0f, config.itemHitLockTime);
            unlockAt = Time.time + lockDuration;
        }

        public int Selected { get; private set; }
        public event Action OnChanged;
        /// <summary>확성기를 쓴 순간 호출된다 (HUD의 화난 농부 팝업용).</summary>
        public event Action OnMegaphoneUsed;

        void OnEnable()
        {
            if (!input) return;
            input.OnUseItem += UseSelected;
            input.OnSelectSlot += SelectAndUse;
        }

        void OnDisable()
        {
            if (!input) return;
            input.OnUseItem -= UseSelected;
            input.OnSelectSlot -= SelectAndUse;
        }

        /// <summary>아트 세트의 투사체 모델을 원본에 적용한다.</summary>
        public void ApplyArt(HonkArtSet art)
        {
            if (netProjectile) HonkArt.Apply(netProjectile.transform, art.netProjectile);
            if (megaphoneWave) HonkArt.Apply(megaphoneWave.transform, art.megaphoneWave);
            if (cornProjectile) HonkArt.Apply(cornProjectile.transform, art.cornProjectile);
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
            sharedReadyAt = 0f;
            }
            unlockAt = 0f;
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
            if (IsShared(type))
                return sharedCooldown <= 0f ? 0f : Mathf.Clamp01((sharedReadyAt - Time.time) / sharedCooldown);
            // 명중 뒤 잠금도 쿨타임처럼 보여 준다
            float locked = lockDuration <= 0f ? 0f : Mathf.Clamp01((unlockAt - Time.time) / lockDuration);
            float cd = CooldownOf(type);
            if (cd <= 0f) return locked;
            return Mathf.Max(locked, Mathf.Clamp01((readyAt[(int)type] - Time.time) / cd));
        }

        public void Add(ItemType type)
        {
            int i = (int)type;
            if (charges[i] >= config.maxCharges)
            {
                game.Cue(new HudCue(CueType.ItemFull, type, charges[i]));
                return;
            }
            charges[i]++;
            if (charges[Selected] == 0) Selected = i;
            game.Cue(new HudCue(CueType.Pickup, type, 1));
            OnChanged?.Invoke();
        }

        public void Select(int index)
        {
            if (index < 0 || index >= charges.Length) return;
            Selected = index;
            OnChanged?.Invoke();
        }

        /// <summary>1, 2, 3 키나 슬롯을 누르면 그 아이템을 골라서 바로 던진다.</summary>
        public void SelectAndUse(int index)
        {
            Select(index);
            UseSelected();
        }

        public void UseSelected()
        {
            if (!game.IsRunning) return; // 시작 연출 중에는 못 던진다

            int i = Selected;
            var type = (ItemType)i;

            if (charges[i] <= 0)
            {
                game.Cue(new HudCue(CueType.ItemEmpty, type));
                return;
            }
            if (Locked || Time.time < (IsShared(type) ? sharedReadyAt : readyAt[i]))
            {
                game.Cue(new HudCue(CueType.ItemNotReady, type));
                return;
            }

            charges[i]--;
            if (IsShared(type))
            {
                sharedCooldown = CooldownOf(type);
                sharedReadyAt = Time.time + sharedCooldown;
            }
            else
            {
                readyAt[i] = Time.time + CooldownOf(type);
            }
            farmer.PlayThrow();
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
                                game.NotifyGooseHit();
                                game.Cue(new HudCue(CueType.NetHit, ItemType.Net));
                            }
                            else
                            {
                                game.Cue(new HudCue(CueType.NetMiss, ItemType.Net));
                            }
                        });
                    break;
                }
                case ItemType.Megaphone:
                {
                    // 날아가는 물건 없음: 화난 농부 → 잠시 뒤 놀란 거위
                    OnMegaphoneUsed?.Invoke();
                    StartCoroutine(MegaphoneReaction());
                    break;
                }
                default:
                {
                    game.Cue(new HudCue(CueType.CornThrown, ItemType.Corn));
                    var p = Spawn(cornProjectile);
                    if (!p) return;
                    p.Launch(from,
                        () => new Vector3(laneX, 0.2f, goose.transform.position.z + 1.5f),
                        config.projectileFlightTime, config.projectileArc + 1f,
                        () =>
                        {
                            goose.ApplyCorn(lane);
                            game.NotifyGooseHit();
                            game.Cue(new HudCue(CueType.CornLure, ItemType.Corn));
                        });
                    break;
                }
            }
        }

        IEnumerator MegaphoneReaction()
        {
            yield return new WaitForSeconds(config.megaphoneReactionDelay);
            if (!game.IsPlaying) yield break;
            goose.ApplyMegaphone();
            game.NotifyGooseHit();
            game.Cue(new HudCue(CueType.MegaphoneHit, ItemType.Megaphone));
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

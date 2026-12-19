using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 도망치는 거위. 앞쪽 장애물을 보고 레인을 바꾸거나 뛰어넘고.
    /// Z 위치는 GameManager가 추격 거리에 맞춰 정해 주고, 이 스크립트는 속도와 레인, 연출만 담당한다.
    /// </summary>
    public class GooseAI : MonoBehaviour
    {
        public HonkConfig config;
        public GameManager game;
        public TrackSpawner track;
        public Transform visual;
        [Tooltip("투망에 걸렸을 때 켜지는 오브젝트")]
        public GameObject netVisual;
        [Tooltip("확성기에 맞거나 부딪혀 멈칫할 때 머리 위에서 도는 오브젝트")]
        public Transform stunVisual;

        public int Lane { get; private set; } = HonkLanes.Center;
        public float CurrentSpeed { get; private set; }
        public bool IsSlowed => Time.time < slowUntil;
        public bool IsStunned => Time.time < stunUntil;
        public bool IsEating => Time.time < eatUntil;

        float sprintCharge;
        float sprintEnd;
        public bool IsSprinting => game.State == GameState.Playing && game.Elapsed < sprintEnd;
        public float SprintProgress => 1f - Mathf.Clamp01((sprintEnd - game.Elapsed) / config.sprintDuration);
        /// <summary>머리 위 게이지. 차오르다가 1이 되면 질주하고, 질주하는 동안 다시 비워진다.</summary>
        public float SprintGauge => IsSprinting ? 1f - SprintProgress : sprintCharge;

        float lastHitTime;
        float openingEnd; // 초보자 보호시간이 끝나는 시각. 농부가 바짝 붙으면 0이 된다.
        public bool Protected => game.Elapsed < openingEnd;
        /// <summary>보호시간이 거리 때문에 끝나 날아서 달아나는 중. 이 동안은 아이템이 통하지 않는다.</summary>
        public bool Fleeing { get; private set; }
        float fleeFrom;
        public bool BreakingAway => game.Elapsed - Mathf.Max(lastHitTime, openingEnd) >= config.breakawayDelay &&
            !IsSlowed && !IsStunned && !IsEating && Time.time >= lureUntil;

        float slowUntil;
        float stunUntil;
        float eatUntil;
        float lureUntil;
        float nextLaneChange;
        float nextDodge;
        Obstacle lastHurdle;
        int hurdles;
        /// <summary>이번 판에 넘은 건초·수레만큼 빨라진 속도.</summary>
        public float HurdleBonus => Mathf.Min(hurdles * config.hurdleSpeedBonus, config.hurdleSpeedMax);
        float xVelocity;
        float hopT = -1f;
        const float CartJumpRange = 3.8f;
        GooseModel model;

        void Awake()
        {
            if (visual) model = GooseModel.Attach(visual);
            HonkSkins.Apply(visual, true);
        }

        public void ResetGoose()
        {
            lastHitTime = sprintEnd = 0f;
            sprintCharge = 0f;
            openingEnd = config.protectTime;
            Fleeing = false;
            Lane = HonkLanes.Center;
            slowUntil = stunUntil = eatUntil = lureUntil = 0f;
            hopT = -1f;
            xVelocity = 0f;
            CurrentSpeed = 0f;
            nextLaneChange = Time.time + config.gooseLaneChangeInterval;
            nextDodge = 0f;
            lastHurdle = null;
            hurdles = 0;

            Vector3 p = transform.position;
            p.x = HonkLanes.X(Lane, config.laneWidth);
            p.y = 0f;
            transform.position = p;
            UpdateVisuals(0f);
        }

        /// <summary>끝 연출: 농부 차선으로 바로 옮기고 걸려 있던 상태를 푼다.</summary>
        public void BeginEnding(int lane)
        {
            Fleeing = false;
            Lane = lane;
            slowUntil = stunUntil = eatUntil = lureUntil = sprintEnd = 0f;
            sprintCharge = 0f;
            hopT = -1f;
            xVelocity = 0f;
            Vector3 p = transform.position;
            p.x = HonkLanes.X(Lane, config.laneWidth);
            transform.position = p;
        }

        public void SetZ(float z)
        {
            Vector3 p = transform.position;
            p.z = z;
            p.y = hopT < 0f ? 0f : 4f * config.gooseHopHeight * hopT * (1f - hopT);
            if (Fleeing)
                p.y = config.protectFleeHeight * Mathf.Sin(Mathf.PI *
                    Mathf.InverseLerp(fleeFrom, config.protectFleeDistance, game.Distance));
            // Sample the arc at the actual track position, even during a sprint or a slow.
            var cart = track.FindAt(Lane, z, CartJumpRange, true);
            float wingProgress = 0f;
            if (cart && cart.kind == ObstacleKind.Block)
            {
                float offset = (z - cart.Z) / CartJumpRange;
                p.y = Mathf.Max(p.y, config.cartJumpHeight * (1f - offset * offset));
                wingProgress = (offset + 1f) * 0.5f;
            }
            if (Fleeing) wingProgress = Mathf.Repeat(Time.time * 1.6f, 1f);
            if (model) model.Flap(wingProgress);
            transform.position = p;
            CountHurdle(z);
        }

        // 건초나 수레의 한가운데를 지나는 순간 한 번만 센다. 진흙은 세지 않는다.
        void CountHurdle(float z)
        {
            if (!game.IsPlaying || Protected || Fleeing || IsStunned || IsEating) return;
            var hurdle = track.FindAt(Lane, z, 2f, true);
            if (!hurdle || hurdle == lastHurdle || z < hurdle.Z) return;
            lastHurdle = hurdle;
            hurdles++;
        }

        /// <summary>놓치기 직전일수록 커지는 아이템 지속 시간 배율. 맞는 순간의 거리로 정한다.</summary>
        public float ItemPower => 1f + config.rubberBandBonus *
            Mathf.InverseLerp(config.rubberBandStart, config.escapeDistance, game.Distance);

        // 막 묶인 상태를 모두 풀고 날아오른다.
        void BeginFleeing()
        {
            openingEnd = 0f;
            slowUntil = stunUntil = eatUntil = lureUntil = sprintEnd = 0f;
            sprintCharge = 0f;
            lastHitTime = game.Elapsed;
            fleeFrom = game.Distance;
            Fleeing = true;
        }

        public void ApplyNet()
        {
            if (Fleeing) return;
            InterruptSprint();
            slowUntil = Time.time + config.netDuration * ItemPower;
        }

        public void ApplyMegaphone()
        {
            if (Fleeing) return;
            InterruptSprint();
            stunUntil = Mathf.Max(stunUntil, Time.time + config.megaphoneStunTime * ItemPower);
        }

        /// <summary>옥수수가 거위를 끌어오는 차선. toward 쪽으로 한 칸만 움직인다.</summary>
        public int CornLane(int toward) =>
            Mathf.Clamp(Lane + System.Math.Sign(toward - Lane), 0, HonkLanes.Count - 1);

        public void ApplyCorn(int toward)
        {
            if (Fleeing) return;
            InterruptSprint();
            Lane = CornLane(toward);
            lureUntil = Time.time + config.cornLureTime * ItemPower;
            eatUntil = Time.time + config.laneChangeTime + config.cornEatTime * ItemPower;
        }

        // 아이템에 맞으면 질주가 끊기고 쌓인 함정 가속도 0이 된다.
        void InterruptSprint()
        {
            hurdles = 0;
            lastHitTime = game.Elapsed;
            sprintEnd = 0f;
            sprintCharge = 0f;
        }

        // 방해를 받는 동안에는 차지 않는다. 아이템을 맞히면 처음부터 다시 찬다.
        void ChargeSprint(float dt)
        {
            if (game.Escaping || config.sprintChance <= 0f || IsSprinting || Protected || Fleeing || IsStunned || IsSlowed ||
                IsEating || Time.time < lureUntil || game.items.Locked) return;
            // 이미 멀리 달아났으면 질주하지 않는다.
            if (game.Distance >= config.sprintMaxDistance)
            {
                sprintCharge = 0f;
                return;
            }
            sprintCharge += dt / config.sprintInterval;
            if (sprintCharge < 1f) return;
            sprintCharge = 0f;
            sprintEnd = game.Elapsed + config.sprintDuration;
        }

        void Update()
        {
            if (game.Frozen) return;
            float now = Time.time;
            float dt = Time.deltaTime;

            if (game.IsPlaying)
            {
                // 보호시간이 다 되거나 농부가 바짝 붙으면 끝내고, 바로 잡히지 않게 날아서 거리를 벌린다.
                if (openingEnd > 0f && !game.Escaping &&
                    (game.Elapsed >= openingEnd || game.Distance <= config.protectEndDistance)) BeginFleeing();
                if (Fleeing && game.Distance >= config.protectFleeDistance) Fleeing = false;
                ChargeSprint(dt);
                float speed = config.gooseSpeed * (Protected ? config.protectSpeedScale : 1f) +
                    config.gooseSpeedRamp * game.Elapsed;
                if (IsStunned || IsEating) speed = 0f;
                else if (IsSlowed) speed *= config.netSpeedMultiplier;
                else if (BreakingAway) speed = Mathf.Max(speed, config.farmerSpeed + config.breakawayLead);
                if (IsSprinting) speed = Mathf.Max(speed, config.farmerSpeed + config.sprintLead);
                if (!IsStunned && !IsEating && !IsSlowed) speed += HurdleBonus;
                // 보호시간의 처음 몇 번은 넘어져도 거위가 덜 달아난다.
                if (Protected && game.farmer.IsStumbling && game.farmer.HitCount <= config.protectHits)
                    speed *= config.protectHitScale;
                if (Fleeing) speed = config.farmerSpeed + config.protectFleeLead;
                CurrentSpeed = speed;
                if (!IsStunned && !Fleeing) Think(now);
            }
            else
            {
                // 놓쳤을 때 연출: 신나게 달려 나가다 마지막 구도에서 멈춘다.
                bool fleeing = game.State == GameState.Escaped && game.HasEndScene && game.SceneProgress < 1f;
                CurrentSpeed = fleeing ? config.gooseSpeed * 1.5f : 0f;
            }

            Vector3 p = transform.position;
            p.x = Mathf.SmoothDamp(p.x, HonkLanes.X(Lane, config.laneWidth), ref xVelocity, config.laneChangeTime * 0.6f);

            if (hopT >= 0f)
            {
                hopT += dt / config.gooseHopDuration;
                if (hopT >= 1f) hopT = -1f;
            }
            transform.position = p;

            UpdateVisuals(dt);
        }

        void Think(float now)
        {
            float z = transform.position.z;

            // Luring fixes the lane but never consumes an obstacle or adds another stun.
            var near = track.FindAt(Lane, z, CartJumpRange, true);
            if (near && near.kind == ObstacleKind.Block) return;
            var ahead = track.FindAhead(Lane, z, config.gooseLookAhead, true);
            if (ahead && ahead.kind == ObstacleKind.Jump && hopT < 0f &&
                ahead.Z - z < config.gooseHopTrigger && !IsEating)
                hopT = 0f;
            if (now >= lureUntil) Dodge(now);
            if (now < lureUntil || (ahead && ahead.kind == ObstacleKind.Block)) return;

            // 시작 연출 중에는 가운데 차선에서 곧장 달아난다.
            if (game.Escaping) nextLaneChange = now + config.gooseLaneChangeInterval;
            if (now >= nextLaneChange)
            {
                nextLaneChange = now + config.gooseLaneChangeInterval * Random.Range(0.6f, 1.4f);
                int dir = Lane == 0 ? 1 : Lane == HonkLanes.Count - 1 ? -1 : (Random.value < 0.5f ? -1 : 1);
                int candidate = Lane + dir;
                var adjacent = track.FindAt(candidate, z, CartJumpRange, true);
                bool intoFarmer = Cornered && candidate == game.farmer.Lane;
                if (!intoFarmer && (!adjacent || adjacent.kind != ObstacleKind.Block)) Lane = candidate;
            }
        }

        bool Cornered => !game.Escaping && game.Distance <= config.dodgeDistance;

        // 잡힐 만큼 가까워졌는데 농부가 같은 차선이면 확률적으로 양옆 차선으로 피한다.
        // 투망·옥수수에 걸린 동안은 잡을 기회로 남긴다.
        void Dodge(float now)
        {
            if (!Cornered || IsSlowed || IsEating || Lane != game.farmer.Lane || now < nextDodge) return;
            nextDodge = now + config.dodgeInterval;
            if (config.dodgeChance <= 0f || Random.value > config.dodgeChance) return;
            int side = Random.value < 0.5f ? -1 : 1;
            if (!TryMove(side)) TryMove(-side);
        }

        bool TryMove(int direction)
        {
            int candidate = Lane + direction;
            if (candidate < 0 || candidate >= HonkLanes.Count) return false;
            var cart = track.FindAt(candidate, transform.position.z, CartJumpRange, true);
            if (cart && cart.kind == ObstacleKind.Block) return false;
            Lane = candidate;
            return true;
        }

        void UpdateVisuals(float dt)
        {
            if (netVisual) netVisual.SetActive(IsSlowed);

            if (stunVisual)
            {
                bool stunned = IsStunned;
                if (stunVisual.gameObject.activeSelf != stunned) stunVisual.gameObject.SetActive(stunned);
                if (stunned) stunVisual.Rotate(0f, 360f * dt, 0f, Space.Self);
            }

            if (model)
            {
                // Still on the title and result screens; faster while sprinting, slower in the net.
                float rate = IsSprinting ? 2.2f : game.Escaping ? 1.8f : IsSlowed ? 0.8f : 1.4f;
                model.SetRunSpeed(game.Celebrating ? 1.6f : CurrentSpeed > 0f ? rate : 0f);
                model.Glow(game.SideBySide);
            }

            if (!visual) return;

            Quaternion rot = Quaternion.identity;
            Vector3 pos = Vector3.zero;
            if (IsEating)
            {
                rot = Quaternion.Euler(25f, 0f, 0f);
            }
            else if (IsStunned)
            {
                rot = Quaternion.Euler(0f, Mathf.Sin(Time.time * 30f) * 15f, 0f);
            }
            else if (IsSprinting)
            {
                pos.y = Mathf.Abs(Mathf.Sin(Time.time * 32f)) * 0.13f;
                rot = Quaternion.Euler(26f, 0f, Mathf.Sin(Time.time * 20f) * 9f);
            }
            else if (CurrentSpeed > 0f && hopT < 0f)
            {
                float rate = IsSlowed ? 9f : 16f;
                pos.y = Mathf.Abs(Mathf.Sin(Time.time * rate)) * 0.1f;
                rot = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * rate * 0.5f) * 10f);
            }

            // 붙잡히면 살짝 들린 채 버둥거린다.
            if (game.Celebrating)
            {
                rot = Quaternion.Euler(-10f, 0f, Mathf.Sin(Time.time * 17f) * 14f);
                pos = new Vector3(0f, 0.45f + Mathf.Abs(Mathf.Sin(Time.time * 17f)) * 0.08f, 0f);
            }

            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-14f * dt);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, rot, k);
            visual.localPosition = Vector3.Lerp(visual.localPosition, pos, k);
        }
    }
}

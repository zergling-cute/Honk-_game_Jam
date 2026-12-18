using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 도망치는 거위. 앞쪽 장애물을 보고 레인을 바꾸거나 뛰어넘고, 가끔 깃털 뭉치를 떨어뜨린다.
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

        float nextSprintCheck;
        float sprintEnd;
        public bool IsSprinting => game.State == GameState.Playing && game.Elapsed < sprintEnd;
        public float SprintProgress => 1f - Mathf.Clamp01((sprintEnd - game.Elapsed) / config.sprintDuration);

        float lastHitTime;
        public bool BreakingAway => game.Elapsed - lastHitTime >= config.breakawayDelay &&
            !IsSlowed && !IsStunned && !IsEating && Time.time >= lureUntil;

        float slowUntil;
        float stunUntil;
        float eatUntil;
        float lureUntil;
        float nextLaneChange;
        float nextDrop;
        float xVelocity;
        float hopT = -1f;
        const float CartJumpRange = 3.8f;
        Transform leftWing, rightWing;
        Vector3 foldedLeft, foldedRight, foldedScale;
        Quaternion leftRest, rightRest;

        void Awake()
        {
            if (!visual) return;
            leftWing = visual.Find("WingL");
            rightWing = visual.Find("WingR");
            if (!leftWing || !rightWing) return;
            foldedLeft = leftWing.localPosition;
            foldedRight = rightWing.localPosition;
            foldedScale = leftWing.localScale;
            leftRest = leftWing.localRotation;
            rightRest = rightWing.localRotation;
        }

        void FlapOverCart(float progress)
        {
            if (!leftWing || !rightWing) return;
            // Three mirrored beats, driven by distance so the wings pause with the jump.
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Min(progress, 1f - progress) * 6f);
            float lift = 12f - 48f * Mathf.Cos(progress * 6f * Mathf.PI);
            float angle = (90f - lift) * open;
            var swing = Quaternion.AngleAxis(angle, Vector3.forward);
            var reverse = Quaternion.AngleAxis(-angle, Vector3.forward);
            Vector3 halfSpan = Vector3.up * (0.59f * open);
            Vector3 shoulder = new Vector3(0.1f * open, 0.1f * open, 0f);
            leftWing.localPosition = foldedLeft + shoulder + swing * halfSpan;
            shoulder.x = -shoulder.x;
            rightWing.localPosition = foldedRight + shoulder + reverse * halfSpan;
            leftWing.localRotation = swing * leftRest;
            rightWing.localRotation = reverse * rightRest;
            leftWing.localScale = rightWing.localScale =
                Vector3.Lerp(foldedScale, new Vector3(0.17f, 1.47f, 0.86f), open);
        }

        public void ResetGoose()
        {
            lastHitTime = sprintEnd = 0f;
            nextSprintCheck = config.sprintInterval;
            Lane = HonkLanes.Center;
            slowUntil = stunUntil = eatUntil = lureUntil = 0f;
            hopT = -1f;
            xVelocity = 0f;
            CurrentSpeed = 0f;
            nextLaneChange = Time.time + config.gooseLaneChangeInterval;
            nextDrop = Time.time + config.gooseDropInterval;

            Vector3 p = transform.position;
            p.x = HonkLanes.X(Lane, config.laneWidth);
            p.y = 0f;
            transform.position = p;
            UpdateVisuals(0f);
        }

        public void SetZ(float z)
        {
            Vector3 p = transform.position;
            p.z = z;
            p.y = hopT < 0f ? 0f : 4f * config.gooseHopHeight * hopT * (1f - hopT);
            // Sample the arc at the actual track position, even during a sprint or a slow.
            var cart = track.FindAt(Lane, z, CartJumpRange, true);
            float wingProgress = 0f;
            if (cart && cart.kind == ObstacleKind.Block)
            {
                float offset = (z - cart.Z) / CartJumpRange;
                p.y = Mathf.Max(p.y, config.cartJumpHeight * (1f - offset * offset));
                wingProgress = (offset + 1f) * 0.5f;
            }
            FlapOverCart(wingProgress);
            transform.position = p;
        }

        public void ApplyNet()
        {
            InterruptSprint();
            slowUntil = Time.time + config.netDuration;
        }

        public void ApplyMegaphone()
        {
            InterruptSprint();
            stunUntil = Mathf.Max(stunUntil, Time.time + config.megaphoneStunTime);
        }

        public void ApplyCorn(int lane)
        {
            InterruptSprint();
            Lane = Mathf.Clamp(lane, 0, HonkLanes.Count - 1);
            lureUntil = Time.time + config.cornLureTime;
            eatUntil = Time.time + config.laneChangeTime + config.cornEatTime;
        }

        void InterruptSprint()
        {
            lastHitTime = game.Elapsed;
            sprintEnd = 0f;
            nextSprintCheck = game.Elapsed + config.sprintInterval;
        }

        void CheckSprint()
        {
            if (game.Elapsed < nextSprintCheck || IsStunned || IsSlowed || IsEating ||
                Time.time < lureUntil || game.items.Locked) return;
            nextSprintCheck = game.Elapsed + config.sprintInterval;
            if (config.sprintChance <= 0f || (config.sprintChance < 1f && Random.value >= config.sprintChance)) return;
            sprintEnd = game.Elapsed + config.sprintDuration;
            nextSprintCheck = sprintEnd + config.sprintInterval;
        }

        void Update()
        {
            if (game.Frozen) return;
            float now = Time.time;
            float dt = Time.deltaTime;

            if (game.IsPlaying)
            {
                CheckSprint();
                float speed = config.gooseSpeed + config.gooseSpeedRamp * game.Elapsed;
                if (IsStunned || IsEating) speed = 0f;
                else if (IsSlowed) speed *= config.netSpeedMultiplier;
                else if (BreakingAway) speed = Mathf.Max(speed, config.farmerSpeed + config.breakawayLead);
                if (IsSprinting) speed = Mathf.Max(speed, config.farmerSpeed + config.sprintLead);
                CurrentSpeed = speed;
                if (!IsStunned) Think(now);
            }
            else
            {
                CurrentSpeed = 0f;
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
            if (now < lureUntil || (ahead && ahead.kind == ObstacleKind.Block)) return;

            if (now >= nextLaneChange)
            {
                nextLaneChange = now + config.gooseLaneChangeInterval * Random.Range(0.6f, 1.4f);
                int dir = Lane == 0 ? 1 : Lane == HonkLanes.Count - 1 ? -1 : (Random.value < 0.5f ? -1 : 1);
                int candidate = Lane + dir;
                var adjacent = track.FindAt(candidate, z, CartJumpRange, true);
                if (!adjacent || adjacent.kind != ObstacleKind.Block) Lane = candidate;
            }

            if (now >= nextDrop)
            {
                nextDrop = now + config.gooseDropInterval * Random.Range(0.7f, 1.3f);
                track.SpawnFeatherPile(Lane, z - 1.5f);
                game.Notify("거위가 깃털을 흘렸다!");
            }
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

            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-14f * dt);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, rot, k);
            visual.localPosition = Vector3.Lerp(visual.localPosition, pos, k);
        }
    }
}

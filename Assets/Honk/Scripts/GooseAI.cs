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

        public int Lane { get; private set; } = 1;
        public float CurrentSpeed { get; private set; }
        public bool IsSlowed => Time.time < slowUntil;
        public bool IsStunned => Time.time < stunUntil;
        public bool IsEating => Time.time < eatUntil;

        float slowUntil;
        float stunUntil;
        float eatUntil;
        float lureUntil;
        float nextLaneChange;
        float nextDrop;
        float xVelocity;
        float hopT = -1f;
        Obstacle lastHit;

        public void ResetGoose()
        {
            Lane = 1;
            slowUntil = stunUntil = eatUntil = lureUntil = 0f;
            hopT = -1f;
            lastHit = null;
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
            transform.position = p;
        }

        public void ApplyNet()
        {
            slowUntil = Time.time + config.netDuration;
        }

        public void ApplyMegaphone()
        {
            stunUntil = Mathf.Max(stunUntil, Time.time + config.megaphoneStunTime);
        }

        public void ApplyCorn(int lane)
        {
            Lane = Mathf.Clamp(lane, 0, HonkLanes.Count - 1);
            lureUntil = Time.time + config.cornLureTime;
            eatUntil = Time.time + config.laneChangeTime + config.cornEatTime;
        }

        void Update()
        {
            float now = Time.time;
            float dt = Time.deltaTime;

            if (game.IsPlaying)
            {
                float speed = config.gooseSpeed + config.gooseSpeedRamp * game.Elapsed;
                if (IsStunned || IsEating) speed = 0f;
                else if (IsSlowed) speed *= config.netSpeedMultiplier;
                CurrentSpeed = speed;
                Think(now);
            }
            else
            {
                CurrentSpeed = 0f;
            }

            Vector3 p = transform.position;
            p.x = Mathf.SmoothDamp(p.x, HonkLanes.X(Lane, config.laneWidth), ref xVelocity, config.laneChangeTime * 0.6f);

            float y = 0f;
            if (hopT >= 0f)
            {
                hopT += dt / config.gooseHopDuration;
                if (hopT >= 1f) hopT = -1f;
                else y = 4f * config.gooseHopHeight * hopT * (1f - hopT);
            }
            p.y = y;
            transform.position = p;

            UpdateVisuals(dt);
        }

        void Think(float now)
        {
            float z = transform.position.z;

            // 옥수수에 끌려가는 동안은 장애물을 피하지 않는다. 부딪히면 멈칫.
            if (now < lureUntil)
            {
                var hit = track.FindAt(Lane, z, 0.9f, true);
                if (hit != null && hit != lastHit && hit.kind != ObstacleKind.Slow)
                {
                    lastHit = hit;
                    hit.Knock();
                    stunUntil = Mathf.Max(stunUntil, now + config.gooseObstacleStunTime);
                    game.Notify("거위가 장애물에 부딪혔다!");
                }
                return;
            }

            var ahead = track.FindAhead(Lane, z, config.gooseLookAhead, true);
            if (ahead != null)
            {
                if (ahead.kind == ObstacleKind.Block)
                {
                    Lane = PickFreeLane(z);
                }
                else if (ahead.kind == ObstacleKind.Jump && hopT < 0f && ahead.Z - z < config.gooseHopTrigger)
                {
                    hopT = 0f;
                }
            }

            if (now >= nextLaneChange)
            {
                nextLaneChange = now + config.gooseLaneChangeInterval * Random.Range(0.6f, 1.4f);
                int dir = Lane == 0 ? 1 : Lane == HonkLanes.Count - 1 ? -1 : (Random.value < 0.5f ? -1 : 1);
                int candidate = Lane + dir;
                if (!IsBlocked(candidate, z)) Lane = candidate;
            }

            if (now >= nextDrop)
            {
                nextDrop = now + config.gooseDropInterval * Random.Range(0.7f, 1.3f);
                track.SpawnFeatherPile(Lane, z - 1.5f);
                game.Notify("거위가 깃털을 흘렸다!");
            }
        }

        bool IsBlocked(int lane, float z)
        {
            var o = track.FindAhead(lane, z - 1f, config.gooseLookAhead, true);
            return o != null && o.kind == ObstacleKind.Block;
        }

        int PickFreeLane(float z)
        {
            int left = Lane - 1;
            int right = Lane + 1;
            bool leftOk = left >= 0 && !IsBlocked(left, z);
            bool rightOk = right < HonkLanes.Count && !IsBlocked(right, z);
            if (leftOk && rightOk) return Random.value < 0.5f ? left : right;
            if (leftOk) return left;
            if (rightOk) return right;
            for (int l = 0; l < HonkLanes.Count; l++)
                if (!IsBlocked(l, z)) return l;
            return Lane;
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

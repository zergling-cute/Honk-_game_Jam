using System;
using UnityEngine;

namespace Honk
{
    /// <summary>플레이어(농부). 자동으로 앞으로 달리고, 레인 이동과 점프, 장애물 충돌, 아이템 줍기를 처리한다.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FarmerController : MonoBehaviour
    {
        public HonkConfig config;
        public GameManager game;
        public SwipeInput input;
        public ItemSystem items;
        [Tooltip("모델이 들어가는 자식 오브젝트. 달리기/넘어짐 연출에 쓴다.")]
        public Transform visual;

        public int Lane { get; private set; } = HonkLanes.Center;
        public float CurrentSpeed { get; private set; }
        public int HitCount { get; private set; }
        public bool IsJumping => jumpT >= 0f;
        public bool IsStumbling => Time.time < stumbleUntil;
        /// <summary>아이템을 맞힌 직후: 장애물을 무시하고 달리는 중</summary>
        public bool IgnoresObstacles => Time.time < ignoreUntil;

        /// <summary>장애물에 부딪혀 넘어질 때마다 호출된다.</summary>
        public event Action OnHit;

        readonly AnimatorLink anim = new AnimatorLink();
        HonkArtSet art;

        float xVelocity;
        float jumpT = -1f;
        float stumbleUntil;
        float slowUntil;
        float ignoreUntil;

        /// <summary>지금부터 seconds초 동안 장애물을 무시한다. 이미 느려져 있었다면 바로 풀린다.</summary>
        public void IgnoreObstacles(float seconds)
        {
            ignoreUntil = Mathf.Max(ignoreUntil, Time.time + seconds);
            slowUntil = 0f;
        }

        void OnEnable()
        {
            if (!input) return;
            input.OnHorizontal += HandleHorizontal;
            input.OnJump += HandleJump;
        }

        void OnDisable()
        {
            if (!input) return;
            input.OnHorizontal -= HandleHorizontal;
            input.OnJump -= HandleJump;
        }

        /// <summary>넣은 모델에 Animator가 있으면 연결한다. 연결되면 코드로 하는 흔들림 연출 대신 애니메이션을 쓴다.</summary>
        public void BindAnimator(HonkArtSet artSet)
        {
            art = artSet;
            anim.Bind(transform);
        }

        public void PlayThrow()
        {
            if (art) anim.Trigger(art.throwTrigger);
        }

        public void PlayCaught()
        {
            if (art) anim.Trigger(art.caughtTrigger);
        }

        public void ResetFarmer()
        {
            Lane = HonkLanes.Center;
            jumpT = -1f;
            stumbleUntil = 0f;
            slowUntil = 0f;
            ignoreUntil = 0f;
            HitCount = 0;
            xVelocity = 0f;
            CurrentSpeed = 0f;
            transform.position = new Vector3(HonkLanes.X(Lane, config.laneWidth), 0f, 0f);
            if (visual)
            {
                visual.localRotation = Quaternion.identity;
                visual.localPosition = Vector3.zero;
            }
        }

        void HandleHorizontal(int direction)
        {
            if (!game.IsRunning || IsStumbling) return;
            Lane = Mathf.Clamp(Lane + direction, 0, HonkLanes.Count - 1);
        }

        void HandleJump()
        {
            if (!game.IsRunning || IsJumping || IsStumbling) return;
            jumpT = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            float speed = 0f;
            if (game.IsRunning)
            {
                speed = config.farmerSpeed;
                if (IsStumbling) speed = 0f;
                else if (Time.time < slowUntil) speed *= config.slowZoneMultiplier;
            }
            CurrentSpeed = speed;

            Vector3 p = transform.position;
            p.z += speed * dt;
            p.x = Mathf.SmoothDamp(p.x, HonkLanes.X(Lane, config.laneWidth), ref xVelocity, config.laneChangeTime * 0.6f);

            float y = 0f;
            if (jumpT >= 0f)
            {
                jumpT += dt / config.jumpDuration;
                if (jumpT >= 1f) jumpT = -1f;
                else y = 4f * config.jumpHeight * jumpT * (1f - jumpT);
            }
            p.y = y;
            transform.position = p;

            AnimateVisual(dt);
        }

        void AnimateVisual(float dt)
        {
            if (!visual) return;

            // 장애물 무시 중에는 몸이 통통 커졌다 작아진다 (끝나기 0.6초 전부터 잦아듦)
            float left = ignoreUntil - Time.time;
            float pulse = left > 0f ? Mathf.Abs(Mathf.Sin(Time.time * 16f)) * 0.12f * Mathf.Clamp01(left / 0.6f) : 0f;
            visual.localScale = Vector3.one * (1f + pulse);

            // 거위를 놓쳤다: 시작하자마자 앞으로 철퍼덕 넘어져 그대로 엎드려 있다
            // 거위를 잡았다: 기뻐서 폴짝폴짝 뛰며 좌우로 들썩인다
            if (game.Celebrating)
            {
                float hop = Mathf.Abs(Mathf.Sin(Time.time * 8.5f));
                visual.localPosition = new Vector3(0f, hop * 0.75f, 0f);
                if (anim.Active)
                {
                    anim.Float(art.speedParam, 0f);
                    anim.Float(art.runRateParam, 1.3f); // 신나서 발을 구른다
                    anim.Bool(art.jumpParam, false);
                    visual.localRotation = Quaternion.identity;
                }
                else
                {
                    float joy = 1f - Mathf.Exp(-14f * dt);
                    visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(-12f, 0f, Mathf.Sin(Time.time * 8.5f) * 12f), joy);
                }
                return;
            }

            if ((game.IsEnding && !game.EndingCaught) || game.State == GameState.Escaped)
            {
                if (anim.Active)
                {
                    anim.Float(art.speedParam, 0f);
                    anim.Float(art.runRateParam, 0f);
                    anim.Bool(art.jumpParam, false);
                }
                float fall = 1f - Mathf.Exp(-14f * dt);
                visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(86f, 0f, -8f), fall);
                visual.localPosition = Vector3.Lerp(visual.localPosition, new Vector3(0f, 0.3f, 0.2f), fall);
                return;
            }

            if (anim.Active)
            {
                anim.Float(art.speedParam, CurrentSpeed);
                // 달리기 재생 배율 (달리기 동작 하나만 있는 모델용): 멈추면 0, 진흙에서는 느리게
                anim.Float(art.runRateParam, CurrentSpeed <= 0.01f ? 0f : Mathf.Clamp(CurrentSpeed / Mathf.Max(0.01f, config.farmerSpeed), 0.5f, 1.5f));
                anim.Bool(art.jumpParam, IsJumping);
                visual.localRotation = Quaternion.identity;
                visual.localPosition = Vector3.zero;
                return;
            }

            Quaternion targetRot = Quaternion.identity;
            Vector3 targetPos = Vector3.zero;

            if (game.State == GameState.Caught)
            {
                // 몸을 날려 거위를 덥석 안는 자세
                targetRot = Quaternion.Euler(70f, 0f, 0f);
                targetPos = new Vector3(0f, 0.3f, 0.6f);
            }
            else if (IsStumbling)
            {
                targetRot = Quaternion.Euler(-35f, 0f, 25f);
            }
            else if (CurrentSpeed > 0f && !IsJumping)
            {
                targetPos.y = Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.12f;
                targetRot = Quaternion.Euler(8f, 0f, Mathf.Sin(Time.time * 7f) * 4f);
            }

            float k = 1f - Mathf.Exp(-12f * dt);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, targetRot, k);
            visual.localPosition = Vector3.Lerp(visual.localPosition, targetPos, k);
        }

        void OnTriggerEnter(Collider other)
        {
            if (!game.IsPlaying) return;

            var pickup = other.GetComponentInParent<ItemPickup>();
            if (pickup != null)
            {
                items.Add(pickup.type);
                pickup.Collect();
                return;
            }

            var obstacle = other.GetComponentInParent<Obstacle>();
            if (obstacle == null || obstacle.Knocked) return;

            if (IgnoresObstacles)
            {
                // 무시 중: 단단한 장애물은 튕겨 내고 그대로 달린다. 진흙과 깃털은 그냥 지나간다
                if (obstacle.kind != ObstacleKind.Slow) obstacle.Knock();
                return;
            }

            if (obstacle.kind == ObstacleKind.Slow)
            {
                // 같은 바닥을 밟고 있는 동안 그림이 계속 뜨지 않게, 느려짐이 풀렸을 때만 알린다
                bool fresh = Time.time >= slowUntil;
                slowUntil = Time.time + config.slowZoneTime;
                if (fresh) game.Cue(new HudCue(obstacle.IsFeathers ? CueType.FarmerFeathers : CueType.FarmerMud));
                return;
            }

            obstacle.Knock();
            HitCount++;
            stumbleUntil = Time.time + config.stumbleTime;
            jumpT = -1f;
            OnHit?.Invoke();
            if (art) anim.Trigger(art.stumbleTrigger);
            game.Cue(new HudCue(CueType.FarmerStumble));
        }
    }
}

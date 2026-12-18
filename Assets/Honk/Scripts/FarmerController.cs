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

        public event System.Action<float> OnDamage;
        public event System.Action<Obstacle> OnTripped;
        float xVelocity;
        float jumpT = -1f;
        float stumbleUntil;
        float slowUntil;
        FarmerModel model;

        void Awake()
        {
            if (visual) model = FarmerModel.Attach(visual);
            HonkSkins.Apply(visual, false);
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

        public void ResetFarmer()
        {
            Lane = HonkLanes.Center;
            jumpT = -1f;
            stumbleUntil = 0f;
            slowUntil = 0f;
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
            if (!game.IsPlaying || game.Escaping || IsStumbling) return;
            Lane = Mathf.Clamp(Lane + direction, 0, HonkLanes.Count - 1);
        }

        void HandleJump()
        {
            if (!game.IsPlaying || game.Escaping || IsJumping || IsStumbling) return;
            jumpT = 0f;
        }

        void Update()
        {
            if (game.Frozen)
            {
                if (model) model.SetRunSpeed(0f);
                return;
            }
            float dt = Time.deltaTime;

            float speed = 0f;
            if (game.IsPlaying)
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

            // 잡았으면 신나서 발을 구른다.
            if (model) model.SetRunSpeed(game.Celebrating ? 1.3f : IsStumbling ? 0f : speed / config.farmerSpeed);
            AnimateVisual(dt);
        }

        void AnimateVisual(float dt)
        {
            if (!visual) return;

            Quaternion targetRot = Quaternion.identity;
            Vector3 targetPos = Vector3.zero;

            if (game.Celebrating)
            {
                // 폴짝폴짝 뛰며 좌우로 들썩인다.
                targetPos.y = Mathf.Abs(Mathf.Sin(Time.time * 8.5f)) * 0.75f;
                targetRot = Quaternion.Euler(-12f, 0f, Mathf.Sin(Time.time * 8.5f) * 12f);
            }
            else if (game.State == GameState.Escaped && game.HasEndScene)
            {
                // 놓쳤다: 앞으로 철퍼덕 넘어져 엎드린다.
                targetRot = Quaternion.Euler(86f, 0f, -8f);
                targetPos = new Vector3(0f, 0.3f, 0.2f);
            }
            else if (game.State == GameState.Caught)
            {
                // 몸을 날려 거위를 덥석 안는 자세
                targetRot = Quaternion.Euler(70f, 0f, 0f);
                targetPos = new Vector3(0f, 0.3f, 0.6f);
            }
            else if (IsStumbling)
            {
                targetRot = Quaternion.Euler(-35f, 0f, 25f);
            }
            else if (!model && CurrentSpeed > 0f && !IsJumping)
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

            if (obstacle.kind == ObstacleKind.Slow)
            {
                OnDamage?.Invoke(0.55f);
                OnTripped?.Invoke(obstacle);
                slowUntil = Time.time + config.slowZoneTime;
                return;
            }

            obstacle.Knock();
            HitCount++;
            OnDamage?.Invoke(1f);
            OnTripped?.Invoke(obstacle);
            stumbleUntil = Time.time + config.stumbleTime;
            jumpT = -1f;
            game.Notify("쿵! 넘어졌다");
        }
    }
}

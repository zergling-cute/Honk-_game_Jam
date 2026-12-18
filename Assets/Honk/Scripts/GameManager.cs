using System;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 게임 흐름(대기 → 플레이 → 포획/놓침)과 농부-거위 사이 추격 거리를 관리한다.
    /// 거리 = 이전 거리 + (거위 속도 - 농부 속도) × 시간. 0m가 되면 포획, escapeDistance를 넘으면 놓침.
    /// 거위 속도는 실제로 빨라졌다 느려졌다 하므로(GooseAI) 거리도 진짜로 가까워졌다 멀어졌다 한다.
    ///
    /// 거위 가속: 아이템으로 boostCheckTime초 동안 방해를 안 당할 때마다 boostChance 확률로
    /// boostDuration초 동안 기본 속도의 boostSpeedMultiplier배로 달렸다가 원래 속도로 돌아온다.
    /// 아이템이 거위에게 맞으면(투망, 확성기, 옥수수) 타이머가 처음부터 다시 돌고, 가속 중이면 바로 끝난다.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public HonkConfig config;
        public FarmerController farmer;
        public GooseAI goose;
        public TrackSpawner track;
        public ItemSystem items;
        public SwipeInput input;
        [Tooltip("3D 모델과 UI 이미지를 넣는 아트 세트. 비어 있는 칸은 기본 모델/그림을 쓴다.")]
        public HonkArtSet art;

        public GameState State { get; private set; } = GameState.Ready;
        public float Distance { get; private set; }
        public float Elapsed { get; private set; }
        public int Stars { get; private set; }
        public bool IsPlaying => State == GameState.Playing;
        /// <summary>설정창이 열려 있거나 3, 2, 1을 세는 중</summary>
        public bool IsPaused => State == GameState.Paused || State == GameState.Resuming;
        /// <summary>돌아오기 카운트다운에서 남은 시간(초)</summary>
        public float ResumeRemaining => State == GameState.Resuming ? Mathf.Max(0f, resumeAt - Time.unscaledTime) : 0f;

        /// <summary>다음 가속 판정까지 찬 정도(0~1). 가속 중에는 남은 가속 시간 비율.</summary>
        public float BoostGauge
        {
            get
            {
                if (boostRemaining > 0f) return config.boostDuration <= 0f ? 0f : Mathf.Clamp01(boostRemaining / config.boostDuration);
                return config.boostCheckTime <= 0f ? 0f : Mathf.Clamp01(calmTimer / config.boostCheckTime);
            }
        }

        /// <summary>거위가 가속 중인지</summary>
        public bool Boosting => boostRemaining > 0f;

        /// <summary>시작 키(스페이스)로 바로 시작하지 못하게 막는다 (메인 화면 연출, 설정창 중).</summary>
        public bool StartLocked { get; set; }

        public event Action<GameState> OnStateChanged;
        public event Action<HudCue> OnCue;

        float calmTimer;
        float boostRemaining;
        float resumeAt;

        void Awake()
        {
#if UNITY_EDITOR
            // 예전 버전 설정 에셋이면 새 값으로 옮긴다(컴파일 직후 바로 Play를 눌러 자동 업데이트가 건너뛰어진 경우 대비)
            if (config && config.Migrate())
            {
                UnityEditor.EditorUtility.SetDirty(config);
                Debug.Log("[Honk] HonkConfig를 새 버전 값으로 업데이트했습니다 (v" + HonkConfig.CurrentDataVersion + ").");
            }
#endif
            ApplyArt();
        }

        /// <summary>아트 세트의 모델을 농부, 거위, 장애물, 아이템 원본에 적용한다. 에디터에서도 부를 수 있다.</summary>
        public void ApplyArt()
        {
            if (!art) return;
            HonkIcons.SetArt(art);
            if (farmer) HonkArt.Apply(farmer.transform, art.farmer);
            if (goose) HonkArt.Apply(goose.transform, art.goose);
            if (track) track.ApplyArt(art);
            if (items) items.ApplyArt(art);
            if (Application.isPlaying)
            {
                if (farmer) farmer.BindAnimator(art);
                if (goose) goose.BindAnimator(art);
            }
        }

        void OnEnable()
        {
            if (input)
            {
                input.OnJump += HandleStartKey;
                input.OnBack += HandleBack;
            }
        }

        void OnDisable()
        {
            if (input)
            {
                input.OnJump -= HandleStartKey;
                input.OnBack -= HandleBack;
            }
            Time.timeScale = 1f;
        }

        void OnApplicationPause(bool paused)
        {
            // 모바일에서 앱이 내려가면 자동으로 설정창을 연다
            if (paused) Pause();
        }

        void HandleBack()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        /// <summary>게임을 멈추고 설정창을 연다(플레이 중일 때만).</summary>
        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        /// <summary>설정창을 닫고 3, 2, 1을 센 뒤 이어서 플레이한다.</summary>
        public void Resume()
        {
            if (State != GameState.Paused) return;
            if (config.resumeCountdown <= 0)
            {
                Time.timeScale = 1f;
                SetState(GameState.Playing);
                return;
            }
            resumeAt = Time.unscaledTime + config.resumeCountdown;
            SetState(GameState.Resuming);
        }

        /// <summary>처음부터 바로 다시 달린다.</summary>
        public void Restart()
        {
            ResetRun();
            StartRun();
        }

        void Update()
        {
            if (State == GameState.Resuming && Time.unscaledTime >= resumeAt)
            {
                Time.timeScale = 1f;
                SetState(GameState.Playing);
            }
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            ResetRun();
        }

        void HandleStartKey()
        {
            if (State == GameState.Ready && !StartLocked) StartRun();
        }

        /// <summary>아이템이 거위에게 맞았을 때 ItemSystem이 부른다. 가속 타이머를 처음부터 다시 재고, 가속 중이면 끝낸다.</summary>
        public void NotifyGooseHit()
        {
            calmTimer = 0f;
            EndBoost();
        }

        void EndBoost()
        {
            boostRemaining = 0f;
            if (goose) goose.BoostMultiplier = 1f;
        }

        public void ResetRun()
        {
            Time.timeScale = 1f;
            farmer.ResetFarmer();
            track.ResetTrack();
            goose.ResetGoose();
            items.ResetItems();
            Distance = config.startDistance;
            Elapsed = 0f;
            Stars = 0;
            calmTimer = 0f;
            EndBoost();
            PlaceGoose();
            SetState(GameState.Ready);
        }

        public void StartRun()
        {
            if (State != GameState.Ready) return;
            SetState(GameState.Playing);
            Cue(new HudCue(CueType.RunStart));
        }

        public void Cue(HudCue cue) => OnCue?.Invoke(cue);

        void LateUpdate()
        {
            if (IsPlaying)
            {
                float dt = Time.deltaTime;
                Elapsed += dt;
                Distance += (goose.CurrentSpeed - farmer.CurrentSpeed) * dt;
                UpdateBoost(dt);

                if (Distance <= 0f)
                {
                    Distance = 0f;
                    Finish(GameState.Caught);
                }
                else if (Distance >= config.escapeDistance)
                {
                    Distance = config.escapeDistance;
                    Finish(GameState.Escaped);
                }
            }
            PlaceGoose();
        }

        void UpdateBoost(float dt)
        {
            if (boostRemaining > 0f)
            {
                boostRemaining -= dt;
                if (boostRemaining <= 0f)
                {
                    EndBoost();
                    calmTimer = 0f;
                }
                return;
            }
            if (config.boostCheckTime <= 0f) return;

            calmTimer += dt;
            if (calmTimer < config.boostCheckTime) return;
            calmTimer = 0f;
            if (UnityEngine.Random.value < config.boostChance)
            {
                boostRemaining = Mathf.Max(0.1f, config.boostDuration);
                goose.BoostMultiplier = Mathf.Max(1f, config.boostSpeedMultiplier);
                Cue(new HudCue(CueType.GooseBoost));
            }
        }

        /// <summary>게임 종료 (에디터에서는 플레이 모드를 끈다).</summary>
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Finish(GameState result)
        {
            EndBoost();
            if (result == GameState.Caught)
            {
                Stars = 1;
                if (Elapsed <= config.parTime) Stars++;
                if (farmer.HitCount == 0) Stars++;
                farmer.PlayCaught();
            }
            SetState(result);
        }

        void PlaceGoose()
        {
            goose.SetZ(farmer.transform.position.z + Distance + config.gooseVisualOffset);
        }

        void SetState(GameState next)
        {
            State = next;
            OnStateChanged?.Invoke(next);
        }
    }
}

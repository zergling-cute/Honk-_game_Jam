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
        /// <summary>이번 판에 농부가 달린 거리(m). 결과창에 보여 준다</summary>
        public float RunDistance { get; private set; }
        public int Stars { get; private set; }
        public bool IsPlaying => State == GameState.Playing;
        /// <summary>시작 연출 중: 농부는 가만히 있고 거위가 빠르게 도망가는 동안</summary>
        public bool IsOpening => State == GameState.Playing && openingRemaining > 0f;
        /// <summary>거위를 따라잡아 나란히 달리는 중: 같은 레인으로 가면 잡는다</summary>
        public bool CatchReady => IsRunning && Distance <= 0.5f;
        /// <summary>실제 추격 중 (시작 연출이 끝난 뒤). 농부 조작과 아이템은 이때만 된다.</summary>
        public bool IsRunning => State == GameState.Playing && openingRemaining <= 0f && endingRemaining <= 0f;
        /// <summary>
        /// 끝 연출 중 (끝나면 결과창). 놓쳤을 때: 농부는 넘어지고 거위가 달려 나간다.
        /// 잡았을 때(EndingCaught): 농부가 거위를 붙잡고 기뻐한다.
        /// </summary>
        public bool IsEnding => State == GameState.Playing && endingRemaining > 0f;
        /// <summary>놓쳤을 때 연출 진행도 (0 = 시작, 1 = 거위가 멈춘 구도)</summary>
        public float EndingProgress { get; private set; }
        /// <summary>끝 연출이 '잡았다' 쪽인지 (false면 '놓쳤다')</summary>
        public bool EndingCaught { get; private set; }
        /// <summary>농부가 거위를 붙잡고 기뻐하는 중 (연출 중과 그 뒤 결과 화면)</summary>
        public bool Celebrating => EndingCaught && (IsEnding || State == GameState.Caught);
        /// <summary>설정창이 열려 있거나 3, 2, 1을 세는 중</summary>
        public bool IsPaused => State == GameState.Paused || State == GameState.Resuming;
        /// <summary>돌아오기 카운트다운에서 남은 시간(초)</summary>
        public float ResumeRemaining => State == GameState.Resuming ? Mathf.Max(0f, resumeAt - Time.unscaledTime) : 0f;

        /// <summary>다음 가속 판정까지 찬 정도(0~1). 가속 중에는 남은 가속 시간 비율.</summary>
        public float BoostGauge => SprintMode && goose ? goose.SprintGauge
            : config.boostCheckTime <= 0f ? 0f : Mathf.Clamp01(calmTimer / config.boostCheckTime);
        /// <summary>전력 질주 방식(honk-prototype 브랜치)을 쓰는지. 켜져 있으면 게이지와 가속 표시는 질주를 따른다</summary>
        bool SprintMode => config.sprintChance > 0f;

        /// <summary>거위가 가속 중인지 (가속 단계가 1 이상)</summary>
        public bool Boosting => boostLevel > 0 || (goose && goose.IsSprinting);
        /// <summary>쌓인 가속 단계 (0 ~ BoostMaxLevel). 방해 없이 쌓이면 최대, 아이템에 맞으면 0</summary>
        public int BoostLevel => goose && goose.IsSprinting ? BoostMaxLevel : boostLevel;
        public int BoostMaxLevel => Mathf.Max(1, config.boostMaxLevel);

        /// <summary>시작 키(스페이스)로 바로 시작하지 못하게 막는다 (메인 화면 연출, 설정창 중).</summary>
        public bool StartLocked { get; set; }

        public event Action<GameState> OnStateChanged;
        public event Action<HudCue> OnCue;

        float calmTimer;
        int boostLevel;
        float openingRemaining;
        float endingRemaining;
        float endingGap;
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
            ApplySkins();
        }

        /// <summary>옷장에서 고른 맵 스킨을 적용한다: 길과 잔디 그림을 바꾸고, 깔려 있는 길을 새로 깐다.</summary>
        public void ApplyMapSkin()
        {
            if (!art || !track) return;
            track.ApplyArt(art);
            if (State == GameState.Ready) track.ResetTrack();
        }

        /// <summary>옷장에서 고른 스킨(텍스처)을 농부와 거위 모델에 입힌다.</summary>
        public void ApplySkins()
        {
            if (!art) return;
            if (farmer && art.farmer.HasModel) HonkSkins.Apply(HonkArt.FindCustom(farmer.transform), HonkSkins.Current(art, false));
            if (goose && art.goose.HasModel) HonkSkins.Apply(HonkArt.FindCustom(goose.transform), HonkSkins.Current(art, true));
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
            if (items) items.LockAfterHit();
            if (farmer && config.hitIgnoreObstacleTime > 0f) farmer.IgnoreObstacles(config.hitIgnoreObstacleTime);
        }

        void EndBoost()
        {
            boostLevel = 0;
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
            RunDistance = 0f;
            Stars = 0;
            calmTimer = 0f;
            openingRemaining = 0f;
            endingRemaining = 0f;
            EndingProgress = 0f;
            EndingCaught = false;
            EndBoost();
            PlaceGoose();
            SetState(GameState.Ready);
        }

        public void StartRun()
        {
            if (State != GameState.Ready) return;
            if (config.startDashTime > 0f)
            {
                // 시작 연출: 거위가 농부 바로 앞에서 출발해 시작 거리까지 빠르게 도망간다
                openingRemaining = config.startDashTime;
                Distance = Mathf.Min(config.startDashFrom, config.startDistance);
                PlaceGoose();
            }
            SetState(GameState.Playing);
            Cue(new HudCue(CueType.RunStart));
        }

        public void Cue(HudCue cue) => OnCue?.Invoke(cue);

        void LateUpdate()
        {
            if (IsPlaying)
            {
                float dt = Time.deltaTime;
                if (endingRemaining > 0f)
                {
                    // 놓쳤을 때 연출: 붙어 있던 거위가 점점 달려 나가 멈춘다
                    endingRemaining -= dt;
                    float total = Mathf.Max(0.01f, EndingCaught ? config.catchSceneTime : config.escapeSceneTime);
                    float hold = Mathf.Max(0f, EndingCaught ? config.catchSceneHold : config.escapeSceneHold);
                    float k = Mathf.Clamp01(1f - (endingRemaining - hold) / total);
                    EndingProgress = k;
                    endingGap = EndingCaught
                        ? config.catchSceneGap
                        : Mathf.Lerp(config.escapeSceneFrom, config.escapeSceneTo, k * k * (3f - 2f * k));
                    PlaceGoose();
                    if (endingRemaining <= 0f)
                    {
                        endingRemaining = 0f;
                        Finish(EndingCaught ? GameState.Caught : GameState.Escaped);
                    }
                    return;
                }
                if (openingRemaining > 0f)
                {
                    // 시간, 가속 판정은 연출이 끝난 뒤부터
                    openingRemaining -= dt;
                    float k = 1f - Mathf.Clamp01(openingRemaining / config.startDashTime);
                    float from = Mathf.Min(config.startDashFrom, config.startDistance);
                    // 처음에 확 튀어나가고 끝에서 자리를 잡는다
                    Distance = Mathf.Lerp(from, config.startDistance, 1f - (1f - k) * (1f - k));
                    if (openingRemaining <= 0f)
                    {
                        openingRemaining = 0f;
                        Distance = config.startDistance;
                    }
                    PlaceGoose();
                    return;
                }
                Elapsed += dt;
                RunDistance += farmer.CurrentSpeed * dt;
                Distance += (goose.CurrentSpeed - farmer.CurrentSpeed) * dt;
                UpdateBoost(dt);

                if (Distance <= 0f)
                {
                    // 따라잡았다: 거위와 같은 레인에 있어야 잡는다. 다른 레인이면 나란히 달리며 기회를 기다린다
                    Distance = 0f;
                    if (farmer.Lane == goose.Lane)
                    {
                        if (config.catchSceneTime > 0f) BeginEnding(true);
                        else Finish(GameState.Caught);
                    }
                }
                else if (Distance >= config.escapeDistance)
                {
                    Distance = config.escapeDistance;
                    if (config.escapeSceneTime > 0f) BeginEnding(false);
                    else Finish(GameState.Escaped);
                }
            }
            PlaceGoose();
        }

        void UpdateBoost(float dt)
        {
            if (config.boostCheckTime <= 0f) return;

            calmTimer += dt;
            if (calmTimer < config.boostCheckTime) return;
            calmTimer = 0f;

            // 고무줄 효과: 거위가 멀수록 가속이 잘 안 붙고, 아주 멀면 쌓인 단계가 하나씩 풀린다
            float far = Mathf.InverseLerp(config.boostNearDistance, config.boostFarDistance, Distance);
            if (far >= 1f)
            {
                if (boostLevel > 0) boostLevel--;
            }
            else if (boostLevel < BoostMaxLevel && UnityEngine.Random.value < config.boostChance * Mathf.Lerp(1f, config.boostFarChanceFactor, far))
            {
                boostLevel++;
                Cue(new HudCue(CueType.GooseBoost));
            }
            ApplyBoostLevel();
        }

        void ApplyBoostLevel()
        {
            if (goose) goose.BoostMultiplier = Mathf.Lerp(1f, Mathf.Max(1f, config.boostSpeedMultiplier), boostLevel / (float)BoostMaxLevel);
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

        /// <summary>놓쳤을 때 연출 시작: 거위를 농부 바로 앞으로 데려오고, 농부는 그 자리에서 넘어진다.</summary>
        void BeginEnding(bool caught)
        {
            EndBoost();
            EndingCaught = caught;
            endingRemaining = caught
                ? config.catchSceneTime + Mathf.Max(0f, config.catchSceneHold)
                : config.escapeSceneTime + Mathf.Max(0f, config.escapeSceneHold);
            endingGap = caught ? config.catchSceneGap : config.escapeSceneFrom;
            EndingProgress = 0f;
            goose.BeginEscape(farmer.Lane);
            if (caught) farmer.PlayCaught();
        }

        void Finish(GameState result)
        {
            EndBoost();
            if (result == GameState.Caught)
            {
                Stars = 1;
                if (Elapsed <= config.parTime) Stars++;
                if (farmer.HitCount == 0) Stars++;
                if (!EndingCaught) farmer.PlayCaught(); // 연출이 있었으면 그때 이미 재생함
            }
            SetState(result);
        }

        void PlaceGoose()
        {
            // 놓친 뒤(연출 중과 결과 화면)에는 연출용 거리로 놓는다
            bool scene = endingRemaining > 0f || ((State == GameState.Escaped || State == GameState.Caught) && EndingProgress > 0f);
            goose.SetZ(farmer.transform.position.z + (scene ? endingGap : Distance) + config.gooseVisualOffset);
        }

        void SetState(GameState next)
        {
            State = next;
            OnStateChanged?.Invoke(next);
        }
    }
}
